namespace InterPage.Library.Models;

/// <summary>
/// 页面上句子的可选中区域，坐标为页面显示坐标（像素）。
/// </summary>
public class SentenceHitArea
{
    public SentenceRecord Sentence { get; set; }

    public double X { get; set; }

    public double Y { get; set; }

    public double Width { get; set; }

    public double Height { get; set; }
}
