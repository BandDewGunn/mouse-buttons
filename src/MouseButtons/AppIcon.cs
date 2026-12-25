namespace MouseButtons;

internal static class AppIcon
{
    public static Icon Create()
    {
        using var stream = typeof(AppIcon).Assembly.GetManifestResourceStream("MouseButtons.app.ico")
            ?? throw new InvalidOperationException("Не найден ресурс иконки приложения.");
        return new Icon(stream);
    }
}
