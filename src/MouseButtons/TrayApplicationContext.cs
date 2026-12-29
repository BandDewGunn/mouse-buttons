using MouseButtons.Config;
using MouseButtons.Hook;

namespace MouseButtons;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _notify;
    private readonly MainForm _form;
    private readonly MouseRemapper _remapper;
    private readonly EventWaitHandle _showEvent;
    private readonly CancellationTokenSource _showLoop = new();
    private readonly Task _watcher;
    private readonly System.Windows.Forms.Timer _showTimer;
    private int _pendingShow;
    private bool _shutDown;

    public TrayApplicationContext(bool showWindow)
    {
        var store = new BindingStore();
        UsKeyNames.FromScan(0x1E, false);
        _form = new MainForm(store);
        _remapper = new MouseRemapper(() => store.Current, () => _form.ButtonTestActive);
        _remapper.SideButtonChanged += _form.OnSideButtonChanged;

        var menu = new ContextMenuStrip();
        menu.Items.Add("Выход", null, (_, _) => Shutdown());

        _notify = new NotifyIcon
        {
            Icon = AppIcon.Create(),
            Text = "Кнопки мыши",
            Visible = true,
            ContextMenuStrip = menu,
        };
        _notify.MouseUp += (_, args) =>
        {
            if (args.Button == System.Windows.Forms.MouseButtons.Left)
                _form.Present();
        };

        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\MouseButtons.Show");
        _showTimer = new System.Windows.Forms.Timer { Interval = 150 };
        _showTimer.Tick += (_, _) =>
        {
            if (Interlocked.Exchange(ref _pendingShow, 0) == 1 && !_form.IsDisposed)
                _form.Present();
        };
        _showTimer.Start();
        _watcher = Task.Run(() => WatchShowRequests(_showLoop.Token));

        if (showWindow)
            _form.Present();
    }

    private void WatchShowRequests(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                if (!_showEvent.WaitOne(TimeSpan.FromMilliseconds(250)))
                    continue;
            }
            catch (ObjectDisposedException)
            {
                return;
            }

            if (token.IsCancellationRequested)
                return;

            Interlocked.Exchange(ref _pendingShow, 1);
        }
    }

    private void Shutdown()
    {
        if (_shutDown)
            return;

        _shutDown = true;
        _showLoop.Cancel();
        _form.PrepareToClose();
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _showLoop.Cancel();
            try
            {
                _watcher.Wait(TimeSpan.FromSeconds(1));
            }
            catch (AggregateException)
            {
            }

            _showTimer.Stop();
            _showTimer.Dispose();
            _remapper.SideButtonChanged -= _form.OnSideButtonChanged;
            _remapper.Dispose();
            _notify.Visible = false;
            _notify.Dispose();
            _form.Dispose();
            _showEvent.Dispose();
            _showLoop.Dispose();
        }

        base.Dispose(disposing);
    }
}
