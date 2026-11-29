using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace InterPage.Services;

/// <summary>
/// 本地回环静态服务器：给 WebView 提供 PDF.js 资源和当前 PDF。
/// 只监听 127.0.0.1，随机端口，不对外网开放。
/// </summary>
public sealed class PdfViewerServer : IDisposable
{
    private readonly TcpListener _listener;
    private readonly CancellationTokenSource _cts = new();
    private readonly string _assetRoot;
    private string _documentPath;
    private string _targetPath;

    public PdfViewerServer()
    {
        _assetRoot = Path.Combine(AppContext.BaseDirectory, "Assets", "pdfjs");
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _ = Task.Run(AcceptLoopAsync);
    }

    public int Port { get; }

    public string ViewerUrl => $"http://127.0.0.1:{Port}/viewer.html";

    public void SetDocument(string filePath)
    {
        _documentPath = filePath;
    }

    public void SetTargetDocument(string filePath)
    {
        _targetPath = filePath;
    }

    private async Task AcceptLoopAsync()
    {
        while (!_cts.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await _listener.AcceptTcpClientAsync(_cts.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }

            _ = Task.Run(() => HandleClientAsync(client));
        }
    }

    private async Task HandleClientAsync(TcpClient client)
    {
        using (client)
        {
            try
            {
                await using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
                var requestLine = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(requestLine))
                {
                    return;
                }

                string header;
                do
                {
                    header = await reader.ReadLineAsync();
                } while (!string.IsNullOrEmpty(header));

                var parts = requestLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2 || !string.Equals(parts[0], "GET", StringComparison.OrdinalIgnoreCase))
                {
                    await WriteResponseAsync(stream, 405, "text/plain", "Method Not Allowed"u8.ToArray());
                    return;
                }

                var path = parts[1].Split('?', 2)[0];
                if (path is "/source.pdf" or "/document.pdf" or "/target.pdf")
                {
                    var documentPath = path == "/target.pdf" ? _targetPath : _documentPath;
                    if (string.IsNullOrWhiteSpace(documentPath) || !File.Exists(documentPath))
                    {
                        await WriteResponseAsync(stream, 404, "text/plain", "Document not found"u8.ToArray());
                        return;
                    }

                    var bytes = await File.ReadAllBytesAsync(documentPath);
                    await WriteResponseAsync(stream, 200, "application/pdf", bytes);
                    return;
                }

                var relative = path.TrimStart('/');
                if (string.IsNullOrWhiteSpace(relative))
                {
                    relative = "viewer.html";
                }

                var fullPath = Path.GetFullPath(Path.Combine(_assetRoot, relative));
                if (!fullPath.StartsWith(_assetRoot, StringComparison.OrdinalIgnoreCase) ||
                    !File.Exists(fullPath))
                {
                    await WriteResponseAsync(stream, 404, "text/plain", "Not found"u8.ToArray());
                    return;
                }

                var content = await File.ReadAllBytesAsync(fullPath);
                await WriteResponseAsync(stream, 200, GetContentType(fullPath), content);
            }
            catch
            {
                // 单个浏览器请求失败不影响服务器和阅读器。
            }
        }
    }

    private static async Task WriteResponseAsync(NetworkStream stream, int status,
        string contentType, byte[] body)
    {
        var reason = status switch
        {
            200 => "OK",
            404 => "Not Found",
            405 => "Method Not Allowed",
            _ => "Error"
        };

        var header = $"HTTP/1.1 {status} {reason}\r\n" +
                     $"Content-Type: {contentType}\r\n" +
                     $"Content-Length: {body.Length}\r\n" +
                     "Cache-Control: no-store\r\n" +
                     "Connection: close\r\n\r\n";
        var headerBytes = Encoding.ASCII.GetBytes(header);
        await stream.WriteAsync(headerBytes);
        await stream.WriteAsync(body);
    }

    private static string GetContentType(string path) =>
        Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".html" => "text/html; charset=utf-8",
            ".mjs" or ".js" => "text/javascript; charset=utf-8",
            ".css" => "text/css; charset=utf-8",
            ".json" => "application/json",
            ".bcmap" => "application/octet-stream",
            ".ttf" => "font/ttf",
            ".otf" => "font/otf",
            ".woff" => "font/woff",
            ".woff2" => "font/woff2",
            _ => "application/octet-stream"
        };

    public void Dispose()
    {
        _cts.Cancel();
        _listener.Stop();
        _cts.Dispose();
    }
}
