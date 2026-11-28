using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using PDFtoImage;
using SkiaSharp;

namespace InterPage.Library.Services;

/// <summary>
/// PDF 页面渲染适配器：PDFtoImage/PDFium → PNG 字节，交给 Avalonia 显示。
/// </summary>
public class PdfPageRenderer : IPdfPageRenderer
{
    public Task<byte[]> RenderPageAsync(string filePath,
        int pageNumber,
        int dpi = 144,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var stream = File.OpenRead(filePath);
            using var bitmap = Conversion.ToImage(
                stream,
                Index.FromStart(Math.Max(0, pageNumber - 1)),
                options: new RenderOptions { Dpi = dpi });
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 90);
            return data.ToArray();
        }, cancellationToken);
    }
}
