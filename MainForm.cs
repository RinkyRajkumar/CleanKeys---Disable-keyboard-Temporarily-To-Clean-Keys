using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;

namespace CleanKeys;

internal sealed class MainForm : Form
{
    private const int VkLeftButton = 0x01;
    private const int VkRightButton = 0x02;

    private readonly KeyboardBlocker _keyboardBlocker;
    private readonly CleaningTimer _cleaningTimer;
    private readonly TrayIconManager _trayIconManager;
    private readonly System.Windows.Forms.Timer _emergencyUnlockTimer;

    private Label? _countdownLabel;
    private Label? _emergencyStatusLabel;
    private DateTimeOffset? _emergencyHoldStartedAt;
    private Rectangle _normalBounds;
    private FormWindowState _normalWindowState;
    private FormBorderStyle _normalBorderStyle;
    private bool _normalMaximizeBox;
    private bool _cleaningModeActive;
    private bool _cleanupStarted;

    public MainForm()
    {
        Text = AppConstants.AppName;
        StartPosition = FormStartPosition.CenterScreen;
        Size = AppConstants.NormalWindowSize;
        MinimumSize = AppConstants.MinimumWindowSize;
        BackColor = AppConstants.Background;
        ForeColor = AppConstants.TextPrimary;
        Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = false;

        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);

        _keyboardBlocker = new KeyboardBlocker();
        _cleaningTimer = new CleaningTimer();
        _cleaningTimer.Tick += (_, _) => UpdateCountdownDisplay();
        _cleaningTimer.Completed += (_, _) => ExitCleaningMode();

        _emergencyUnlockTimer = new System.Windows.Forms.Timer
        {
            Interval = 50
        };
        _emergencyUnlockTimer.Tick += HandleEmergencyUnlockTick;

        _trayIconManager = new TrayIconManager(
            () => EnterCleaningMode(AppConstants.SixtySeconds),
            ExitCleaningMode,
            RequestExit,
            RestoreAndActivateWindow);

