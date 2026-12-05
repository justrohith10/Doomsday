using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;

namespace DoomsdayLauncher;

public partial class MainWindow : Window
{
    private readonly string _root;
    private readonly string _bin;
    private readonly string _logPath;
    private readonly DispatcherTimer _timer;
    private Process? _gameProc;

    public MainWindow()
    {
        InitializeComponent();
        _root = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        _bin = Path.Combine(_root, "bin");
        _logPath = Path.Combine(_root, "logs", "play.log");

        LoadConfig();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
        _timer.Tick += (_, _) => RefreshState();
        _timer.Start();
        RefreshState();
    }

    private void LoadConfig()
    {
        var gameDirFile = Path.Combine(_root, "game-dir.txt");
        if (File.Exists(gameDirFile))
            GameDirBox.Text = File.ReadLines(gameDirFile).FirstOrDefault()?.Trim() ?? @"F:\GTA6";
        else
            GameDirBox.Text = @"F:\GTA6";

        var ini = Path.Combine(_root, "options.ini");
        if (File.Exists(ini))
        {
            foreach (var raw in File.ReadAllLines(ini))
            {
                var line = raw.Split(new[] { ';', '#' }, 2)[0].Trim();
                if (string.IsNullOrEmpty(line)) continue;
                var parts = line.Split('=', 2);
                if (parts.Length != 2) continue;
                var k = parts[0].Trim().ToLowerInvariant();
                var v = parts[1].Trim().ToLowerInvariant();
                if (k == "frame_rate") SelectCombo(FpsBox, v);
                if (k == "stream_budget") SelectCombo(BudgetBox, v);
            }
        }
    }

    private static void SelectCombo(ComboBox box, string value)
    {
        for (int i = 0; i < box.Items.Count; i++)
        {
            if (box.Items[i] is ComboBoxItem item &&
                string.Equals(item.Content?.ToString(), value, StringComparison.OrdinalIgnoreCase))
            {
                box.SelectedIndex = i;
                return;
            }
        }
    }

