using System;
using System.IO;
using System.Windows;

namespace DoomsdayLauncher;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, ex) =>
        {
            LogCrash(ex.Exception);
            MessageBox.Show($"Launcher error:\n{ex.Exception.Message}", "Doomsday Launcher", MessageBoxButton.OK, MessageBoxImage.Error);
            ex.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, ex) =>
        {
            if (ex.ExceptionObject is Exception err) LogCrash(err);
        };

        base.OnStartup(e);
        var win = new MainWindow();
        MainWindow = win;
        win.Show();
    }

    private static void LogCrash(Exception ex)
    {
        try
        {
            var logs = Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(logs);
            File.AppendAllText(Path.Combine(logs, "launcher-error.log"), $"[{DateTime.Now:O}] {ex}\r\n");
        }
        catch { }
    }
}
