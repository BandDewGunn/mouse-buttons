using System.ComponentModel;
using System.Runtime.InteropServices;
using MouseButtons.Config;

namespace MouseButtons.Hook;

internal sealed class MouseRemapper : IDisposable
{
    private readonly Func<BindingFile> _bindings;
    private readonly Func<bool>? _buttonTestActive;
    private readonly HookProc _proc;
    private nint _hook;
    private KeyBinding? _heldFront;
    private KeyBinding? _heldRear;
    private bool _testHeldFront;
    private bool _testHeldRear;

    public MouseRemapper(Func<BindingFile> bindings, Func<bool>? buttonTestActive = null)
    {
        _bindings = bindings;
        _buttonTestActive = buttonTestActive;
        _proc = OnMouse;
        _hook = NativeMethods.SetWindowsHookEx(
            NativeMethods.WhMouseLl,
            _proc,
            NativeMethods.GetModuleHandle(null),
            0);
        if (_hook == 0)
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    public event Action<Side, bool>? SideButtonChanged;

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
        var physicalFront = button == NativeMethods.XButton2;
        if (!physicalFront && button != NativeMethods.XButton1)
            return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);

        var bindings = _bindings();
        var front = bindings.LogicalFront(physicalFront);
        var assigned = front ? bindings.Front : bindings.Rear;
        var held = physicalFront ? _heldFront : _heldRear;
        var testing = false;
        try
        {
            testing = _buttonTestActive?.Invoke() == true;
        }
        catch (Exception)
        {
        }

        try
        {
            SideButtonChanged?.Invoke(front ? Side.Front : Side.Rear, isDown);
        }
        catch (Exception)
        {
        }
        if (isDown)
        {
            if (assigned is null)
            {
                if (!testing)
                    return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);

                if (physicalFront)
                    _testHeldFront = true;
                else
                    _testHeldRear = true;
                return 1;
            }

            KeySender.ChordDown(assigned);
            if (physicalFront)
                _heldFront = assigned;
            else
                _heldRear = assigned;
            return 1;
        }

        var testHeld = physicalFront ? _testHeldFront : _testHeldRear;
        if (testHeld)
        {
            if (physicalFront)
                _testHeldFront = false;
            else
                _testHeldRear = false;
        }

        var release = held ?? assigned;
        if (release is null)
            return testHeld ? 1 : NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);

        KeySender.ChordUp(release);
        if (physicalFront)
            _heldFront = null;
        else
            _heldRear = null;
        return 1;
    }
}
