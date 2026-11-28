using System;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Controls.Shapes;
using InterPage.Library.Models;
using InterPage.Library.ViewModels;

namespace InterPage.Views;

public partial class GraphView : UserControl
{
    private GraphViewModel _viewModel;

    private Canvas GraphCanvasControl => this.FindControl<Canvas>("GraphCanvas");

    public GraphView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => AttachViewModel();
    }

    private void AttachViewModel()
    {
        if (_viewModel is not null)
        {
            _viewModel.Nodes.CollectionChanged -= OnGraphChanged;
            _viewModel.Edges.CollectionChanged -= OnGraphChanged;
        }

        _viewModel = DataContext as GraphViewModel;
        if (_viewModel is not null)
        {
            _viewModel.Nodes.CollectionChanged += OnGraphChanged;
            _viewModel.Edges.CollectionChanged += OnGraphChanged;
        }

        Render();
    }

    private void OnGraphChanged(object sender, NotifyCollectionChangedEventArgs e) => Render();

    private void Render()
    {
        GraphCanvasControl.Children.Clear();
        if (_viewModel is null)
        {
            return;
        }

        foreach (var edge in _viewModel.Edges)
        {
            GraphCanvasControl.Children.Add(new Line
            {
                StartPoint = new Point(
                    edge.From.X + edge.From.Width,
                    edge.From.Y + edge.From.Height / 2),
                EndPoint = new Point(
                    edge.To.X,
                    edge.To.Y + edge.To.Height / 2),
                Stroke = new SolidColorBrush(Color.Parse(edge.IsShared ? "#E6A700" : "#CBD5E1")),
                StrokeThickness = edge.IsShared ? 1.6 : 1
            });
        }

        foreach (var node in _viewModel.Nodes)
        {
            var button = CreateNodeButton(node);
            Canvas.SetLeft(button, node.X);
            Canvas.SetTop(button, node.Y);
            GraphCanvasControl.Children.Add(button);
        }
    }

    private Button CreateNodeButton(GraphNode node)
    {
        var (background, foreground, border) = node.Kind switch
        {
            GraphNodeKind.Document => ("#4176E6", "#FFFFFF", "#4176E6"),
            GraphNodeKind.Chapter => ("#FFFFFF", "#344054", "#D8DEE8"),
            _ => ("#FFF3E0", "#7A4B00", "#E6A700")
        };

        var button = new Button
        {
            Width = node.Width,
            Height = node.Height,
            Padding = new Thickness(9, 5),
            Background = Brush.Parse(background),
            Foreground = Brush.Parse(foreground),
            BorderBrush = Brush.Parse(border),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            Content = new TextBlock
            {
                Text = node.Label,
                FontSize = node.Kind == GraphNodeKind.Document ? 12 : 11,
                FontWeight = node.Kind == GraphNodeKind.Document
                    ? FontWeight.SemiBold
                    : FontWeight.Normal,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis
            }
        };

        ToolTip.SetTip(button, node.Detail);
        button.Click += async (_, _) => await _viewModel.OpenNodeAsync(node);
        return button;
    }
}
