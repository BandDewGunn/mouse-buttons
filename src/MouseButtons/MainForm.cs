using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using MouseButtons.Config;
using MouseButtons.Hook;

namespace MouseButtons;

internal sealed class MainForm : Form
{
    private readonly BindingStore _store;
    private readonly WebView2 _web = new()
    {
        Dock = DockStyle.Fill,
        DefaultBackgroundColor = Color.Black,
    };

    private KeyCapture? _capture;
    private KeyboardForm? _keyboard;
    private Side? _captureSide;
    private bool _exiting;
    private bool _pageReady;
    private bool _webStarted;
    private bool _checkingUpdates;
    private bool _frontPressed;
    private bool _rearPressed;
    private TaskCompletionSource<string>? _updateChoice;

    public MainForm(BindingStore store)
    {
        _store = store;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(900, 450);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Кнопки мыши (" + AppVersion.Current + ")";
        BackColor = Color.Black;
        Icon = AppIcon.Create();
        Controls.Add(_web);
        _ = Handle;
        BeginInvoke(EnsureKeyboard);
    }

    public bool ButtonTestActive =>
        Visible && !IsDisposed && IsHandleCreated && NativeMethods.IsForegroundOwnedBy(Handle);

    public void OnSideButtonChanged(Side side, bool down)
    {
        if (IsDisposed)
            return;

        if (InvokeRequired)
        {
            BeginInvoke(() => OnSideButtonChanged(side, down));
            return;
        }

        if (down && !ButtonTestActive)
            return;

        if (side == Side.Front)
            _frontPressed = down;
        else
            _rearPressed = down;

        PostButtonTest();
    }

    public void Present()
    {
        if (IsDisposed)
            return;

        if (!Visible)
            Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    public void PrepareToClose()
    {
        _exiting = true;
        _keyboard?.CloseForExit();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyDarkTitleBar();
        ApplyDesignSize();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ApplyDesignSize();
        if (_webStarted)
            return;

        _webStarted = true;
        _ = InitializeWebAsync();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        ApplyDesignSize();
    }

    protected override void WndProc(ref Message m)
    {
        const int wmClose = 0x0010;
        if (m.Msg == wmClose && !_exiting)
        {
            EndCapture();
            ClearButtonTest();
            Hide();
            return;
        }

        base.WndProc(ref m);
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        SyncButtonTestFromHardware();
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        if (!ButtonTestActive)
            ClearButtonTest();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible)
            ClearButtonTest();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        EndCapture();
        ClearButtonTest();
        base.OnFormClosing(e);
    }

    private void ApplyDesignSize()
    {
        var scale = DeviceDpi / 96f;
        if (scale < 1f)
            scale = 1f;

        var target = new Size((int)Math.Round(900 * scale), (int)Math.Round(450 * scale));
        if (ClientSize == target && MinimumSize == Size && MaximumSize == Size)
            return;

        MinimumSize = Size.Empty;
        MaximumSize = Size.Empty;
        ClientSize = target;
        MinimumSize = Size;
        MaximumSize = Size;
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
            "WebView2");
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

