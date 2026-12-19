namespace MouseButtons;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        using var instance = new Mutex(false, @"Local\MouseButtons");
        var ownsInstance = false;
        try
        {
            ownsInstance = instance.WaitOne(0);
        }
        catch (AbandonedMutexException)
        {
            ownsInstance = true;
        }

        if (!ownsInstance)
        {
            try
            {
                using var existing = EventWaitHandle.OpenExisting(@"Local\MouseButtons.Show");
                existing.Set();
            }
            catch (WaitHandleCannotBeOpenedException)
            {
            }

            return;
        }

        using var showGate = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\MouseButtons.Show");
        var show = args.Any(arg => arg.Equals("--show", StringComparison.OrdinalIgnoreCase));
        try
        {
            Application.Run(new TrayApplicationContext(show));
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Кнопки мыши", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
