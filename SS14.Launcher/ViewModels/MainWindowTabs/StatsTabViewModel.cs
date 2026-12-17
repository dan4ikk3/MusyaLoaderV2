using System;
using SS14.Launcher.Localization;

namespace SS14.Launcher.ViewModels.MainWindowTabs;

public sealed class StatsTabViewModel : MainWindowTabViewModel
{
    public override string Name => LocalizationManager.Instance.GetString("stats-tab");

    /// <summary>Server whose details are shown, null for the overview.</summary>
    public string? Address { get; set; }

    public event Action? Changed;

    public override void Selected() => Changed?.Invoke();
}
