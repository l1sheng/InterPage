using InterPage.Library.Models;

namespace InterPage.Library.ViewModels;

public class DocumentViewModel : ViewModelBase
{
    private DocumentRecord _document;

    public DocumentRecord Document
    {
        get => _document;
        private set
        {
            if (SetProperty(ref _document, value))
            {
                OnPropertyChanged(nameof(Title));
                OnPropertyChanged(nameof(FilePath));
                OnPropertyChanged(nameof(PageCountText));
                OnPropertyChanged(nameof(StatusText));
                OnPropertyChanged(nameof(Description));
                OnPropertyChanged(nameof(PageTitle));
            }
        }
    }

    public string Title => Document?.Title ?? "文档";

    public string FilePath => Document?.FilePath ?? string.Empty;

    public string PageCountText => Document?.PageCountText ?? "0 页";

    public string StatusText => Document is null
        ? "未选择文档"
        : $"{Document.StatusText} · {Document.FileSizeText} · {Document.LastModifiedText}";

    public string Description => "M2 将在这里渲染 PDF 页面；当前只展示资料库元数据。";

    public override string PageTitle => Title;

    public override void SetParameter(object parameter)
    {
        Document = parameter as DocumentRecord;
    }
}
