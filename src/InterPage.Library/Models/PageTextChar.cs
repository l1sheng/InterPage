namespace InterPage.Library.Models;

/// <summary>
/// 页面上单个字符的近似命中区域。用于自由选择任意文字范围。
/// </summary>
public class PageTextChar
{
    public DocumentBlockRecord Block { get; set; }

    public int Offset { get; set; }

    public char Character { get; set; }

    public double X { get; set; }

    public double Y { get; set; }

    public double Width { get; set; }

    public double Height { get; set; }
}
