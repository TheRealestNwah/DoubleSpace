using System.Diagnostics;

namespace DoubleSpace;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var single = new Mutex(true, "DoubleSpace.SingleInstance", out var first);
        if (!first) return;

        ApplicationConfiguration.Initialize();
        var firstRun = !Directory.Exists(Lists.Folder);
        Lists.CreateDefaults();
        if (firstRun) StartupManager.SetEnabled(true);

        using var monitor = new KeyboardMonitor();
        using var menu = new ContextMenuStrip();

        var enabled = new ToolStripMenuItem("Enabled") { Checked = true, CheckOnClick = true };
        enabled.CheckedChanged += (_, _) => monitor.Enabled = enabled.Checked;
        var startup = new ToolStripMenuItem("Start with Windows") { Checked = StartupManager.IsEnabled(), CheckOnClick = true };
        startup.CheckedChanged += (_, _) => StartupManager.SetEnabled(startup.Checked);

        menu.Items.Add(enabled);
        menu.Items.Add(startup);
        menu.Items.Add("Edit excluded apps", null, (_, _) => Open(Lists.ExcludedAppsFile));
        menu.Items.Add("Edit contractions", null, (_, _) => Open(Lists.ContractionsFile));
        menu.Items.Add("Quit", null, (_, _) => Application.Exit());

        // shortcut: stock Windows icon, add our own before the first release.
        using var tray = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "DoubleSpace",
            ContextMenuStrip = menu,
            Visible = true,
        };
        Application.Run();
    }

    // Lists are re-read when you next switch windows.
    private static void Open(string file) =>
        Process.Start(new ProcessStartInfo("notepad.exe", $"\"{file}\""));
}
