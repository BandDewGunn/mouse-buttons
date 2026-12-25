using MouseButtons.Config;

namespace MouseButtons.Hook;

internal static class UsKeyNames
{
    private static nint _layout;

    public static KeyBinding FromScan(uint scanCode, bool extended)
    {
        if (!extended && scanCode == 0x55)
        {
            return new KeyBinding
            {
                ScanCode = 0x55,
                Extended = false,
                Name = "Fn",
            };
        }

        if (!extended && scanCode == 0x45)
        {
            return new KeyBinding
            {
                ScanCode = 0x45,
                Extended = false,
                Name = "Pause",
            };
        }

        if (extended && scanCode == 0x45)
        {
            return new KeyBinding
            {
                ScanCode = 0x45,
                Extended = true,
                Name = "Num Lock",
            };
        }

        if (extended && scanCode == 0x2E)
        {
            return new KeyBinding
            {
                ScanCode = 0x2E,
                Extended = true,
                Name = "Volume Up",
            };
        }

        if (extended && scanCode == 0x30)
        {
            return new KeyBinding
            {
                ScanCode = 0x30,
                Extended = true,
                Name = "Volume Down",
            };
        }

        if (!extended && NumpadName(scanCode) is string numpadName)
        {
            return new KeyBinding
            {
                ScanCode = (int)scanCode,
                Extended = false,
                Name = numpadName,
            };
        }

        EnsureLayout();
        var lookup = extended ? scanCode | 0xE000 : scanCode;
        var virtualKey = NativeMethods.MapVirtualKeyEx(lookup, NativeMethods.MapvkVscToVkEx, _layout);
        var name = NameForVirtualKey(virtualKey);
        if (name.Length == 0)
            name = CharacterFor(virtualKey, scanCode);
        if (name.Length == 0)
            name = $"Scan {scanCode:X2}";

        return new KeyBinding
        {
            ScanCode = (int)scanCode,
            Extended = extended,
            Name = name,
        };
    }

    private static string? NumpadName(uint scanCode) => scanCode switch
    {
        0x52 => "Num 0",
        0x4F => "Num 1",
        0x50 => "Num 2",
        0x51 => "Num 3",
        0x4B => "Num 4",
        0x4C => "Num 5",
        0x4D => "Num 6",
        0x47 => "Num 7",
        0x48 => "Num 8",
        0x49 => "Num 9",
        0x53 => "Num .",
        _ => null,
    };

    public static string NameForVirtualKey(uint virtualKey)
    {
        if (virtualKey is >= 0x41 and <= 0x5A)
            return ((char)virtualKey).ToString();
        if (virtualKey is >= 0x30 and <= 0x39)
            return ((char)virtualKey).ToString();
        if (virtualKey is >= 0x70 and <= 0x87)
            return "F" + (virtualKey - 0x6F);

        return virtualKey switch
        {
            0x20 => "Space",
            0x0D => "Enter",
            0x09 => "Tab",
            0x08 => "Backspace",
            0x1B => "Esc",
            0x25 => "Left",
            0x26 => "Up",
            0x27 => "Right",
            0x28 => "Down",
            0x2D => "Insert",
            0x2E => "Delete",
            0x24 => "Home",
            0x23 => "End",
            0x21 => "Page Up",
            0x22 => "Page Down",
            0x14 => "Caps Lock",
            0x90 => "Num Lock",
            0x91 => "Scroll Lock",
            0x13 => "Pause",
            0x2C => "Print Screen",
            0xAE => "Volume Down",
            0xAF => "Volume Up",
            0xA0 => "Left Shift",
            0xA1 => "Right Shift",
            0x10 => "Shift",
            0xA2 => "Left Ctrl",
            0xA3 => "Right Ctrl",
            0x11 => "Ctrl",
            0xA4 => "Left Alt",
            0xA5 => "Right Alt",
            0x12 => "Alt",
            0x5B => "Left Win",
            0x5C => "Right Win",
            0x5D => "Menu",
            0x60 => "Num 0",
            0x61 => "Num 1",
            0x62 => "Num 2",
            0x63 => "Num 3",
            0x64 => "Num 4",
            0x65 => "Num 5",
            0x66 => "Num 6",
            0x67 => "Num 7",
            0x68 => "Num 8",
            0x69 => "Num 9",
            0x6A => "Num *",
            0x6B => "Num +",
            0x6D => "Num -",
            0x6E => "Num .",
            0x6F => "Num /",
            0xBA => ";",
            0xBB => "=",
            0xBC => ",",
            0xBD => "-",
            0xBE => ".",
            0xBF => "/",
            0xC0 => "`",
            0xDB => "[",
            0xDC => "\\",
            0xDD => "]",
            0xDE => "'",
            _ => "",
        };
    }

    private static void EnsureLayout()
    {
        if (_layout != 0)
            return;

        var previous = NativeMethods.GetKeyboardLayout(0);
        _layout = NativeMethods.LoadKeyboardLayout("00000409", NativeMethods.KlfNotellshell);
        if (previous != 0 && previous != _layout)
            NativeMethods.ActivateKeyboardLayout(previous, NativeMethods.KlfNotellshell);
    }

    private static string CharacterFor(uint virtualKey, uint scanCode)
    {
        if (_layout == 0 || virtualKey == 0)
            return "";

        var state = new byte[256];
        var buffer = new System.Text.StringBuilder(8);
        var written = NativeMethods.ToUnicodeEx(virtualKey, scanCode, state, buffer, buffer.Capacity, 0, _layout);
        if (written <= 0)
            return "";

        var character = buffer[0];
        if (char.IsControl(character) || char.IsWhiteSpace(character))
            return "";

        return char.ToUpperInvariant(character).ToString();
    }
}
