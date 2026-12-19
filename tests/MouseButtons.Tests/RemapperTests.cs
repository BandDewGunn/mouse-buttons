using System.Runtime.InteropServices;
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
