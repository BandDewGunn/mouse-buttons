using System.Reflection;

namespace MouseButtons;

internal static class AppVersion
{
    public static string Current { get; } = Read();

    private static string Read()
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        if (version is null)
            return "4.0.3";

        return $"{version.Major}.{version.Minor}.{version.Build}";
    }
}
