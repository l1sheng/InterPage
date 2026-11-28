using System;
using System.IO;
using System.Linq;
using PDFtoImage;
using PdfPig = UglyToad.PdfPig;
using SkiaSharp;

var outputDirectory = Path.Combine(AppContext.BaseDirectory, "spike-out");
Directory.CreateDirectory(outputDirectory);

var pdfPath = Path.Combine(outputDirectory, "chinese-sample.pdf");
CreateSamplePdf(pdfPath);
Console.WriteLine($"created: {pdfPath} ({new FileInfo(pdfPath).Length} bytes)");

using (var document = PdfPig.PdfDocument.Open(pdfPath))
{
    Console.WriteLine($"pages: {document.NumberOfPages}");

    foreach (var page in document.GetPages())
    {
        var text = page.Text ?? string.Empty;
        var words = page.GetWords().Count();
        Console.WriteLine($"page {page.Number}: textLength={text.Length}, words={words}, first=[{text[..Math.Min(60, text.Length)].Replace('\n', ' ')}]");
    }
}

var pngPath = Path.Combine(outputDirectory, "page-1.png");
using (var stream = File.OpenRead(pdfPath))
{
    Conversion.SavePng(pngPath, stream, page: Index.FromStart(0));
}

using var bitmap = SKBitmap.Decode(pngPath);
Console.WriteLine($"render: {pngPath} ({new FileInfo(pngPath).Length} bytes, {bitmap.Width}x{bitmap.Height})");

static void CreateSamplePdf(string path)
{
    using var document = SKDocument.CreatePdf(path);
    using var canvas = document.BeginPage(595, 842);
    using var paint = new SKPaint
    {
        Color = SKColors.Black,
        IsAntialias = true
    };
    using var typeface = SKTypeface.FromFile(@"C:\Windows\Fonts\msyh.ttc");
    using var font = new SKFont(typeface, 24);

    canvas.Clear(SKColors.White);
    canvas.DrawText("页间 InterPage", 50, 100, font, paint);
    font.Size = 16;
    canvas.DrawText("PDF 文本提取与页面渲染验证", 50, 140, font, paint);
    canvas.DrawText("This is a local PDF spike.", 50, 170, font, paint);
    document.EndPage();
    document.Close();
}
