using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace DoomsdayLauncher;

public partial class MainWindow : Window
{
    private readonly string _root;
    private readonly string _bin;
    private readonly string _logPath;
    private DispatcherTimer? _timer;
    private Process? _gameProc;
    private bool _loading;

    public MainWindow()
    {
        InitializeComponent();
        _root = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        _bin = Path.Combine(_root, "bin");
        _logPath = Path.Combine(_root, "logs", "play.log");
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        SideRootText.Text = _root;
        LoadConfig();
        ShowTab("Home");

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000) };
        _timer.Tick += (_, _) => RefreshState();
        _timer.Start();
        RefreshState();
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && b.Tag is string tag) ShowTab(tag);
    }

    private void ShowTab(string tab)
    {
        ViewHome.Visibility = tab == "Home" ? Visibility.Visible : Visibility.Collapsed;
        ViewSettings.Visibility = tab == "Settings" ? Visibility.Visible : Visibility.Collapsed;
        ViewLogs.Visibility = tab == "Logs" ? Visibility.Visible : Visibility.Collapsed;
        ViewSaves.Visibility = tab == "Saves" ? Visibility.Visible : Visibility.Collapsed;
        ViewHelp.Visibility = tab == "Help" ? Visibility.Visible : Visibility.Collapsed;

        foreach (var btn in new[] { NavHome, NavSettings, NavLogs, NavSaves, NavHelp })
        {
            bool active = (btn.Tag as string) == tab;
            btn.Background = active ? new SolidColorBrush(Color.FromRgb(16, 36, 23)) : Brushes.Transparent;
            btn.Foreground = active ? new SolidColorBrush(Color.FromRgb(74, 222, 128)) : new SolidColorBrush(Color.FromRgb(134, 169, 146));
        }
        if (tab == "Saves") RefreshSaves();
    }

    private void LoadConfig()
    {
        _loading = true;
        try
        {
            var gameDirFile = Path.Combine(_root, "game-dir.txt");
            GameDirBox.Text = File.Exists(gameDirFile)
                ? (File.ReadLines(gameDirFile).FirstOrDefault()?.Trim() ?? @"F:\GTA6")
                : @"F:\GTA6";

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
        finally { _loading = false; }
        UpdateSubtitle();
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

    private void QuickSetting_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_loading && IsLoaded) UpdateSubtitle();
    }

    private void UpdateSubtitle()
    {
        if (HeroSub == null) return;
        var con = ConsoleBox.SelectedIndex == 0 ? "Series S" : "Series X";
        var fps = SelectedText(FpsBox);
        var bud = SelectedText(BudgetBox);
        HeroSub.Text = $"{con} · {fps} FPS cap · stream budget {bud}";
    }

    private void SaveConfig()
    {
        var gameDir = GameDirBox.Text.Trim();
        if (!string.IsNullOrEmpty(gameDir))
            File.WriteAllText(Path.Combine(_root, "game-dir.txt"), gameDir);

        var fps = SelectedText(FpsBox);
        var budget = SelectedText(BudgetBox);
        File.WriteAllText(Path.Combine(_root, "options.ini"),
            "; Doomsday Launcher options\r\n" +
            $"frame_rate = {fps}\r\n" +
            $"stream_budget = {budget}\r\n");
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

        try
        {
            _gameProc = new Process { StartInfo = psi, EnableRaisingEvents = true };
            var logWriter = new StreamWriter(new FileStream(_logPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite)) { AutoFlush = true };
            object lockObj = new();

            _gameProc.OutputDataReceived += (_, e) => { if (e.Data != null) lock (lockObj) { logWriter.WriteLine(e.Data); } };
            _gameProc.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (lockObj) { logWriter.WriteLine(e.Data); } };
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
        HeroEyebrow.Text = running ? "RUNNING" : "READY TO PLAY";
        StatusDot.Fill = running ? new SolidColorBrush(Color.FromRgb(74, 222, 128)) : new SolidColorBrush(Color.FromRgb(34, 197, 94));
        StatusText.Text = running
            ? $"Running {_gameProc!.ProcessName}.exe (PID {_gameProc.Id})"
            : $"Data, cache, saves & logs: {_root}";

        if (!File.Exists(_logPath)) return;
        try
        {
            using var fs = new FileStream(_logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var sr = new StreamReader(fs);
            var text = sr.ReadToEnd();
            var lines = text.Split('\n');
            var tail = string.Join("\n", lines.Skip(Math.Max(0, lines.Length - 80)));
            if (LogBox.Text != tail)
            {
                LogBox.Text = tail;
                HomeLogBox.Text = tail;
                LogBox.ScrollToEnd();
                HomeLogBox.ScrollToEnd();
            }

            for (int i = lines.Length - 1; i >= Math.Max(0, lines.Length - 60); i--)
            {
                var l = lines[i];
                var fm = Regex.Match(l, @"([0-9]+\.[0-9]+)\s+fps,\s+([0-9]+\.[0-9]+)\s+ms/frame");
                if (fm.Success) { StatFps.Text = $"{fm.Groups[1].Value} fps"; break; }
            }
            for (int i = lines.Length - 1; i >= Math.Max(0, lines.Length - 60); i--)
            {
                var l = lines[i];
                var mm = Regex.Match(l, @"committed\s+(\d+)\s+MB.*card's own\s+(\d+)\s+MB in use of a budget of\s+(\d+)\s+MB");
                if (mm.Success)
                {
                    StatRam.Text = $"{mm.Groups[1].Value} MB";
                    StatVram.Text = $"{mm.Groups[2].Value}/{mm.Groups[3].Value} MB";
                    break;
                }
            }
        }
        catch { }
    }

    private void RefreshSaves()
    {
        SavesList.Items.Clear();
        var dir = Path.Combine(_root, "data", "7952987A", "saves", "0009000000000001", "00000000-0000-0000-0000-00007952987a");
        if (!Directory.Exists(dir))
        {
            SavesList.Items.Add("No save containers found yet.");
            return;
        }
        foreach (var d in Directory.GetDirectories(dir))
        {
            var info = new DirectoryInfo(d);
            SavesList.Items.Add($"{info.Name}   (modified {info.LastWriteTime:yyyy-MM-dd HH:mm})");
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
