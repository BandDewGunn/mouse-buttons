using System.Text.Json.Serialization;

namespace MouseButtons.Config;

internal sealed class KeyBinding
{
    public const int MaxComboKeys = 32;

    public int ScanCode { get; init; }

    public bool Extended { get; init; }

    public string Name { get; init; } = "";

    public KeyBinding[]? Keys { get; init; }

    [JsonIgnore]
    public IReadOnlyList<KeyBinding> Sequence =>
        Keys is { Length: > 0 } ? Keys : [this];

    public static KeyBinding FromKeys(IReadOnlyList<KeyBinding> keys)
    {
        if (keys.Count == 0)
            throw new ArgumentException("Нужна хотя бы одна клавиша.", nameof(keys));
        if (keys.Count == 1)
            return keys[0];

        var first = keys[0];
        return new KeyBinding
        {
            ScanCode = first.ScanCode,
            Extended = first.Extended,
            Name = string.Join(" + ", keys.Select(key => key.Name)),
            Keys = keys.ToArray(),
        };
    }
}
