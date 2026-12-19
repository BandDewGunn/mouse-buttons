using System.Runtime.InteropServices;
using MouseButtons.Config;

namespace MouseButtons.Hook;

internal static class KeySender
{
    public static void KeyDown(KeyBinding binding) => Send(binding, up: false);

    public static void KeyUp(KeyBinding binding) => Send(binding, up: true);

    private static void Send(KeyBinding binding, bool up)
    {
        var flags = NativeMethods.KeyeventfScanCode;
        if (up)
            flags |= NativeMethods.KeyeventfKeyUp;
        if (binding.Extended)
            flags |= NativeMethods.KeyeventfExtendedKey;

        var input = new INPUT
        {
            Type = NativeMethods.InputKeyboard,
            Union = new InputUnion
            {
                Keyboard = new KEYBDINPUT
                {
                    VirtualKey = 0,
                    ScanCode = (ushort)binding.ScanCode,
                    Flags = flags,
                },
            },
        };

        NativeMethods.SendInput(1, [input], Marshal.SizeOf<INPUT>());
    }
}
