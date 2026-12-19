namespace MouseButtons.Config;

internal sealed class KeyBinding
{
    public int ScanCode { get; init; }

    public bool Extended { get; init; }

    public string Name { get; init; } = "";
}
