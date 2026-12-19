using System.Drawing.Drawing2D;
using MouseButtons.Hook;

namespace MouseButtons;

internal static class AppIcon
{
    public static Icon Create()
    {
        using var bitmap = new Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);
            using var pen = new Pen(Color.White, 1.7f);
            graphics.DrawEllipse(pen, 7, 9, 18, 14);
            graphics.DrawLine(pen, 11, 12, 15, 12);
            graphics.DrawLine(pen, 17, 12, 22, 12);
        }

        var handle = bitmap.GetHicon();
        try
        {
            using var temporary = Icon.FromHandle(handle);
            return (Icon)temporary.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(handle);
        }
    }
}
