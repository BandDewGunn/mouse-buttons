using System.Runtime.InteropServices;
using MouseButtons.Config;

namespace MouseButtons.Hook;

internal static class KeySender
{
    public static void KeyDown(KeyBinding binding) => Send(binding, up: false);

    public static void KeyUp(KeyBinding binding) => Send(binding, up: true);

    public static void ChordDown(KeyBinding binding)
    {
        foreach (var key in binding.Sequence)
            KeyDown(key);
    }

    public static void ChordUp(KeyBinding binding)
    {
        var keys = binding.Sequence;
        for (var i = keys.Count - 1; i >= 0; i--)
            KeyUp(keys[i]);
    }

    private static void Send(KeyBinding binding, bool up)
    {
        var pause = !binding.Extended && binding.ScanCode == 0x45;
        var numLock = binding.Extended && binding.ScanCode == 0x45;
        var virtualKey = pause || numLock;
        var flags = virtualKey ? 0u : NativeMethods.KeyeventfScanCode;
        if (up)
            flags |= NativeMethods.KeyeventfKeyUp;
        if (binding.Extended && !numLock)
            flags |= NativeMethods.KeyeventfExtendedKey;

        var input = new INPUT
        {
            Type = NativeMethods.InputKeyboard,
            Union = new InputUnion
            {
                Keyboard = new KEYBDINPUT
                {
                    VirtualKey = pause ? (ushort)0x13 : numLock ? (ushort)0x90 : (ushort)0,
                    ScanCode = virtualKey ? (ushort)0 : (ushort)binding.ScanCode,
                    Flags = flags,
                },
            },
        };

        NativeMethods.SendInput(1, [input], Marshal.SizeOf<INPUT>());
    }
}