    private string SelectedText(ComboBox box) =>
        (box.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";

    private void SaveConfig()
    {
        var gameDir = GameDirBox.Text.Trim();
        if (!string.IsNullOrEmpty(gameDir))
            File.WriteAllText(Path.Combine(_root, "game-dir.txt"), gameDir);

        var fps = SelectedText(FpsBox);
        var budget = SelectedText(BudgetBox);
        var iniContent =
            "; Doomsday Launcher options\r\n" +
            $"frame_rate = {fps}\r\n" +
            $"stream_budget = {budget}\r\n";
        File.WriteAllText(Path.Combine(_root, "options.ini"), iniContent);
    }

    private void Launch(string exeName)
    {
        if (_gameProc != null && !_gameProc.HasExited) return;

        SaveConfig();
        var gameDir = GameDirBox.Text.Trim();
        var titleExe = Path.Combine(gameDir, "game_scarlett_master.exe");
        if (!File.Exists(titleExe))
        {
            MessageBox.Show($"game_scarlett_master.exe not found in:\n{gameDir}", "Doomsday Launcher", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var hostExe = Path.Combine(_bin, exeName);
        if (!File.Exists(hostExe))
        {
            MessageBox.Show($"Executable not found:\n{hostExe}", "Doomsday Launcher", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        var cacheDir = Path.Combine(_root, "cache");
        var dataDir = Path.Combine(_root, "data");
        var logsDir = Path.Combine(_root, "logs");
        Directory.CreateDirectory(cacheDir);
        Directory.CreateDirectory(dataDir);
        Directory.CreateDirectory(logsDir);

        var fps = SelectedText(FpsBox);
        var budget = SelectedText(BudgetBox);
        var seriesS = ConsoleBox.SelectedIndex == 0;

        var args = $"run \"{titleExe}\" --execute";
        if (seriesS) args += " --console series-s";
        if (!string.Equals(budget, "default", StringComparison.OrdinalIgnoreCase))
            args += $" --stream-budget {budget}";
        args += " --";
        if (SkipIntroBox.IsChecked == true) args += " -skipToIIS";

        var psi = new ProcessStartInfo
        {
            FileName = hostExe,
            Arguments = args,
            WorkingDirectory = _root,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        foreach (var k in psi.Environment.Keys.Where(k => k.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase)).ToList())
            psi.Environment.Remove(k);

        psi.Environment["LARP_CACHE_DIR"] = cacheDir;
        psi.Environment["LARP_DATA_DIR"] = dataDir;
        psi.Environment["LARP_FRAME_RATE"] = fps;
        psi.Environment["LARP_DLSS_PATH"] = Path.Combine(_bin, "dlss");
        psi.Environment["LARP_FSR_PATH"] = Path.Combine(_bin, "fsr");

        LogBox.Text = $"Starting {exeName} ({(seriesS ? "Series S" : "Series X")}, {fps} FPS, budget={budget})...\r\n";

        try
        {
            _gameProc = new Process { StartInfo = psi, EnableRaisingEvents = true };
            var logWriter = new StreamWriter(new FileStream(_logPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite)) { AutoFlush = true };
            object lockObj = new();

            _gameProc.OutputDataReceived += (_, e) =>
            {
                if (e.Data == null) return;
                lock (lockObj) { logWriter.WriteLine(e.Data); }
            };
            _gameProc.ErrorDataReceived += (_, e) =>
            {
                if (e.Data == null) return;
                lock (lockObj) { logWriter.WriteLine(e.Data); }
            };
            _gameProc.Exited += (_, _) =>
            {
                lock (lockObj) { logWriter.Dispose(); }
                Dispatcher.Invoke(RefreshState);
            };

            _gameProc.Start();
            _gameProc.BeginOutputReadLine();
            _gameProc.BeginErrorReadLine();
            RefreshState();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to start:\n{ex.Message}", "Doomsday Launcher", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void RefreshState()
    {
        bool running = _gameProc != null && !_gameProc.HasExited;
        PlayBtn.IsEnabled = !running;
        PlayOrigBtn.IsEnabled = !running;
        StopBtn.IsEnabled = running;
        StatusText.Text = running
            ? $"Running ({_gameProc!.ProcessName}.exe PID {_gameProc.Id}) · Data & cache: {_root}"
            : $"Ready · Data, cache, saves & logs: {_root}";

        if (File.Exists(_logPath))
        {
            try
            {
                using var fs = new FileStream(_logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var sr = new StreamReader(fs);
                var lines = sr.ReadToEnd().Split('\n');
                var tail = string.Join("\n", lines.Skip(Math.Max(0, lines.Length - 80)));
                if (LogBox.Text != tail)
                {
                    LogBox.Text = tail;
                    LogBox.ScrollToEnd();
                }
            }
            catch { }
        }
    }

    private void PlayDoomsday_Click(object sender, RoutedEventArgs e)
    {
        var target = File.Exists(Path.Combine(_bin, "doomsday.exe")) ? "doomsday.exe" : "larp.exe";
        Launch(target);
    }

    private void PlayBackup_Click(object sender, RoutedEventArgs e) => Launch("larp.exe");

    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_gameProc != null && !_gameProc.HasExited)
                _gameProc.Kill(entireProcessTree: true);
        }
        catch { }
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Select game_scarlett_master.exe",
            Filter = "game_scarlett_master.exe|game_scarlett_master.exe|All executables|*.exe"
        };
        if (dlg.ShowDialog() == true)
            GameDirBox.Text = Path.GetDirectoryName(dlg.FileName) ?? GameDirBox.Text;
    }

    private void OpenFolder(string rel)
    {
        var path = Path.Combine(_root, rel);
        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
    }

    private void OpenSaves_Click(object sender, RoutedEventArgs e) => OpenFolder(@"data\7952987A\saves");
    private void OpenCache_Click(object sender, RoutedEventArgs e) => OpenFolder("cache");
    private void OpenData_Click(object sender, RoutedEventArgs e) => OpenFolder("data");

    private void OpenLog_Click(object sender, RoutedEventArgs e)
    {
        if (File.Exists(_logPath))
            Process.Start(new ProcessStartInfo(_logPath) { UseShellExecute = true });
        else
            OpenFolder("logs");
    }
}
