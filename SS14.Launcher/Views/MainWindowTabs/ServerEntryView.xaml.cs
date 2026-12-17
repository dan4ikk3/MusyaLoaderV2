using SS14.Launcher.ViewModels.MainWindowTabs;
using System;
using SS14.Launcher.ViewModels;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.LogicalTree;
using Microsoft.Toolkit.Mvvm.ComponentModel;

namespace SS14.Launcher.Views.MainWindowTabs;

public partial class ServerEntryView : UserControl
{
    private ObservableRecipient? _active;
    private bool _attached;
    private bool _linksStyled;

    public ServerEntryView()
    {
        InitializeComponent();

        Links.ContainerPrepared += (_, _) => _linksStyled = false;
        Links.ContainerClearing += (_, _) => _linksStyled = false;
        Links.LayoutUpdated += ApplyStyle;
    }

    // Sets the style for the link buttons correctly so that they look correct
    private void ShowStats(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        if (DataContext is ServerEntryViewModel vm && TopLevel.GetTopLevel(this)?.DataContext is MainWindowViewModel window)
            window.ShowStats(vm.ServerAddress);
    }

    private async void CopyAddress(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        if (DataContext is ServerEntryViewModel vm && TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
            await clipboard.SetTextAsync(vm.ServerAddress);
    }

    private void PickGroup(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        if (DataContext is ServerEntryViewModel vm && sender is Button { Content: string group })
            vm.SetGroup(group);
    }

    private void ClearGroup(object? sender, Avalonia.Interactivity.RoutedEventArgs args)
    {
        if (DataContext is ServerEntryViewModel vm)
            vm.SetGroup(null);
    }

    private void GroupKeyDown(object? sender, Avalonia.Input.KeyEventArgs args)
    {
        if (args.Key == Avalonia.Input.Key.Enter && DataContext is ServerEntryViewModel vm)
            vm.SetGroup(vm.GroupText);
    }

    private void ApplyStyle(object? _1, EventArgs _2)
    {
        if (_linksStyled || Links.ItemCount == 0)
            return;

        var done = true;
        for (var i = 0; i < Links.ItemCount; i++)
        {
            if (Links.ContainerFromIndex(i) is not ContentPresenter presenter)
            {
                done = false;
                continue;
            }

            presenter.ApplyTemplate();

            if (presenter.Child is not ServerInfoLinkControl control ||
                control.GetLogicalChildren().OfType<Button>().FirstOrDefault() is not { } button)
            {
                done = false;
                continue;
            }

            button.Classes.Remove("OpenRight");
            button.Classes.Remove("OpenLeft");
            button.Classes.Remove("OpenBoth");

            if (Links.ItemCount > 1)
                button.Classes.Add(i == 0 ? "OpenRight" : i == Links.ItemCount - 1 ? "OpenLeft" : "OpenBoth");
        }

        _linksStyled = done;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        _attached = true;
        UpdateActive();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        _attached = false;
        UpdateActive();
    }

    // Virtualized containers are recycled, so DataContext can change while attached.
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        UpdateActive();
    }

    private void UpdateActive()
    {
        var next = _attached ? DataContext as ObservableRecipient : null;
        if (ReferenceEquals(next, _active))
            return;

        if (_active != null)
            _active.IsActive = false;

        _active = next;

        if (_active != null)
            _active.IsActive = true;
    }
}
