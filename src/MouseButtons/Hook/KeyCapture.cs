using System.ComponentModel;
using System.Runtime.InteropServices;

namespace MouseButtons.Hook;

internal sealed class KeyCapture : IDisposable
{
    private readonly SynchronizationContext _context;
    private readonly HookProc _proc;
    private nint _hook;
    private int _settled;
    private volatile bool _comboMode;

    public bool ComboMode
    {
        get => _comboMode;
        set => _comboMode = value;
    }

    public KeyCapture()
    {
        _context = SynchronizationContext.Current
            ?? throw new InvalidOperationException("Захват клавиши запускается с потока окна.");
        _proc = OnKey;
        _hook = NativeMethods.SetWindowsHookEx(
            NativeMethods.WhKeyboardLl,
            _proc,
            NativeMethods.GetModuleHandle(null),
            0);
        if (_hook == 0)
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    public event Action<uint, bool>? Captured;

    public event Action? Cancelled;

    public void Dispose()
    {
        if (_hook == 0)
            return;

        NativeMethods.UnhookWindowsHookEx(_hook);
        _hook = 0;
    }

    private nint OnKey(int code, nint wParam, nint lParam)
    {
        if (code < 0 || _hook == 0)
            return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);

        var data = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
        if ((data.Flags & NativeMethods.LlkfInjected) != 0)
            return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);

        var message = (int)wParam;
        var isDown = message is NativeMethods.WmKeyDown or NativeMethods.WmSysKeyDown;
        if (!isDown || (data.Flags & NativeMethods.LlkfUp) != 0)
            return 1;

        if (!_comboMode && Interlocked.Exchange(ref _settled, 1) == 1)
            return 1;

        if (data.VirtualKey == 0x1B)
        {
            _context.Post(_ => Cancelled?.Invoke(), null);
            return 1;
        }

        var scanCode = data.ScanCode;
        var extended = (data.Flags & NativeMethods.LlkfExtended) != 0;
        _context.Post(_ => Captured?.Invoke(scanCode, extended), null);
        return 1;
    }
}