        FormClosing += HandleFormClosing;
        SetupNormalModeUi();
    }

    /// <summary>
    /// Activates keyboard blocking, switches to the full-screen view, and starts a countdown.
    /// </summary>
    /// <param name="duration">How long cleaning mode should remain active.</param>
    public void EnterCleaningMode(TimeSpan duration)
    {
        RunOnUiThread(() => EnterCleaningModeCore(duration));
    }

    /// <summary>
    /// Immediately enables the keyboard and restores the normal application view.
    /// </summary>
    public void ExitCleaningMode()
    {
        RunOnUiThread(ExitCleaningModeCore);
    }

    /// <summary>
    /// Refreshes the large countdown using the countdown service's current remaining time.
    /// </summary>
    public void UpdateCountdownDisplay()
    {
        if (_countdownLabel is null || _countdownLabel.IsDisposed)
        {
            return;
        }

        int totalSeconds = Math.Max(
            0,
            (int)Math.Ceiling(_cleaningTimer.RemainingTime.TotalSeconds));
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        _countdownLabel.Text = $"{minutes:00}:{seconds:00}";
    }

    /// <summary>
    /// Builds the compact window shown while the keyboard is enabled.
    /// </summary>
    public void SetupNormalModeUi()
    {
        Text = AppConstants.AppName;
        BackColor = AppConstants.Background;
        _countdownLabel = null;
        _emergencyStatusLabel = null;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = AppConstants.Background,
            Padding = new Padding(56, 42, 56, 38),
            ColumnCount = 1,
            RowCount = 7
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(CreateLabel(
            AppConstants.AppName,
            35F,
            FontStyle.Bold,
            AppConstants.TextPrimary,
            ContentAlignment.MiddleLeft,
            52), 0, 0);

        root.Controls.Add(CreateLabel(
            AppConstants.AppSubtitle,
            13F,
            FontStyle.Regular,
            AppConstants.TextSecondary,
            ContentAlignment.MiddleLeft,
            34), 0, 1);

        var statusCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppConstants.Surface,
            Padding = new Padding(22, 0, 22, 0),
            Margin = Padding.Empty
        };
        var statusLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        statusLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 28F));
        statusLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        statusLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var statusDot = new Panel
        {
            BackColor = AppConstants.Success,
            Size = new Size(12, 12),
            Anchor = AnchorStyles.None,
            Margin = Padding.Empty
        };
        var statusLabel = CreateLabel(
            AppConstants.KeyboardEnabledStatus,
            12F,
            FontStyle.Bold,
            AppConstants.TextPrimary,
            ContentAlignment.MiddleLeft,
            76);
        statusLabel.Dock = DockStyle.Fill;
        statusLayout.Controls.Add(statusDot, 0, 0);
        statusLayout.Controls.Add(statusLabel, 1, 0);
        statusCard.Controls.Add(statusLayout);
        root.Controls.Add(statusCard, 0, 3);

        var buttonGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Margin = Padding.Empty
        };
        buttonGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        buttonGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        buttonGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        buttonGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        buttonGrid.Controls.Add(
            CreateModeButton("Start 30s Cleaning Mode", AppConstants.ThirtySeconds),
            0,
            0);
        buttonGrid.Controls.Add(
            CreateModeButton("Start 60s Cleaning Mode", AppConstants.SixtySeconds),
            1,
            0);
        buttonGrid.Controls.Add(
            CreateModeButton("Start 2m Cleaning Mode", AppConstants.TwoMinutes),
            0,
            1);
        buttonGrid.Controls.Add(
            CreateModeButton("Start 5m Cleaning Mode", AppConstants.FiveMinutes),
            1,
            1);
        root.Controls.Add(buttonGrid, 0, 5);

        root.Controls.Add(CreateLabel(
            AppConstants.SafetyNote,
            9.5F,
            FontStyle.Regular,
            AppConstants.TextSecondary,
            ContentAlignment.MiddleCenter,
            42), 0, 6);

        ReplaceContent(root);
    }

    /// <summary>
    /// Builds the full-screen, mouse-operated cleaning-mode view.
    /// </summary>
    public void SetupCleaningModeUi()
    {
        Text = $"{AppConstants.AppName} - Cleaning Mode";
        BackColor = AppConstants.Background;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = AppConstants.Background,
            Padding = new Padding(80, 48, 80, 48),
            ColumnCount = 1,
            RowCount = 8
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 18F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 34F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 96F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 16F));

        root.Controls.Add(CreateLabel(
            AppConstants.CleaningModeHeading,
            38F,
            FontStyle.Bold,
            AppConstants.TextPrimary,
            ContentAlignment.MiddleCenter,
            72), 0, 1);

        root.Controls.Add(CreateLabel(
            AppConstants.CleaningModeStatus,
            13F,
            FontStyle.Regular,
            AppConstants.Warning,
            ContentAlignment.MiddleCenter,
            40), 0, 2);

        _countdownLabel = CreateLabel(
            "00:00",
            74F,
            FontStyle.Bold,
            AppConstants.TextPrimary,
            ContentAlignment.MiddleCenter,
            180);
        _countdownLabel.Dock = DockStyle.Fill;
        root.Controls.Add(_countdownLabel, 0, 3);

        var buttonHost = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = Padding.Empty
        };
        buttonHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        buttonHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        buttonHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        buttonHost.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var enableButton = CreateActionButton(AppConstants.EnableKeyboardNow, AppConstants.Accent);
        enableButton.Margin = new Padding(0, 8, 0, 8);
        enableButton.Click += (_, _) => ExitCleaningMode();
        buttonHost.Controls.Add(enableButton, 1, 0);
        root.Controls.Add(buttonHost, 0, 4);

        root.Controls.Add(CreateLabel(
            AppConstants.CleaningInstruction,
            11F,
            FontStyle.Regular,
            AppConstants.TextSecondary,
            ContentAlignment.MiddleCenter,
            54), 0, 5);

        _emergencyStatusLabel = CreateLabel(
            AppConstants.EmergencyInstruction,
            10F,
            FontStyle.Bold,
            AppConstants.Warning,
            ContentAlignment.MiddleCenter,
            48);
        root.Controls.Add(_emergencyStatusLabel, 0, 6);

        ReplaceContent(root);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            CleanupResources();
        }

        base.Dispose(disposing);
    }

    private void EnterCleaningModeCore(TimeSpan duration)
    {
        if (_cleanupStarted)
        {
            return;
        }

        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration));
        }

        if (_cleaningModeActive)
        {
            _cleaningTimer.Start(duration);
            UpdateCountdownDisplay();
            Activate();
            return;
        }

        CaptureNormalWindowState();

        try
        {
            _keyboardBlocker.StartBlocking();
            _cleaningModeActive = true;
            SetupCleaningModeUi();
            EnterFullScreen();
            _cleaningTimer.Start(duration);
            _emergencyUnlockTimer.Start();
            _trayIconManager.SetCleaningModeActive(true);
            UpdateCountdownDisplay();
            Activate();
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"CleanKeys: Cleaning mode could not start. {exception}");
            _cleaningModeActive = false;
            _cleaningTimer.Stop();
            _emergencyUnlockTimer.Stop();
            _emergencyHoldStartedAt = null;

            try
            {
                _keyboardBlocker.StopBlocking();
            }
            finally
            {
                RestoreNormalWindowState();
                SetupNormalModeUi();
                _trayIconManager.SetCleaningModeActive(false);
            }

            MessageBox.Show(
                this,
                AppConstants.HookFailureMessage,
                AppConstants.AppName,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private void ExitCleaningModeCore()
    {
        _cleaningTimer.Stop();
        _emergencyUnlockTimer.Stop();
        _emergencyHoldStartedAt = null;
        _cleaningModeActive = false;

        try
        {
            _keyboardBlocker.StopBlocking();
        }
        finally
        {
            if (!_cleanupStarted)
            {
                RestoreNormalWindowState();
                SetupNormalModeUi();
                _trayIconManager.SetCleaningModeActive(false);
                Activate();
            }
        }
    }

    private void CaptureNormalWindowState()
    {
        _normalBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        _normalWindowState = WindowState == FormWindowState.Minimized
            ? FormWindowState.Normal
            : WindowState;
        _normalBorderStyle = FormBorderStyle;
        _normalMaximizeBox = MaximizeBox;
    }

    private void EnterFullScreen()
    {
        SuspendLayout();
        TopMost = true;
        MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.None;
        WindowState = FormWindowState.Normal;
        Bounds = Screen.FromControl(this).Bounds;
        WindowState = FormWindowState.Maximized;
        ResumeLayout(true);
    }

    private void RestoreNormalWindowState()
    {
        SuspendLayout();
        TopMost = false;
        WindowState = FormWindowState.Normal;
        FormBorderStyle = _normalBorderStyle;
        MaximizeBox = _normalMaximizeBox;

        if (_normalBounds.Width > 0 && _normalBounds.Height > 0)
        {
            Bounds = _normalBounds;
        }
        else
        {
            Size = AppConstants.NormalWindowSize;
            StartPosition = FormStartPosition.CenterScreen;
        }

        WindowState = _normalWindowState;
        ResumeLayout(true);
    }

    private Button CreateModeButton(string text, TimeSpan duration)
    {
        Button button = CreateActionButton(text, AppConstants.Surface);
        button.Margin = new Padding(7);
        button.Click += (_, _) => EnterCleaningMode(duration);
        return button;
    }

    private static Button CreateActionButton(string text, Color backgroundColor)
    {
        var button = new Button
        {
            Dock = DockStyle.Fill,
            Text = text,
            BackColor = backgroundColor,
            ForeColor = AppConstants.TextPrimary,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold, GraphicsUnit.Point),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
            TabStop = false
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor =
            backgroundColor == AppConstants.Accent
                ? AppConstants.AccentHover
                : AppConstants.SurfaceHover;
        button.FlatAppearance.MouseDownBackColor = AppConstants.AccentHover;
        return button;
    }

    private static Label CreateLabel(
        string text,
        float size,
        FontStyle style,
        Color color,
        ContentAlignment alignment,
        int height)
    {
        return new Label
        {
            AutoSize = false,
            Dock = DockStyle.Fill,
            Height = height,
            Text = text,
            Font = new Font("Segoe UI", size, style, GraphicsUnit.Point),
            ForeColor = color,
            BackColor = Color.Transparent,
            TextAlign = alignment,
            Margin = Padding.Empty
        };
    }

    private void ReplaceContent(Control content)
    {
        SuspendLayout();

        while (Controls.Count > 0)
        {
            Control previous = Controls[0];
            Controls.RemoveAt(0);
            previous.Dispose();
        }

        Controls.Add(content);
        ResumeLayout(true);
    }

    private void HandleEmergencyUnlockTick(object? sender, EventArgs e)
    {
        bool leftPressed = (GetAsyncKeyState(VkLeftButton) & 0x8000) != 0;
        bool rightPressed = (GetAsyncKeyState(VkRightButton) & 0x8000) != 0;

        if (!leftPressed || !rightPressed)
        {
            ResetEmergencyHold();
            return;
        }

        _emergencyHoldStartedAt ??= DateTimeOffset.UtcNow;
        TimeSpan heldFor = DateTimeOffset.UtcNow - _emergencyHoldStartedAt.Value;
        TimeSpan remaining = AppConstants.EmergencyHoldDuration - heldFor;

        if (remaining <= TimeSpan.Zero)
        {
            ExitCleaningModeCore();
            return;
        }

        if (_emergencyStatusLabel is not null && !_emergencyStatusLabel.IsDisposed)
        {
            _emergencyStatusLabel.Text =
                $"Keep holding both mouse buttons... {remaining.TotalSeconds:0.0}s";
        }
    }

    private void ResetEmergencyHold()
    {
        _emergencyHoldStartedAt = null;

        if (_emergencyStatusLabel is not null && !_emergencyStatusLabel.IsDisposed)
        {
            _emergencyStatusLabel.Text = AppConstants.EmergencyInstruction;
        }
    }

    private void RestoreAndActivateWindow()
    {
        RunOnUiThread(() =>
        {
            Show();

            if (!_cleaningModeActive && WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }

            Activate();
        });
    }

    private void RequestExit()
    {
        RunOnUiThread(Close);
    }

    private void RunOnUiThread(Action action)
    {
        if (IsDisposed || Disposing)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(action);
            return;
        }

        action();
    }

    private void HandleFormClosing(object? sender, FormClosingEventArgs e)
    {
        CleanupResources();
    }

    private void CleanupResources()
    {
        if (_cleanupStarted)
        {
            return;
        }

        _cleanupStarted = true;

        try
        {
            _cleaningTimer.Stop();
            _emergencyUnlockTimer.Stop();
            _keyboardBlocker.StopBlocking();
        }
        finally
        {
            _trayIconManager.Dispose();
            _emergencyUnlockTimer.Dispose();
            _cleaningTimer.Dispose();
            _keyboardBlocker.Dispose();
        }
    }

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);
}
