using System.Drawing;

namespace CleanKeys;

/// <summary>
/// Owns the notification-area icon and its mouse-accessible commands.
/// </summary>
internal sealed class TrayIconManager : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _contextMenu;
    private readonly ToolStripMenuItem _startItem;
    private readonly ToolStripMenuItem _enableItem;
    private bool _isDisposed;

    public TrayIconManager(
        Action startSixtySecondMode,
        Action enableKeyboard,
        Action exitApplication,
        Action showWindow)
    {
        ArgumentNullException.ThrowIfNull(startSixtySecondMode);
        ArgumentNullException.ThrowIfNull(enableKeyboard);
        ArgumentNullException.ThrowIfNull(exitApplication);
        ArgumentNullException.ThrowIfNull(showWindow);

        _startItem = new ToolStripMenuItem(
            "Start 60 Second Cleaning Mode",
            image: null,
            (_, _) => startSixtySecondMode());

        _enableItem = new ToolStripMenuItem(
            "Enable Keyboard",
            image: null,
            (_, _) => enableKeyboard())
        {
            Enabled = false
        };

        _contextMenu = new ContextMenuStrip();
        _contextMenu.Items.Add(_startItem);
        _contextMenu.Items.Add(_enableItem);
        _contextMenu.Items.Add(new ToolStripSeparator());
        _contextMenu.Items.Add(
            new ToolStripMenuItem("Exit", image: null, (_, _) => exitApplication()));

        _notifyIcon = new NotifyIcon
        {
            ContextMenuStrip = _contextMenu,
            Icon = SystemIcons.Application,
            Text = "CleanKeys - Keyboard enabled",
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => showWindow();
    }

    /// <summary>
    /// Updates tray actions and tooltip text to match the current mode.
    /// </summary>
    /// <param name="isActive">Whether cleaning mode is active.</param>
    public void SetCleaningModeActive(bool isActive)
    {
        if (_isDisposed)
        {
            return;
        }

        _startItem.Enabled = !isActive;
        _enableItem.Enabled = isActive;
        _notifyIcon.Text = isActive
            ? "CleanKeys - Keyboard temporarily disabled"
            : "CleanKeys - Keyboard enabled";
    }

    /// <summary>
    /// Removes the notification-area icon and disposes its menu.
    /// </summary>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _contextMenu.Dispose();
        _isDisposed = true;
    }
}
