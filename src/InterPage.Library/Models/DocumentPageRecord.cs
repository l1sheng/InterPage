namespace InterPage.Library.Models;

public class DocumentPageRecord
{
    public int Id { get; set; }

    public int DocumentId { get; set; }

    public int PageNumber { get; set; }

    public double Width { get; set; }

    public double Height { get; set; }

    public int TextLength { get; set; }

    public bool IsScanned { get; set; }
}
