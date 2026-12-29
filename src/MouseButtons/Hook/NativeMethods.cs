using System.Runtime.InteropServices;

namespace MouseButtons.Hook;

[StructLayout(LayoutKind.Sequential)]
internal struct INPUT
{
    public uint Type;
    public InputUnion Union;
}

[StructLayout(LayoutKind.Explicit)]
internal struct InputUnion
{
    [FieldOffset(0)]
    public MOUSEINPUT Mouse;

    [FieldOffset(0)]
    public KEYBDINPUT Keyboard;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MOUSEINPUT
{
    public int DeltaX;
    public int DeltaY;
    public uint MouseData;
    public uint Flags;
    public uint Time;
    public nint ExtraInfo;
}

[StructLayout(LayoutKind.Sequential)]
internal struct KEYBDINPUT
{
    public ushort VirtualKey;
    public ushort ScanCode;
    public uint Flags;
    public uint Time;
    public nint ExtraInfo;
}

[StructLayout(LayoutKind.Sequential)]
internal struct POINT
{
    public int X;
    public int Y;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MSLLHOOKSTRUCT
{
    public POINT Point;
    public uint MouseData;
    public uint Flags;
    public uint Time;
    public nint ExtraInfo;
}

[StructLayout(LayoutKind.Sequential)]
internal struct KBDLLHOOKSTRUCT
{
    public uint VirtualKey;
    public uint ScanCode;
    public uint Flags;
    public uint Time;
    public nint ExtraInfo;
}

internal delegate nint HookProc(int code, nint wParam, nint lParam);

internal static partial class NativeMethods
{
    internal const int WhMouseLl = 14;
    internal const int WhKeyboardLl = 13;
    internal const int WmXButtonDown = 0x020B;
    internal const int WmXButtonUp = 0x020C;
    internal const int WmXButtonDblClk = 0x020D;
    internal const int WmKeyDown = 0x0100;
    internal const int WmSysKeyDown = 0x0104;
    internal const int XButton1 = 0x0001;
    internal const int XButton2 = 0x0002;
    internal const uint LlmhfInjected = 0x01;
    internal const uint LlkfExtended = 0x01;
    internal const uint LlkfInjected = 0x10;
    internal const uint LlkfUp = 0x80;
    internal const uint KeyeventfExtendedKey = 0x0001;
    internal const uint KeyeventfKeyUp = 0x0002;
    internal const uint KeyeventfScanCode = 0x0008;
    internal const uint InputKeyboard = 1;
    internal const uint MapvkVscToVkEx = 3;
    internal const uint KlfNotellshell = 0x00000080;
    internal const int DwmwaUseImmersiveDarkMode = 20;
    internal const int DwmwaCaptionColor = 35;
    internal const int DwmwaTextColor = 36;
    internal const uint GaRoot = 2;
    internal const uint GaRootOwner = 3;
    internal const int VkXButton1 = 0x05;
    internal const int VkXButton2 = 0x06;

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern nint SetWindowsHookEx(int idHook, HookProc lpfn, nint hMod, uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern bool UnhookWindowsHookEx(nint hhk);

    [DllImport("user32.dll")]
    internal static extern nint CallNextHookEx(nint hhk, int code, nint wParam, nint lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    internal static extern nint GetModuleHandle(string? moduleName);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern uint SendInput(uint count, INPUT[] inputs, int size);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    internal static extern nint LoadKeyboardLayout(string klid, uint flags);

    [DllImport("user32.dll")]
    internal static extern nint GetKeyboardLayout(uint threadId);

    [DllImport("user32.dll")]
    internal static extern nint ActivateKeyboardLayout(nint hkl, uint flags);

    [DllImport("user32.dll")]
    internal static extern uint MapVirtualKeyEx(uint code, uint mapType, nint layout);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    internal static extern int ToUnicodeEx(
        uint virtualKey,
        uint scanCode,
        byte[] keyState,
        System.Text.StringBuilder buffer,
        int bufferSize,
        uint flags,
        nint layout);

    [DllImport("dwmapi.dll")]
    internal static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);

    [DllImport("user32.dll")]
    internal static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    internal static extern nint GetParent(nint hWnd);

    [DllImport("user32.dll")]
    internal static extern nint GetAncestor(nint hwnd, uint gaFlags);

    [DllImport("user32.dll")]
    internal static extern short GetAsyncKeyState(int vKey);

    internal static bool IsForegroundOwnedBy(nint hwnd)
    {
        if (hwnd == 0)
            return false;

        var foreground = GetForegroundWindow();
        if (foreground == 0)
            return false;
        if (foreground == hwnd)
            return true;
        if (GetAncestor(foreground, GaRoot) == hwnd)
            return true;
        if (GetAncestor(foreground, GaRootOwner) == hwnd)
            return true;

        var current = foreground;
        while (current != 0)
        {
            if (current == hwnd)
                return true;
            current = GetParent(current);
        }

        return false;
    }
}
