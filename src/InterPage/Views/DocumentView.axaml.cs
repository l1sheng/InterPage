using Avalonia;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using System.Collections.Specialized;
using InterPage.Library.Models;
using InterPage.Library.ViewModels;

namespace InterPage.Views;

public partial class DocumentView : UserControl
{
    private bool _isSelecting;
    private DocumentViewModel _selectionViewModel;

    private Canvas PageOverlayControl => this.FindControl<Canvas>("PageOverlay");

    private Canvas SelectionLayerControl => this.FindControl<Canvas>("SelectionLayer");

    public DocumentView()
    {
        InitializeComponent();

        var pageScrollViewer = this.FindControl<ScrollViewer>("PageScrollViewer");
        pageScrollViewer?.AddHandler(
            InputElement.PointerWheelChangedEvent,
            OnPageWheel,
            RoutingStrategies.Tunnel,
            handledEventsToo: true);

        DataContextChanged += (_, _) => AttachSelectionViewModel();
        AttachSelectionViewModel();
    }

    private void AttachSelectionViewModel()
    {
        if (_selectionViewModel is not null)
        {
            _selectionViewModel.SelectionRects.CollectionChanged -= OnSelectionRectsChanged;
        }

        _selectionViewModel = DataContext as DocumentViewModel;
        if (_selectionViewModel is not null)
        {
            _selectionViewModel.SelectionRects.CollectionChanged += OnSelectionRectsChanged;
        }

        RenderSelectionRects();
    }

    private void OnSelectionRectsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        RenderSelectionRects();
    }

    private void RenderSelectionRects()
    {
        var layer = SelectionLayerControl;
        if (layer is null)
        {
            return;
        }

        layer.Children.Clear();
        if (_selectionViewModel is null)
        {
            return;
        }

        foreach (var rect in _selectionViewModel.SelectionRects)
        {
            var border = new Border
            {
                Width = rect.Width,
                Height = rect.Height,
                Background = Brush.Parse("#99FFD54F"),
                CornerRadius = new CornerRadius(2)
            };

            Canvas.SetLeft(border, rect.X);
            Canvas.SetTop(border, rect.Y);
            layer.Children.Add(border);
        }
    }

    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is DocumentViewModel viewModel)
        {
            viewModel.SearchCommand.Execute(null);
        }
    }

    private void OnPageWheel(object sender, PointerWheelEventArgs e)
    {
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control) ||
            DataContext is not DocumentViewModel viewModel)
        {
            return;
        }

        if (e.Delta.Y > 0 && viewModel.ZoomInCommand.CanExecute(null))
        {
            viewModel.ZoomInCommand.Execute(null);
        }
        else if (e.Delta.Y < 0 && viewModel.ZoomOutCommand.CanExecute(null))
        {
            viewModel.ZoomOutCommand.Execute(null);
        }

        e.Handled = true;
    }

    private void OnPagePointerPressed(object sender, PointerPressedEventArgs e)
    {
        var overlay = PageOverlayControl;
        if (overlay is null)
        {
            return;
        }

        var point = e.GetCurrentPoint(overlay);
        if (!point.Properties.IsLeftButtonPressed ||
            DataContext is not DocumentViewModel viewModel)
        {
            return;
        }

        if (e.Source is Control source &&
            source.FindAncestorOfType<Button>() is not null)
        {
            return;
        }

        if (viewModel.BeginTextSelection(point.Position.X, point.Position.Y))
        {
            _isSelecting = true;
            e.Pointer.Capture(overlay);
            e.Handled = true;
        }
        else
        {
            viewModel.ClearSelection();
            e.Handled = true;
        }
    }

    private void OnPagePointerMoved(object sender, PointerEventArgs e)
    {
        var overlay = PageOverlayControl;
        if (!_isSelecting || overlay is null ||
            DataContext is not DocumentViewModel viewModel)
        {
            return;
        }

        var point = e.GetCurrentPoint(overlay);
        if (!point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (viewModel.ExtendTextSelection(point.Position.X, point.Position.Y))
        {
            e.Handled = true;
        }
    }

    private void OnPagePointerReleased(object sender, PointerReleasedEventArgs e)
    {
        if (!_isSelecting)
        {
            return;
        }

        _isSelecting = false;
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    private void OnLinkClick(object sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SentenceLinkView link } &&
            DataContext is DocumentViewModel viewModel)
        {
            viewModel.OpenLinkCommand.Execute(link);
        }
    }
}
