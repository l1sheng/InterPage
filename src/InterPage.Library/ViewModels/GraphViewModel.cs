using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using InterPage.Library.Models;
using InterPage.Library.Services;

namespace InterPage.Library.ViewModels;

public class GraphViewModel : ViewModelBase
{
    private readonly IKnowledgeGraphService _graphService;
    private readonly IDocumentStorage _documentStorage;
    private readonly IContentNavigationService _contentNavigationService;
    private readonly IMenuNavigationService _menuNavigationService;
    private readonly SearchViewModel _searchViewModel;

    private bool _isLoading;
    private string _statusText = "正在准备知识图谱…";
    private double _canvasWidth = 860;
    private double _canvasHeight = 560;

    public GraphViewModel(IKnowledgeGraphService graphService,
        IDocumentStorage documentStorage,
        IContentNavigationService contentNavigationService,
        IMenuNavigationService menuNavigationService,
        SearchViewModel searchViewModel)
    {
        _graphService = graphService;
        _documentStorage = documentStorage;
        _contentNavigationService = contentNavigationService;
        _menuNavigationService = menuNavigationService;
        _searchViewModel = searchViewModel;
    }

    public ObservableCollection<GraphNode> Nodes { get; } = new();

    public ObservableCollection<GraphEdge> Edges { get; } = new();

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public double CanvasWidth
    {
        get => _canvasWidth;
        private set => SetProperty(ref _canvasWidth, value);
    }

    public double CanvasHeight
    {
        get => _canvasHeight;
        private set => SetProperty(ref _canvasHeight, value);
    }

    public override string PageTitle => "知识图谱";

    public string Description => "文档、章节和关键词的可解释关系。点击节点可跳转。";

    public void Activate()
    {
        _ = LoadAsync();
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        StatusText = "正在构建知识图谱…";

        try
        {
            var graph = await _graphService.BuildAsync();
            ApplyLayout(graph);

            Nodes.Clear();
            Edges.Clear();
            foreach (var node in graph.Nodes)
            {
                Nodes.Add(node);
            }

            foreach (var edge in graph.Edges)
            {
                Edges.Add(edge);
            }

            var shared = graph.Edges.Count(edge => edge.IsShared);
            var documents = graph.Nodes.Count(node => node.Kind == GraphNodeKind.Document);
            var chapters = graph.Nodes.Count(node => node.Kind == GraphNodeKind.Chapter);
            var keywords = graph.Nodes.Count(node => node.Kind == GraphNodeKind.Keyword);
            StatusText = documents == 0
                ? "资料库为空，先导入 PDF 后再查看图谱"
                : $"{documents} 个文档 · {chapters} 个章节 · {keywords} 个关键词 · {shared} 条共享边";
        }
        catch (Exception exception)
        {
            StatusText = "图谱构建失败：" + exception.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }

    public async Task OpenNodeAsync(GraphNode node)
    {
        if (node is null)
        {
            return;
        }

        if (node.Kind == GraphNodeKind.Keyword)
        {
            _searchViewModel.SetParameter(node.Label);
            _menuNavigationService.NavigateTo(MenuNavigationConstant.Search);
            return;
        }

        var document = await _documentStorage.GetByIdAsync(node.DocumentId);
        if (document is null)
        {
            StatusText = "目标文档已不存在";
            return;
        }

        _contentNavigationService.NavigateTo(ContentNavigationConstant.Document,
            new DocumentOpenRequest
            {
                Document = document,
                PageNumber = Math.Max(1, node.PageNumber),
                SentenceId = 0
            });
    }

    private void ApplyLayout(KnowledgeGraph graph)
    {
        var documents = graph.Nodes
            .Where(node => node.Kind == GraphNodeKind.Document)
            .ToList();

        var nextY = 50.0;
        foreach (var document in documents)
        {
            document.X = 40;
            document.Y = nextY;
            document.Width = 180;
            document.Height = 58;

            var chapters = graph.Nodes
                .Where(node => node.Kind == GraphNodeKind.Chapter &&
                               node.DocumentId == document.DocumentId)
                .ToList();

            var chapterY = nextY;
            foreach (var chapter in chapters)
            {
                chapter.X = 300 + Math.Min(3, Math.Max(0, chapter.Level - 1)) * 18;
                chapter.Y = chapterY;
                chapter.Width = 210;
                chapter.Height = 36;
                chapterY += 44;
            }

            nextY = Math.Max(nextY + 150, chapterY + 30);
        }

        var keywordY = 50.0;
        foreach (var keyword in graph.Nodes.Where(node => node.Kind == GraphNodeKind.Keyword))
        {
            keyword.X = 640;
            keyword.Y = keywordY;
            keyword.Width = 150;
            keyword.Height = 36;
            keywordY += 52;
        }

        CanvasWidth = 860;
        CanvasHeight = Math.Max(560, Math.Max(nextY, keywordY) + 30);
    }
}
