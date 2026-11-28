namespace InterPage.Library.Models;

/// <summary>
/// PDF 文字层的字符几何信息，坐标使用 PDF 页面坐标（左下原点）。
/// </summary>
public class PdfTextCharacter
{
    public string Text { get; set; } = string.Empty;

    public double X { get; set; }

    public double Y { get; set; }

    public double Width { get; set; }

    public double Height { get; set; }
}

public class SelectionRect
{
    public double X { get; set; }

    public double Y { get; set; }

    public double Width { get; set; }

    public double Height { get; set; }
}
