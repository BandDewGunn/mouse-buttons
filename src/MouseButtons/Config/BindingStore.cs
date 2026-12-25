using System.Text.Json;
using System.Text.Json.Serialization;

namespace MouseButtons.Config;

internal sealed class BindingStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly string _path;
    private volatile BindingFile _current;

    public BindingStore()
        : this(DefaultPath)
    {
    }

    public BindingStore(string path)
    {
        _path = path;
        _current = Read();
    }

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MouseButtons",
        "bindings.json");

    public BindingFile Current => _current;

    public void Set(Side side, KeyBinding binding)
    {
        var current = _current;
        var next = new BindingFile
        {
            Front = side == Side.Front ? binding : current.Front,
            Rear = side == Side.Rear ? binding : current.Rear,
        };

        Save(next);
    }

    public void Clear() => Save(new BindingFile());

    private void Save(BindingFile next)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var temp = _path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(next, JsonOptions));
        File.Move(temp, _path, overwrite: true);
        _current = next;
    }

    private BindingFile Read()
    {
        try
        {
            if (!File.Exists(_path))
                return new BindingFile();

            return JsonSerializer.Deserialize<BindingFile>(File.ReadAllText(_path), JsonOptions)
                ?? new BindingFile();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return new BindingFile();
        }
    }
}
