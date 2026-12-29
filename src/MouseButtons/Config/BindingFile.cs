namespace MouseButtons.Config;

internal sealed class BindingFile
{
    public KeyBinding? Front { get; init; }

    public KeyBinding? Rear { get; init; }

    public bool Swap { get; init; }

    public bool LogicalFront(bool physicalFront) => Swap ? !physicalFront : physicalFront;
}
