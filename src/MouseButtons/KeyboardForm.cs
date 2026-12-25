using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using MouseButtons.Config;
using MouseButtons.Hook;

namespace MouseButtons;

internal sealed class KeyboardForm : Form
{
    internal const int KeyboardWidth = 1040;
    internal const int KeyboardHeight = 384;
    internal const int DesignWidth = KeyboardWidth;
    internal const int DesignHeight = KeyboardHeight;

    private readonly WebView2 _web = new()
    {
        Dock = DockStyle.Fill,
        DefaultBackgroundColor = Color.Black,
    };

    private bool _webStarted;
    private bool _chosen;
    private bool _sessionActive;
    private bool _preloading;
    private bool _closingForReal;
    private bool _comboMode;
    private int _contentHeight = KeyboardHeight;

    public KeyboardForm()
    {
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(DesignWidth, DesignHeight);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Клавиша";
        BackColor = Color.Black;
        Icon = AppIcon.Create();
        Controls.Add(_web);
        _ = Handle;
    }

    public event Action<uint, bool>? KeyChosen;

    public event Action<IReadOnlyList<(uint ScanCode, bool Extended)>>? ComboChosen;

    public event Action<bool>? ComboModeChanged;

    public event Action? Cancelled;

    public bool ComboMode => _comboMode;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyDarkTitleBar();
        ApplyDesignSize();
    }

    protected override bool ShowWithoutActivation => !_sessionActive;

    public void Preload()
    {
        _ = Handle;
        if (!_webStarted)
        {
            _webStarted = true;
            ShowForPreload();
            _ = InitializeWebAsync();
            return;
        }

        if (!_sessionActive && !Visible)
            ShowForPreload();
    }

    public void Present(IWin32Window owner)
    {
        _chosen = false;
        _comboMode = false;
        _sessionActive = true;
        _preloading = false;
        Preload();
        Opacity = 1;
        Show(owner);
        ApplyDesignSize();
        CenterOnScreen();
        Activate();
        ResetPicker();
    }

    public void AddCapturedKey(uint scanCode, bool extended)
    {
        var binding = UsKeyNames.FromScan(scanCode, extended);
        PostToUi(new
        {
            type = "physicalKey",
            scanCode,
            extended,
            name = binding.Name,
        });
    }

    public void Dismiss()
    {
        _sessionActive = false;
        if (Visible)
            Hide();
    }

    public void CloseForExit()
    {
        _closingForReal = true;
        if (!IsDisposed)
            Close();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ApplyDesignSize();
        if (_sessionActive)
            CenterOnScreen();
        Preload();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_closingForReal)
        {
            e.Cancel = true;
            var notify = _sessionActive && !_chosen;
            _sessionActive = false;
            Hide();
            if (notify)
                Cancelled?.Invoke();
            return;
        }

        base.OnFormClosing(e);
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        ApplyDesignSize();
        if (_sessionActive)
            CenterOnScreen();
    }

    private void ShowForPreload()
    {
        _preloading = true;
        Opacity = 0;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Location = new Point(-32000, -32000);
        Show();
    }

    private void FinishPreload()
    {
        if (!_preloading || _sessionActive || _closingForReal)
            return;

        _preloading = false;
        Hide();
        Opacity = 1;
    }

    private void ApplyDesignSize()
    {
        var scale = DeviceDpi / 96f;
        if (scale < 1f)
            scale = 1f;

        var target = new Size(
            (int)Math.Round(DesignWidth * scale),
            (int)Math.Round(_contentHeight * scale));
        if (ClientSize == target && MinimumSize == Size && MaximumSize == Size)
            return;

        MinimumSize = Size.Empty;
        MaximumSize = Size.Empty;
        ClientSize = target;
        MinimumSize = Size;
        MaximumSize = Size;
    }

    private void CenterOnScreen()
    {
        var screen = Screen.FromHandle(Handle).WorkingArea;
        Location = new Point(
            screen.Left + (screen.Width - Width) / 2,
            screen.Top + (screen.Height - Height) / 2);
    }

    private void ApplyDarkTitleBar()
    {
        var dark = 1;
        NativeMethods.DwmSetWindowAttribute(Handle, NativeMethods.DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));
        var caption = ColorTranslator.ToWin32(Color.Black);
        var text = ColorTranslator.ToWin32(Color.White);
        NativeMethods.DwmSetWindowAttribute(Handle, NativeMethods.DwmwaCaptionColor, ref caption, sizeof(int));
        NativeMethods.DwmSetWindowAttribute(Handle, NativeMethods.DwmwaTextColor, ref text, sizeof(int));
    }

    private async Task InitializeWebAsync()
    {
        for (var attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                await InitializeWebCoreAsync();
                return;
            }
            catch (COMException ex) when (ex.HResult == unchecked((int)0x80004004) && attempt == 0)
            {
                await Task.Delay(500);
            }
            catch (WebView2RuntimeNotFoundException)
            {
                FinishPreload();
                MessageBox.Show(
                    this,
                    "Для окна нужен WebView2 Runtime. Установщик ставит его сам.",
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }
            catch (Exception ex)
            {
                FinishPreload();
                MessageBox.Show(this, "Не удалось открыть окно: " + ex.Message, Text);
                return;
            }
        }
    }

    private async Task InitializeWebCoreAsync()
    {
        var userData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MouseButtons",
            "WebView2-keyboard");
        Directory.CreateDirectory(userData);
        var environment = await CoreWebView2Environment.CreateAsync(null, userData);
        await _web.EnsureCoreWebView2Async(environment);

        var core = _web.CoreWebView2;
        var ui = Path.Combine(AppContext.BaseDirectory, "ui");
        core.SetVirtualHostNameToFolderMapping(
            "app.local",
            ui,
            CoreWebView2HostResourceAccessKind.Allow);
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.AreDevToolsEnabled = false;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.IsZoomControlEnabled = false;
        core.Settings.AreBrowserAcceleratorKeysEnabled = false;
        core.Settings.IsPinchZoomEnabled = false;
        core.NewWindowRequested += (_, args) => args.Handled = true;
        core.NavigationStarting += (_, args) =>
        {
            if (args.Uri is null || !args.Uri.StartsWith("https://app.local/", StringComparison.Ordinal))
                args.Cancel = true;
        };
        core.WebMessageReceived += OnWebMessage;
        core.NavigationCompleted += (_, args) =>
        {
            if (!args.IsSuccess)
                return;

            FinishPreload();
            if (_sessionActive)
                ResetPicker();
        };
        core.Navigate("https://app.local/keyboard.html");
    }

    private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        try
        {
            using var document = JsonDocument.Parse(args.WebMessageAsJson);
            var root = document.RootElement;
            if (!root.TryGetProperty("type", out var type))
                return;

            switch (type.GetString())
            {
                case "key":
                    AcceptSingleKey(root);
                    break;
                case "comboMode":
                    SetComboMode(root);
                    break;
                case "combo":
                    AcceptCombo(root);
                    break;
                case "size":
                    AcceptSize(root);
                    break;
            }
        }
        catch (JsonException)
        {
        }
    }

    private void AcceptSingleKey(JsonElement root)
    {
        if (!TryReadKey(root, out var scanCode, out var extended))
            return;

        _chosen = true;
        KeyChosen?.Invoke(scanCode, extended);
    }

    private void SetComboMode(JsonElement root)
    {
        var enabled = root.TryGetProperty("enabled", out var enabledProperty)
            && enabledProperty.ValueKind == JsonValueKind.True;
        if (_comboMode == enabled)
            return;

        _comboMode = enabled;
        ComboModeChanged?.Invoke(enabled);
    }

    private void AcceptCombo(JsonElement root)
    {
        if (!root.TryGetProperty("keys", out var keysProperty) || keysProperty.ValueKind != JsonValueKind.Array)
            return;

        var keys = new List<(uint ScanCode, bool Extended)>();
        foreach (var item in keysProperty.EnumerateArray())
        {
            if (!TryReadKey(item, out var scanCode, out var extended))
                return;
            if (keys.Any(key => key.ScanCode == scanCode && key.Extended == extended))
                return;
            keys.Add((scanCode, extended));
        }

        if (keys.Count < 2 || keys.Count > KeyBinding.MaxComboKeys)
            return;

        _chosen = true;
        ComboChosen?.Invoke(keys);
    }

    private static bool TryReadKey(JsonElement root, out uint scanCode, out bool extended)
    {
        scanCode = 0;
        extended = false;
        if (!root.TryGetProperty("scanCode", out var scanProperty))
            return false;
        if (!scanProperty.TryGetUInt32(out scanCode))
            return false;

        extended = root.TryGetProperty("extended", out var extendedProperty)
            && extendedProperty.ValueKind == JsonValueKind.True;
        return true;
    }

    private void AcceptSize(JsonElement root)
    {
        if (!root.TryGetProperty("height", out var heightProperty) || !heightProperty.TryGetInt32(out var cssHeight))
            return;
        var cssWidth = DesignWidth;
        if (root.TryGetProperty("width", out var widthProperty) && widthProperty.TryGetInt32(out var reportedWidth) && reportedWidth > 0)
            cssWidth = reportedWidth;

        var designHeight = cssWidth == DesignWidth
            ? cssHeight
            : (int)Math.Round(cssHeight * (DesignWidth / (double)cssWidth));
        if (designHeight < KeyboardHeight)
            designHeight = KeyboardHeight;
        if (_contentHeight == designHeight)
            return;

        _contentHeight = designHeight;
        var top = Top;
        ApplyDesignSize();
        if (_sessionActive)
            KeepOnScreen(top);
    }

    private void KeepOnScreen(int top)
    {
        var screen = Screen.FromHandle(Handle).WorkingArea;
        var left = screen.Left + (screen.Width - Width) / 2;
        if (top + Height > screen.Bottom)
            top = screen.Bottom - Height;
        if (top < screen.Top)
            top = screen.Top;
        Location = new Point(left, top);
    }

    private void ResetPicker()
    {
        _comboMode = false;
        _contentHeight = KeyboardHeight;
        ApplyDesignSize();
        PostToUi(new { type = "reset" });
    }

    private void PostToUi(object payload)
    {
        _web.CoreWebView2?.PostWebMessageAsJson(JsonSerializer.Serialize(payload));
    }
}