            _pageReady = true;
            PostState();
            PostButtonTest();
        };
        core.Navigate("https://app.local/index.html");
    }

    private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        try
        {
            using var document = JsonDocument.Parse(args.WebMessageAsJson);
            var root = document.RootElement;
            if (!root.TryGetProperty("type", out var type))
                return;

            if (type.GetString() == "reset")
            {
                EndCapture();
                _store.Clear();
                PostState();
                return;
            }

            if (type.GetString() == "swap")
            {
                var enabled = root.TryGetProperty("value", out var value) && value.ValueKind == JsonValueKind.True;
                _store.SetSwap(enabled);
                PostState();
                SyncButtonTestFromHardware();
                return;
            }

            if (type.GetString() == "checkUpdates")
            {
                _ = RunUpdateFlowAsync();
                return;
            }

            if (type.GetString() is "updatePrimary" or "updateSecondary")
            {
                _updateChoice?.TrySetResult(type.GetString()!);
                return;
            }

            if (type.GetString() != "capture")
                return;
            if (!root.TryGetProperty("target", out var target))
                return;

            var side = target.GetString() switch
            {
                "front" => Side.Front,
                "rear" => Side.Rear,
                _ => (Side?)null,
            };
            if (side is Side chosen)
                BeginCapture(chosen);
        }
        catch (JsonException)
        {
        }
    }

    private void BeginCapture(Side side)
    {
        if (_captureSide == side && _keyboard is not null)
        {
            _keyboard.Activate();
            return;
        }

        EndCapture();
        _captureSide = side;
        var capture = new KeyCapture();
        capture.Captured += (scanCode, extended) =>
        {
            if (!ReferenceEquals(_capture, capture))
                return;
            if (_keyboard?.ComboMode == true)
            {
                _keyboard.AddCapturedKey(scanCode, extended);
                return;
            }

            AssignCaptured(scanCode, extended);
        };
        capture.Cancelled += () =>
        {
            if (!ReferenceEquals(_capture, capture))
                return;
            EndCapture();
            PostState();
        };
        _capture = capture;
        ShowKeyboard();
        PostState();
    }

    private void ShowKeyboard()
    {
        EnsureKeyboard();
        _keyboard!.Present(this);
    }

    private void EnsureKeyboard()
    {
        if (_keyboard is not null)
            return;

        var keyboard = new KeyboardForm();
        keyboard.KeyChosen += (scanCode, extended) =>
        {
            if (!ReferenceEquals(_keyboard, keyboard))
                return;
            AssignCaptured(scanCode, extended);
        };
        keyboard.ComboChosen += keys =>
        {
            if (!ReferenceEquals(_keyboard, keyboard))
                return;
            AssignCombo(keys);
        };
        keyboard.ComboModeChanged += enabled =>
        {
            if (!ReferenceEquals(_keyboard, keyboard) || _capture is null)
                return;
            _capture.ComboMode = enabled;
        };
        keyboard.Cancelled += () =>
        {
            if (!ReferenceEquals(_keyboard, keyboard))
                return;
            EndCapture();
            PostState();
        };
        _keyboard = keyboard;
        keyboard.Preload();
    }

    private void AssignCaptured(uint scanCode, bool extended)
    {
        AssignBinding(UsKeyNames.FromScan(scanCode, extended));
    }

    private void AssignCombo(IReadOnlyList<(uint ScanCode, bool Extended)> keys)
    {
        if (keys.Count < 2 || keys.Count > KeyBinding.MaxComboKeys)
            return;

        var binding = KeyBinding.FromKeys(keys
            .Select(key => UsKeyNames.FromScan(key.ScanCode, key.Extended))
            .ToArray());
        AssignBinding(binding);
    }

    private void AssignBinding(KeyBinding binding)
    {
        var chosen = _captureSide;
        EndCapture();
        if (chosen is Side saved)
            _store.Set(saved, binding);
        PostState();
    }

    private void EndCapture()
    {
        _captureSide = null;
        _capture?.Dispose();
        _capture = null;
        CloseKeyboard();
    }

    private void CloseKeyboard()
    {
        _keyboard?.Dismiss();
    }

    private async Task RunUpdateFlowAsync()
    {
        if (_checkingUpdates)
            return;

        _checkingUpdates = true;
        try
        {
            PostUpdateUi("Обновление", "Проверка обновлений…", showProgress: false);
            var result = await UpdateCheck.QueryAsync();

            if (IsDisposed)
                return;

            if (!result.Ok || !result.UpdateAvailable)
            {
                PostUpdateUi("Обновление", result.Message, primary: "Закрыть");
                await WaitForUpdateChoiceAsync();
                return;
            }

            PostUpdateUi(
                "Обновление",
                result.Message,
                primary: "Обновить",
                secondary: "Позже");
            if (await WaitForUpdateChoiceAsync() != "updatePrimary")
                return;

            await ApplyRealUpdateAsync(result);
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                PostUpdateUi("Обновление", "Не удалось выполнить обновление: " + ex.Message, primary: "Закрыть");
                await WaitForUpdateChoiceAsync();
            }
        }
        finally
        {
            _checkingUpdates = false;
            _updateChoice = null;
            PostUpdateUi(visible: false);
            if (!IsDisposed && _web.CoreWebView2 is not null)
                _web.CoreWebView2.PostWebMessageAsJson("""{"type":"updatesChecked"}""");
        }
    }

    private async Task ApplyRealUpdateAsync(UpdateCheckResult result)
    {
        if (string.IsNullOrWhiteSpace(result.DownloadUrl))
        {
            PostUpdateUi("Обновление", "В релизе нет файла обновления.", primary: "Закрыть");
            await WaitForUpdateChoiceAsync();
            return;
        }

        var work = Path.Combine(Path.GetTempPath(), "mousebuttons-update-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(work);
        var zipPath = Path.Combine(work, "MouseButtons-win-x64.zip");
        var progress = new Progress<int>(value =>
            PostUpdateUi("Обновление", "Скачивание обновления…", showProgress: true, progress: value));
        PostUpdateUi("Обновление", "Скачивание обновления…", showProgress: true, progress: 0);
        await AppUpdate.DownloadAsync(result.DownloadUrl, zipPath, progress, CancellationToken.None);

        PostUpdateUi("Обновление", "Установка версии " + result.LatestVersion + "…", showProgress: true, progress: 100);
        AppUpdate.StartApplyAndExit(zipPath, AppContext.BaseDirectory);
        PrepareToClose();
        Application.Exit();
    }

    private Task<string> WaitForUpdateChoiceAsync()
    {
        _updateChoice = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        return _updateChoice.Task;
    }

    private void PostUpdateUi(
        string title = "Обновление",
        string status = "",
        bool visible = true,
        bool showProgress = false,
        int progress = 0,
        string? primary = null,
        string? secondary = null)
    {
        if (_web.CoreWebView2 is null)
            return;

        var payload = new
        {
            type = "updateUi",
            visible,
            title,
            status,
            showProgress,
            progress,
            primary,
            secondary,
        };
        _web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(payload));
    }

    private void SyncButtonTestFromHardware()
    {
        if (!ButtonTestActive)
        {
            ClearButtonTest();
            return;
        }

        var physicalFront = (NativeMethods.GetAsyncKeyState(NativeMethods.VkXButton2) & 0x8000) != 0;
        var physicalRear = (NativeMethods.GetAsyncKeyState(NativeMethods.VkXButton1) & 0x8000) != 0;
        var swap = _store.Current.Swap;
        _frontPressed = swap ? physicalRear : physicalFront;
        _rearPressed = swap ? physicalFront : physicalRear;
        PostButtonTest();
    }

    private void ClearButtonTest()
    {
        if (!_frontPressed && !_rearPressed)
            return;

        _frontPressed = false;
        _rearPressed = false;
        PostButtonTest();
    }

    private void PostButtonTest()
    {
        if (!_pageReady || _web.CoreWebView2 is null)
            return;

        var payload = new
        {
            type = "buttonTest",
            front = _frontPressed,
            rear = _rearPressed,
        };
        _web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(payload));
    }

    private void PostState()
    {
        if (!_pageReady || _web.CoreWebView2 is null)
            return;

        var current = _store.Current;
        var payload = new
        {
            front = CaptionState(current.Front),
            rear = CaptionState(current.Rear),
            swap = current.Swap,
            capture = _captureSide switch
            {
                Side.Front => "front",
                Side.Rear => "rear",
                _ => null,
            },
        };
        _web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(payload));
    }

    private static object? CaptionState(KeyBinding? binding)
    {
        if (binding is null)
            return null;

        return new
        {
            name = binding.Name,
            keys = binding.Sequence.Select(key => key.Name).ToArray(),
        };
    }
}
