using System.ComponentModel;
using System.Runtime.InteropServices;
using MouseButtons.Config;

namespace MouseButtons.Hook;

internal sealed class MouseRemapper : IDisposable
{
    private readonly Func<BindingFile> _bindings;
    private readonly HookProc _proc;
    private nint _hook;
    private KeyBinding? _heldFront;
    private KeyBinding? _heldRear;

    public MouseRemapper(Func<BindingFile> bindings)
    {
        _bindings = bindings;
        _proc = OnMouse;
        _hook = NativeMethods.SetWindowsHookEx(
            NativeMethods.WhMouseLl,
            _proc,
            NativeMethods.GetModuleHandle(null),
            0);
        if (_hook == 0)
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    public void Dispose()
    {
        ReleaseHeld();
        if (_hook == 0)
            return;

        NativeMethods.UnhookWindowsHookEx(_hook);
        _hook = 0;
    }

    private void ReleaseHeld()
    {
        if (_heldFront is not null)
        {
            KeySender.ChordUp(_heldFront);
            _heldFront = null;
        }

        if (_heldRear is not null)
        {
            KeySender.ChordUp(_heldRear);
            _heldRear = null;
        }
    }

    private nint OnMouse(int code, nint wParam, nint lParam)
    {
        if (code < 0 || _hook == 0)
            return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);

        var message = (int)wParam;
        var isDown = message is NativeMethods.WmXButtonDown or NativeMethods.WmXButtonDblClk;
        var isUp = message == NativeMethods.WmXButtonUp;
        if (!isDown && !isUp)
            return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);

        var data = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
        if ((data.Flags & NativeMethods.LlmhfInjected) != 0)
            return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);

        // Button 5 (XBUTTON2) is the front side button. Button 4 (XBUTTON1) is the rear one.
        var button = (data.MouseData >> 16) & 0xFFFF;
        var front = button == NativeMethods.XButton2;
        if (!front && button != NativeMethods.XButton1)
            return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);

        var assigned = front ? _bindings().Front : _bindings().Rear;
        var held = front ? _heldFront : _heldRear;
        if (isDown)
        {
            if (assigned is null)
                return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);

            KeySender.ChordDown(assigned);
            if (front)
                _heldFront = assigned;
            else
                _heldRear = assigned;
            return 1;
        }

        var release = held ?? assigned;
        if (release is null)
            return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);

        KeySender.ChordUp(release);
        if (front)
            _heldFront = null;
        else
            _heldRear = null;
        return 1;
    }
}
