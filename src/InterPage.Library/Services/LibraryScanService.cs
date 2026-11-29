using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InterPage.Library.Models;

namespace InterPage.Library.Services;

/// <summary>
/// 扫描服务：文件系统、Hash、PDF 解析、存储四件事的编排者。
/// 具体实现分别由 IFileHashService / IPdfDocumentReader / IDocumentStorage 提供。
/// </summary>
public class LibraryScanService : ILibraryScanService
{
    private static readonly string[] IgnoredDirectories =
    {
        ".git", ".vs", ".idea", "bin", "obj", "node_modules", ".data"
    };

    private readonly IDocumentStorage _documentStorage;
    private readonly IPdfDocumentReader _pdfReader;
    private readonly IFileHashService _hashService;

    public LibraryScanService(IDocumentStorage documentStorage,
        IPdfDocumentReader pdfReader,
        IFileHashService hashService)
    {
        _documentStorage = documentStorage;
        _pdfReader = pdfReader;
        _hashService = hashService;
    }

    public async Task<ScanSummary> ScanAsync(string folder,
        IProgress<ScanProgress> progress = null,
        CancellationToken cancellationToken = default)
    {
        var files = EnumeratePdfFiles(folder);
        var summary = new ScanSummary { Folder = folder, TotalFiles = files.Count };

        if (!Directory.Exists(folder))
        {
            summary.Failed = 1;
            summary.Failures.Add(new ScanFailure
            {
                FilePath = folder,
                Message = "目录不存在"
            });
            return summary;
        }

        for (var index = 0; index < files.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var file = files[index];
            progress?.Report(new ScanProgress
            {
                Index = index + 1,
                Total = files.Count,
                FilePath = file
            });

            try
            {
                await ScanFileAsync(file, summary, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                summary.Failed++;
                summary.Failures.Add(new ScanFailure
                {
                    FilePath = file,
                    Message = exception.Message
                });
            }
        }

        return summary;
    }

    private async Task ScanFileAsync(string file, ScanSummary summary,
        CancellationToken cancellationToken)
    {
        var hash = await _hashService.ComputeAsync(file, cancellationToken);
        var existing = await _documentStorage.GetByPathAsync(file);

        if (existing is not null && existing.FileHash == hash &&
            await _documentStorage.HasSentencesAsync(existing.Id))
        {
            summary.Skipped++;
            return;
        }

        var data = await _pdfReader.ReadAsync(file, cancellationToken);
        var info = new FileInfo(file);

        var document = existing ?? new DocumentRecord
        {
            CreatedAt = DateTime.Now
        };

        document.Title = data.Title;
        document.FilePath = file;
        document.FileHash = hash;
        document.PageCount = data.Pages.Count;
        document.FileSize = info.Length;
        document.LastModified = info.LastWriteTime;
        document.IsScanned = data.IsScanned;

        await _documentStorage.UpsertAsync(document, data.Pages, data.Blocks, data.Sentences, cancellationToken);

        if (existing is null)
        {
            summary.Added++;
        }
        else
        {
            summary.Updated++;
        }
    }

    private static List<string> EnumeratePdfFiles(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
        {
            return new List<string>();
        }

        return Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Where(path => string.Equals(Path.GetExtension(path), ".pdf",
                StringComparison.OrdinalIgnoreCase))
            .Where(path =>
            {
                // 只检查相对扫描根目录的路径段，避免把扫描根自身的父目录 bin/obj 误判为忽略目录。
                var relative = Path.GetRelativePath(folder, path);
                return !relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    .Any(part => IgnoredDirectories.Contains(part, StringComparer.OrdinalIgnoreCase));
            })
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
