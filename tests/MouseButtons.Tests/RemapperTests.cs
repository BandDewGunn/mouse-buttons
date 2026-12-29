using System.Runtime.InteropServices;
using MouseButtons;
using MouseButtons.Config;
using MouseButtons.Hook;

namespace MouseButtons.Tests;

public class BindingStoreTests
{
    [Fact]
    public void MissingFile_StartsEmpty()
    {
        var path = Path.Combine(Path.GetTempPath(), "mouse-buttons-tests", Guid.NewGuid().ToString("N"), "bindings.json");
        var store = new BindingStore(path);

        Assert.Null(store.Current.Front);
        Assert.Null(store.Current.Rear);
        Assert.False(store.Current.Swap);
    }

    [Fact]
    public void Set_RoundTripsBothSides()
    {
        var path = Path.Combine(Path.GetTempPath(), "mouse-buttons-tests", Guid.NewGuid().ToString("N"), "bindings.json");
        var store = new BindingStore(path);
        store.Set(Side.Front, new KeyBinding { ScanCode = 0x1E, Extended = false, Name = "A" });
        store.Set(Side.Rear, new KeyBinding { ScanCode = 0x1D, Extended = true, Name = "Right Ctrl" });

        var loaded = new BindingStore(path);

        Assert.Equal("A", loaded.Current.Front!.Name);
        Assert.Equal(0x1E, loaded.Current.Front.ScanCode);
        Assert.False(loaded.Current.Front.Extended);
        Assert.Equal("Right Ctrl", loaded.Current.Rear!.Name);
        Assert.True(loaded.Current.Rear.Extended);
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public void Set_RoundTripsCombo()
    {
        var path = Path.Combine(Path.GetTempPath(), "mouse-buttons-tests", Guid.NewGuid().ToString("N"), "bindings.json");
        var store = new BindingStore(path);
        store.Set(Side.Front, KeyBinding.FromKeys(
        [
            new KeyBinding { ScanCode = 0x1D, Extended = false, Name = "Left Ctrl" },
            new KeyBinding { ScanCode = 0x2E, Extended = false, Name = "C" },
        ]));

        var loaded = new BindingStore(path);

        Assert.Equal("Left Ctrl + C", loaded.Current.Front!.Name);
        Assert.Equal(2, loaded.Current.Front.Sequence.Count);
        Assert.Equal(0x1D, loaded.Current.Front.Sequence[0].ScanCode);
        Assert.Equal("C", loaded.Current.Front.Sequence[1].Name);
        Assert.Null(loaded.Current.Front.Sequence[0].Keys);
    }

    [Fact]
    public void Set_RoundTripsMaxCombo()
    {
        var path = Path.Combine(Path.GetTempPath(), "mouse-buttons-tests", Guid.NewGuid().ToString("N"), "bindings.json");
        var store = new BindingStore(path);
        var keys = Enumerable.Range(0, KeyBinding.MaxComboKeys)
            .Select(index => new KeyBinding { ScanCode = index + 1, Extended = false, Name = "K" + index })
            .ToArray();
        store.Set(Side.Front, KeyBinding.FromKeys(keys));

        var loaded = new BindingStore(path);

        Assert.Equal(32, KeyBinding.MaxComboKeys);
        Assert.Equal(32, loaded.Current.Front!.Sequence.Count);
        Assert.Equal("K0 + K1", loaded.Current.Front.Name[..7]);
        Assert.Equal("K31", loaded.Current.Front.Sequence[31].Name);
    }

    [Fact]
    public void LegacySingleKeyJson_StillLoads()
    {
        var directory = Path.Combine(Path.GetTempPath(), "mouse-buttons-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "bindings.json");
        File.WriteAllText(path, """
            {
              "front": { "scanCode": 30, "extended": false, "name": "A" }
            }
            """);

        var store = new BindingStore(path);

        Assert.Equal("A", store.Current.Front!.Name);
        Assert.Equal(0x1E, store.Current.Front.ScanCode);
        Assert.Single(store.Current.Front.Sequence);
        Assert.Null(store.Current.Front.Keys);
    }

    [Fact]
    public void Clear_RestoresDefaults()
    {
        var path = Path.Combine(Path.GetTempPath(), "mouse-buttons-tests", Guid.NewGuid().ToString("N"), "bindings.json");
        var store = new BindingStore(path);
        store.Set(Side.Front, new KeyBinding { ScanCode = 0x1E, Extended = false, Name = "A" });
        store.Set(Side.Rear, new KeyBinding { ScanCode = 0x1D, Extended = true, Name = "Right Ctrl" });

        store.Clear();
        var loaded = new BindingStore(path);

        Assert.Null(loaded.Current.Front);
        Assert.Null(loaded.Current.Rear);
        Assert.False(loaded.Current.Swap);
    }

    [Fact]
    public void Swap_RoundTripsAndSurvivesBindingChanges()
    {
        var path = Path.Combine(Path.GetTempPath(), "mouse-buttons-tests", Guid.NewGuid().ToString("N"), "bindings.json");
        var store = new BindingStore(path);
        store.SetSwap(true);
        store.Set(Side.Front, new KeyBinding { ScanCode = 0x1E, Extended = false, Name = "A" });
        store.Clear();

        var loaded = new BindingStore(path);

        Assert.True(loaded.Current.Swap);
        Assert.Null(loaded.Current.Front);
        Assert.True(loaded.Current.LogicalFront(physicalFront: false));
        Assert.False(loaded.Current.LogicalFront(physicalFront: true));
    }

    [Fact]
    public void LegacyJson_LeavesSwapOff()
    {
        var directory = Path.Combine(Path.GetTempPath(), "mouse-buttons-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "bindings.json");
        File.WriteAllText(path, """
            {
              "front": { "scanCode": 30, "extended": false, "name": "A" }
            }
            """);

        var store = new BindingStore(path);

        Assert.Equal("A", store.Current.Front!.Name);
        Assert.False(store.Current.Swap);
        Assert.True(store.Current.LogicalFront(physicalFront: true));
    }

    [Fact]
    public void CorruptFile_StartsEmpty()
    {
        var directory = Path.Combine(Path.GetTempPath(), "mouse-buttons-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "bindings.json");
        File.WriteAllText(path, "{ this is not json");

        var store = new BindingStore(path);

        Assert.Null(store.Current.Front);
        Assert.Null(store.Current.Rear);
    }
}

public class KeyNameTests
{
    [Theory]
    [InlineData(0x41u, "A")]
    [InlineData(0x70u, "F1")]
    [InlineData(0x25u, "Left")]
    [InlineData(0xA2u, "Left Ctrl")]
    [InlineData(0x20u, "Space")]
    public void VirtualKey_HasEnglishName(uint virtualKey, string name)
    {
        Assert.Equal(name, UsKeyNames.NameForVirtualKey(virtualKey));
    }

    [Fact]
    public void PhysicalA_IsNamedFromUsLayout()
    {
        var binding = UsKeyNames.FromScan(0x1E, false);

        Assert.Equal("A", binding.Name);
        Assert.Equal(0x1E, binding.ScanCode);
        Assert.False(binding.Extended);
    }

    [Fact]
    public void RightCtrl_UsesExtendedScan()
    {
        var binding = UsKeyNames.FromScan(0x1D, true);

        Assert.Equal("Right Ctrl", binding.Name);
        Assert.True(binding.Extended);
    }

    [Fact]
    public void LeftArrow_IsNamedLeft()
    {
        var binding = UsKeyNames.FromScan(0x4B, true);

        Assert.Equal("Left", binding.Name);
    }

    [Fact]
    public void Pause_IsNamedPause()
    {
        var binding = UsKeyNames.FromScan(0x45, false);

        Assert.Equal("Pause", binding.Name);
        Assert.False(binding.Extended);
    }

    [Fact]
    public void PrintScreen_UsesExtendedScan()
    {
        var binding = UsKeyNames.FromScan(0x37, true);

        Assert.Equal("Print Screen", binding.Name);
        Assert.True(binding.Extended);
    }

    [Fact]
    public void Escape_CanBeAssignedFromScan()
    {
        var binding = UsKeyNames.FromScan(0x01, false);

        Assert.Equal("Esc", binding.Name);
        Assert.Equal(0x01, binding.ScanCode);
        Assert.False(binding.Extended);
    }

    [Fact]
    public void NumpadDivide_UsesExtendedScan()
    {
        var binding = UsKeyNames.FromScan(0x35, true);

        Assert.Equal("Num /", binding.Name);
        Assert.True(binding.Extended);
    }

    [Fact]
    public void NumpadSeven_IsNamedNum7()
    {
        var binding = UsKeyNames.FromScan(0x47, false);

        Assert.Equal("Num 7", binding.Name);
        Assert.False(binding.Extended);
    }

    [Fact]
    public void NumLock_UsesExtendedScan()
    {
        var binding = UsKeyNames.FromScan(0x45, true);

        Assert.Equal("Num Lock", binding.Name);
        Assert.True(binding.Extended);
    }

    [Fact]
    public void VolumeUp_UsesExtendedScan()
    {
        var binding = UsKeyNames.FromScan(0x2E, true);

        Assert.Equal("Volume Up", binding.Name);
        Assert.True(binding.Extended);
    }

    [Fact]
    public void VolumeDown_UsesExtendedScan()
    {
        var binding = UsKeyNames.FromScan(0x30, true);

        Assert.Equal("Volume Down", binding.Name);
        Assert.True(binding.Extended);
    }
}

public class KeyboardWindowTests
{
    [Fact]
    public void KeyboardArt_FitsEscAndFunctionKeys()
    {
        Assert.Equal(1040, KeyboardForm.KeyboardWidth);
        Assert.Equal(384, KeyboardForm.KeyboardHeight);
        Assert.Equal(1040, KeyboardForm.DesignWidth);
        Assert.Equal(384, KeyboardForm.DesignHeight);
    }
}

public class InputLayoutTests
{
    [Fact]
    public void KeyboardInput_HasNativeSize()
    {
        var expected = Environment.Is64BitProcess ? 40 : 28;
        Assert.Equal(expected, Marshal.SizeOf<INPUT>());
    }
}

public class ButtonTestFocusTests
{
    [Fact]
    public void EmptyHandle_IsNotForeground()
    {
        Assert.False(NativeMethods.IsForegroundOwnedBy(0));
    }
}
