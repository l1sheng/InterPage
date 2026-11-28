namespace InterPage.Library.Models;

public class DocumentBlockRecord
{
    public int Id { get; set; }

    public int DocumentId { get; set; }

    public int PageId { get; set; }

    public int PageNumber { get; set; }

    public int BlockOrder { get; set; }

    public string Text { get; set; } = string.Empty;

    public double X { get; set; }

    public double Y { get; set; }

    public double Width { get; set; }

    public double Height { get; set; }
}
