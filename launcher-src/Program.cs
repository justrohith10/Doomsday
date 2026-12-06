using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using Path = System.IO.Path;

namespace DoomsdayLauncher;

public static class Program
{
    [STAThread]
    public static void Main()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex) LogCrash(ex);
        };
        var app = new Application();
        app.DispatcherUnhandledException += (_, e) =>
        {
            LogCrash(e.Exception);
            MessageBox.Show($"Launcher error:\n{e.Exception.Message}", "Doomsday Launcher", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        };
        app.Run(new DoomsdayWindow());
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

public sealed class DoomsdayWindow : Window
{
    private static readonly Brush BgDeep = Brush("#060A07");
    private static readonly Brush BgSide = Brush("#09110C");
    private static readonly Brush BgCard = Brush("#0D1711");
    private static readonly Brush BgInputDark = Brush("#111F16");
    private static readonly Brush BgComboLight = Brush("#DCFCE7");
    private static readonly Brush TextBlack = Brush("#050806");
    private static readonly Brush BorderGreen = Brush("#1F4B2F");
    private static readonly Brush AccentGreen = Brush("#22C55E");
    private static readonly Brush AccentLight = Brush("#4ADE80");
    private static readonly Brush TextMain = Brush("#E6F4EA");
    private static readonly Brush TextMuted = Brush("#8AA995");

    private readonly string _root;
    private readonly string _bin;
    private readonly string _logPath;
    private Process? _gameProc;
    private DispatcherTimer? _timer;
    private bool _loading;

    private readonly Button[] _navBtns;
    private readonly StackPanel _viewHome = new();
    private readonly StackPanel _viewSettings = new();
    private readonly Grid _viewLogs = new();
    private readonly Grid _viewSaves = new();
    private readonly StackPanel _viewHelp = new();

    private readonly Ellipse _statusDot = new() { Width = 8, Height = 8, Fill = AccentGreen, Margin = new Thickness(0, 0, 8, 0) };
    private readonly TextBlock _heroEyebrow = new() { Text = "READY TO PLAY", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = AccentLight };
    private readonly TextBlock _heroSub = new() { FontSize = 12.5, Foreground = TextMuted, Margin = new Thickness(0, 3, 0, 12) };
    private readonly TextBlock _statusText = new() { FontSize = 11.5, Foreground = TextMuted, Margin = new Thickness(0, 8, 0, 0) };

    private readonly Button _playBtn;
    private readonly Button _stopBtn;

    private readonly ComboBox _runtimeBox = new();
    private readonly ComboBox _consoleBox = new();
    private readonly ComboBox _fpsBox = new();
    private readonly ComboBox _budgetBox = new();
    private readonly TextBox _gameDirBox = new() { Background = BgInputDark, Foreground = TextMain, CaretBrush = AccentLight, BorderBrush = BorderGreen, BorderThickness = new Thickness(1), Padding = new Thickness(9, 6, 9, 6), FontSize = 12.5 };
    private readonly CheckBox _skipIntroBox = new() { Content = "Skip Intro (-skipToIIS)", IsChecked = false, Foreground = TextMain, FontSize = 12.5 };
    private readonly TextBox _extraEnvBox = new() { Background = BgDeep, Foreground = TextMain, CaretBrush = AccentLight, BorderBrush = BorderGreen, BorderThickness = new Thickness(1), Padding = new Thickness(8), FontFamily = new FontFamily("Consolas"), FontSize = 12, Height = 80, AcceptsReturn = true, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

    private readonly TextBlock _statFps = new() { Text = "–", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = AccentLight, Margin = new Thickness(0, 3, 0, 0) };
    private readonly TextBlock _statVram = new() { Text = "–", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = TextMain, Margin = new Thickness(0, 3, 0, 0) };
    private readonly TextBlock _statRam = new() { Text = "–", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = TextMain, Margin = new Thickness(0, 3, 0, 0) };
    private readonly TextBlock _statDraws = new() { Text = "–", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = TextMain, Margin = new Thickness(0, 3, 0, 0) };

    private readonly TextBox _fullLogBox = new() { Background = BgDeep, Foreground = Brush("#A7F3D0"), BorderBrush = BorderGreen, BorderThickness = new Thickness(1), FontFamily = new FontFamily("Consolas"), FontSize = 11.5, IsReadOnly = true, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, TextWrapping = TextWrapping.NoWrap };
    private readonly ListBox _savesList = new() { Background = BgDeep, Foreground = TextMain, BorderBrush = BorderGreen, FontFamily = new FontFamily("Consolas"), FontSize = 12 };

    public DoomsdayWindow()
    {
        _root = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        _bin = Path.Combine(_root, "bin");
        _logPath = Path.Combine(_root, "logs", "play.log");

        Title = "DOOMSDAY LAUNCHER";
        Width = 880;
        Height = 590;
        MinWidth = 780;
        MinHeight = 520;
        Background = BgDeep;
        Foreground = TextMain;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI");

        _playBtn = MakePrimaryButton("PLAY", (_, _) => LaunchSelected());
        _stopBtn = MakeStopButton("Close Game", (_, _) => StopGame());
        _stopBtn.IsEnabled = false;

        var navHome = MakeNavButton("Home");
        var navSettings = MakeNavButton("Settings");
        var navLogs = MakeNavButton("Logs");
        var navSaves = MakeNavButton("Saves");
        var navHelp = MakeNavButton("Help");
        _navBtns = new[] { navHome, navSettings, navLogs, navSaves, navHelp };

        var rootGrid = new Grid();
        rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
        rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // Sidebar
        var sideBorder = new Border { Background = BgSide, BorderBrush = BorderGreen, BorderThickness = new Thickness(0, 0, 1, 0), Padding = new Thickness(12, 16, 12, 16) };
        var sideDock = new DockPanel();

        var brandRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 0, 6, 20) };
        var badge = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = Brush("#0D2616"), BorderBrush = AccentGreen, BorderThickness = new Thickness(1.5), Margin = new Thickness(0, 0, 10, 0) };
        badge.Child = new TextBlock { Text = "A", FontWeight = FontWeights.ExtraBold, FontSize = 15, Foreground = AccentLight, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var brandTxt = new StackPanel();
        brandTxt.Children.Add(new TextBlock { Text = "DOOMSDAY", FontWeight = FontWeights.ExtraBold, FontSize = 14.5, Foreground = AccentGreen });
        brandTxt.Children.Add(new TextBlock { Text = "GTA VI · PC", FontSize = 10.5, Foreground = TextMuted });
        brandRow.Children.Add(badge);
        brandRow.Children.Add(brandTxt);
        DockPanel.SetDock(brandRow, Dock.Top);
        sideDock.Children.Add(brandRow);

        var navStack = new StackPanel();
        foreach (var b in _navBtns) navStack.Children.Add(b);
        DockPanel.SetDock(navStack, Dock.Top);
        sideDock.Children.Add(navStack);

        var sideFoot = new Border { VerticalAlignment = VerticalAlignment.Bottom, Background = BgCard, BorderBrush = BorderGreen, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(7), Padding = new Thickness(9) };
        var footStack = new StackPanel();
        footStack.Children.Add(new TextBlock { Text = "MULTI-BUILD LAUNCHER", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = AccentGreen });
        footStack.Children.Add(new TextBlock { Text = "Portable Build", FontSize = 10, Foreground = TextMuted, Margin = new Thickness(0, 2, 0, 0) });
        sideFoot.Child = footStack;
        DockPanel.SetDock(sideFoot, Dock.Bottom);
        sideDock.Children.Add(sideFoot);
        sideBorder.Child = sideDock;
        Grid.SetColumn(sideBorder, 0);
        rootGrid.Children.Add(sideBorder);

        // Main Content
        var mainHost = new Grid { Margin = new Thickness(20) };
        BuildHome();
        BuildSettings();
        BuildLogs();
        BuildSaves();
        BuildHelp();
        mainHost.Children.Add(_viewHome);
        mainHost.Children.Add(_viewSettings);
        mainHost.Children.Add(_viewLogs);
        mainHost.Children.Add(_viewSaves);
        mainHost.Children.Add(_viewHelp);
        Grid.SetColumn(mainHost, 1);
        rootGrid.Children.Add(mainHost);

        Content = rootGrid;

        Loaded += (_, _) =>
        {
            LoadConfig();
            ShowTab("Home");
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000) };
            _timer.Tick += (_, _) => RefreshState();
            _timer.Start();
            RefreshState();
        };
    }

    private void BuildHome()
    {
        // Hero Card
        var hero = MakeCard(new Thickness(20, 16, 20, 16), new Thickness(0, 0, 0, 12));
        var hs = new StackPanel();
        var eyeRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 5) };
        eyeRow.Children.Add(_statusDot);
        eyeRow.Children.Add(_heroEyebrow);
        hs.Children.Add(eyeRow);
        hs.Children.Add(new TextBlock { Text = "GTA VI · Doomsday", FontSize = 22, FontWeight = FontWeights.ExtraBold, Foreground = TextMain });
        hs.Children.Add(_heroSub);
        var btnRow = new StackPanel { Orientation = Orientation.Horizontal };
        _playBtn.Margin = new Thickness(0, 0, 10, 0);
        _stopBtn.Margin = new Thickness(0, 0, 10, 0);
        var fixQuick = MakeGhostButton("Fix Saves", (_, _) => FixSaves());
        btnRow.Children.Add(_playBtn);
        btnRow.Children.Add(_stopBtn);
        btnRow.Children.Add(fixQuick);
        hs.Children.Add(btnRow);
        hs.Children.Add(_statusText);
        hero.Child = hs;
        _viewHome.Children.Add(hero);

        // Game Folder Picker directly on Home
        var dirCard = MakeCard(new Thickness(16, 11, 16, 11), new Thickness(0, 0, 0, 12));
        var ds = new StackPanel();
        ds.Children.Add(new TextBlock { Text = "GTA VI Game Folder (game_scarlett_master.exe)", FontWeight = FontWeights.SemiBold, Foreground = AccentGreen, FontSize = 12, Margin = new Thickness(0, 0, 0, 6) });
        var dg = new Grid();
        dg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        dg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        dg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(_gameDirBox, 0);
        var browse = MakeGhostButton("Browse...", (_, _) => BrowseGameDir());
        browse.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(browse, 1);
        var autoBtn = MakeGhostButton("Auto-Find", (_, _) => AutoFindGameDir(notifyIfMissing: true));
        autoBtn.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(autoBtn, 2);
        dg.Children.Add(_gameDirBox);
        dg.Children.Add(browse);
        dg.Children.Add(autoBtn);
        ds.Children.Add(dg);
        dirCard.Child = ds;
        _viewHome.Children.Add(dirCard);

        // Quick Settings (4 columns: Build, Console, FPS, Stream Budget)
        var quick = MakeCard(new Thickness(16, 12, 16, 14), new Thickness(0, 0, 0, 12));
        var qg = new Grid();
        for (int i = 0; i < 4; i++) qg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        StyleCombo(_runtimeBox, new[] { "Doomsday (CNF)", "CNF-Larp (Backup)", "VIctory-NVIDIA (11.28)", "Foxhound (v0.8.2)" }, 0);
        StyleCombo(_consoleBox, new[] { "Series S (8GB)", "Series X" }, 0);
        StyleCombo(_fpsBox, new[] { "30", "40", "60" }, 2);
        StyleCombo(_budgetBox, new[] { "default", "2000", "2500", "3000", "3500" }, 2);

        qg.Children.Add(Labeled("Build / Launcher", _runtimeBox, 0, new Thickness(0, 0, 8, 0)));
        qg.Children.Add(Labeled("Console Profile", _consoleBox, 1, new Thickness(4, 0, 4, 0)));
        qg.Children.Add(Labeled("Frame Rate Cap", _fpsBox, 2, new Thickness(4, 0, 4, 0)));
        qg.Children.Add(Labeled("Stream Budget (MB)", _budgetBox, 3, new Thickness(8, 0, 0, 0)));
        quick.Child = qg;
        _viewHome.Children.Add(quick);

        // Compact 4-card Live Telemetry Strip
        var statsGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        for (int i = 0; i < 4; i++) statsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        statsGrid.Children.Add(StatCard("LAST FPS", _statFps, 0, new Thickness(0, 0, 6, 0)));
        statsGrid.Children.Add(StatCard("VRAM", _statVram, 1, new Thickness(3, 0, 3, 0)));
        statsGrid.Children.Add(StatCard("COMMIT", _statRam, 2, new Thickness(3, 0, 3, 0)));
        statsGrid.Children.Add(StatCard("DRAWS/FRAME", _statDraws, 3, new Thickness(6, 0, 0, 0)));
        _viewHome.Children.Add(statsGrid);

        // Quick Tools Row
        var tools = MakeCard(new Thickness(14, 10, 14, 10), new Thickness(0));
        var toolRow = new StackPanel { Orientation = Orientation.Horizontal };
        var bSaves = MakeGhostButton("Open Saves", (_, _) => OpenFolder(@"data\7952987A\saves")); bSaves.Margin = new Thickness(0, 0, 8, 0);
        var bCache = MakeGhostButton("Open Cache", (_, _) => OpenFolder("cache")); bCache.Margin = new Thickness(0, 0, 8, 0);
        var bLog = MakeGhostButton("Open play.log", (_, _) => OpenLog());
        toolRow.Children.Add(bSaves);
        toolRow.Children.Add(bCache);
        toolRow.Children.Add(bLog);
        tools.Child = toolRow;
        _viewHome.Children.Add(tools);
    }

    private void BuildSettings()
    {
        _viewSettings.Children.Add(new TextBlock { Text = "Settings", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = TextMain, Margin = new Thickness(0, 0, 0, 12) });

        var optCard = MakeCard(new Thickness(14), new Thickness(0, 0, 0, 10));
        var os = new StackPanel();
        os.Children.Add(new TextBlock { Text = "Launch Options", FontWeight = FontWeights.SemiBold, Foreground = AccentGreen, Margin = new Thickness(0, 0, 0, 8) });
        _skipIntroBox.Margin = new Thickness(0, 0, 0, 8);
        os.Children.Add(_skipIntroBox);
        os.Children.Add(new TextBlock { Text = "CNF/Doomsday in-game: F9 = Performance Panel · F10 = DLSS / FSR / Frame Gen Menu.\nVIctory-NVIDIA in-game: F1 = Menu · F3 = Panel.", Foreground = TextMuted, FontSize = 12 });
        optCard.Child = os;
        _viewSettings.Children.Add(optCard);

        var envCard = MakeCard(new Thickness(14), new Thickness(0));
        var es = new StackPanel();
        es.Children.Add(new TextBlock { Text = "Extra Environment Variables (extra-env.txt, KEY=VALUE per line)", FontWeight = FontWeights.SemiBold, Foreground = AccentGreen, Margin = new Thickness(0, 0, 0, 6) });
        es.Children.Add(_extraEnvBox);
        envCard.Child = es;
        _viewSettings.Children.Add(envCard);
    }

    private void BuildLogs()
    {
        _viewLogs.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _viewLogs.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _viewLogs.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var hdr = new TextBlock { Text = "Logs (logs\\play.log)", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = TextMain, Margin = new Thickness(0, 0, 0, 10) };
        Grid.SetRow(hdr, 0);
        Grid.SetRow(_fullLogBox, 1);

        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        var bClear = MakeGhostButton("Clear View", (_, _) => _fullLogBox.Clear()); bClear.Margin = new Thickness(0, 0, 8, 0);
        var bOpen = MakeGhostButton("Open play.log in Notepad", (_, _) => OpenLog());
        row.Children.Add(bClear);
        row.Children.Add(bOpen);
        Grid.SetRow(row, 2);

        _viewLogs.Children.Add(hdr);
        _viewLogs.Children.Add(_fullLogBox);
        _viewLogs.Children.Add(row);
    }

    private void BuildSaves()
    {
        _viewSaves.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _viewSaves.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _viewSaves.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _viewSaves.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var hdr = new TextBlock { Text = "Saves & Data", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = TextMain, Margin = new Thickness(0, 0, 0, 10) };
        Grid.SetRow(hdr, 0);

        // Drag & Drop Save .zip Zone
        var dropZone = new Border
        {
            Background = Brush("#0B1910"),
            BorderBrush = AccentGreen,
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16),
            Margin = new Thickness(0, 0, 0, 10),
            AllowDrop = true,
            Cursor = Cursors.Hand
        };
        var dzStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        dzStack.Children.Add(new TextBlock { Text = "Drag & Drop Save .zip Here (or click to browse)", FontWeight = FontWeights.Bold, FontSize = 13.5, Foreground = AccentLight, HorizontalAlignment = HorizontalAlignment.Center });
        dzStack.Children.Add(new TextBlock { Text = "Automatically backs up current saves, fixes folder hashes, and installs the save into this build", FontSize = 11.5, Foreground = TextMuted, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 3, 0, 0) });
        dropZone.Child = dzStack;

        dropZone.DragEnter += (_, e) =>
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effects = DragDropEffects.Copy;
                dropZone.Background = Brush("#122B1B");
            }
            else e.Effects = DragDropEffects.None;
            e.Handled = true;
        };
        dropZone.DragLeave += (_, _) => dropZone.Background = Brush("#0B1910");
        dropZone.Drop += (_, e) =>
        {
            dropZone.Background = Brush("#0B1910");
            if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
            {
                var zip = files.FirstOrDefault(f => f.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
                if (zip != null) ImportSaveZip(zip);
                else MessageBox.Show("Please drop a .zip file containing save folders.", "Doomsday Launcher", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        };
        dropZone.MouseLeftButtonUp += (_, _) =>
        {
            var dlg = new OpenFileDialog { Title = "Select Save .zip", Filter = "Save archives (*.zip)|*.zip" };
            if (dlg.ShowDialog() == true) ImportSaveZip(dlg.FileName);
        };
        Grid.SetRow(dropZone, 1);

        var card = MakeCard(new Thickness(12), new Thickness(0));
        var cg = new Grid();
        cg.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        cg.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var st = new TextBlock { Text = "Installed Save Containers (data\\7952987A\\saves)", Foreground = AccentGreen, FontWeight = FontWeights.Bold, FontSize = 12, Margin = new Thickness(0, 0, 0, 8) };
        Grid.SetRow(st, 0);
        Grid.SetRow(_savesList, 1);
        cg.Children.Add(st);
        cg.Children.Add(_savesList);
        card.Child = cg;
        Grid.SetRow(card, 2);

        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        var bFix = MakePrimaryButton("Fix", (_, _) => FixSaves()); bFix.Padding = new Thickness(16, 7, 16, 7); bFix.Margin = new Thickness(0, 0, 8, 0);
        var b1 = MakeGhostButton("Open Saves", (_, _) => OpenFolder(@"data\7952987A\saves")); b1.Margin = new Thickness(0, 0, 8, 0);
        var b2 = MakeGhostButton("Open Cache", (_, _) => OpenFolder("cache")); b2.Margin = new Thickness(0, 0, 8, 0);
        var b3 = MakeGhostButton("Open Data", (_, _) => OpenFolder("data"));
        row.Children.Add(bFix); row.Children.Add(b1); row.Children.Add(b2); row.Children.Add(b3);
        Grid.SetRow(row, 3);

        _viewSaves.Children.Add(hdr);
        _viewSaves.Children.Add(dropZone);
        _viewSaves.Children.Add(card);
        _viewSaves.Children.Add(row);
    }

    private void BuildHelp()
    {
        _viewHelp.Children.Add(new TextBlock { Text = "Help & Credits", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = TextMain, Margin = new Thickness(0, 0, 0, 12) });

        var c1 = MakeCard(new Thickness(14), new Thickness(0, 0, 0, 10));
        var s1 = new StackPanel();
        s1.Children.Add(new TextBlock { Text = "Setup & Tips", FontWeight = FontWeights.SemiBold, Foreground = AccentGreen, Margin = new Thickness(0, 0, 0, 6) });
        s1.Children.Add(new TextBlock
        {
            Text = "• Place this launcher folder on an SSD and pick your GTA VI folder (game_scarlett_master.exe) using Browse... or Auto-Find.\n• Switch between Doomsday (CNF), CNF-Larp (Backup), VIctory-NVIDIA (11.28), and Foxhound (v0.8.2) on Home.\n• If saving/autosaving fails, click Fix on Home or Saves.\n• On 16 GB RAM PCs, set Windows Page File to 32 GB to avoid out-of-memory crashes.",
            Foreground = TextMuted, FontSize = 12.5, TextWrapping = TextWrapping.Wrap
        });
        c1.Child = s1;
        _viewHelp.Children.Add(c1);

        var c2 = MakeCard(new Thickness(14), new Thickness(0));
        var s2 = new StackPanel();
        s2.Children.Add(new TextBlock { Text = "Credits & License", FontWeight = FontWeights.SemiBold, Foreground = AccentGreen, Margin = new Thickness(0, 0, 0, 6) });
        s2.Children.Add(new TextBlock
        {
            Text = "Includes runtimes from CNF-Larp, VIctory-NVIDIA (trustno1-coder), Foxhound (readmet3xt-lab), and NVIDIA Streamline/DLSS. Distributed under LICENSE.",
            Foreground = TextMuted, FontSize = 12.5, TextWrapping = TextWrapping.Wrap
        });
        c2.Child = s2;
        _viewHelp.Children.Add(c2);
    }

    private string SavesSlotDir() =>
        Path.Combine(_root, "data", "7952987A", "saves", "0009000000000001", "00000000-0000-0000-0000-00007952987a");

    private static string? ReadManifestContainerName(string manifestPath)
    {
        try
        {
            var bytes = File.ReadAllBytes(manifestPath);
            if (bytes.Length < 4) return null;
            int len = BitConverter.ToInt32(bytes, 0);
            if (len <= 0 || 4 + len > bytes.Length) return null;
            return Encoding.UTF8.GetString(bytes, 4, len);
        }
        catch { return null; }
    }

    private static string ComputeContainerFolderName(string containerName)
    {
        ulong h = 0xcbf29ce484222325UL;
        foreach (byte b in Encoding.UTF8.GetBytes(containerName))
            h = (h ^ b) * 0x100000001b3UL;

        var sb = new StringBuilder();
        foreach (byte b in Encoding.UTF8.GetBytes(containerName))
        {
            char c = (char)b;
            if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_')
                sb.Append(c);
            else
                sb.Append($"%{b:X2}");
        }
        var readable = sb.ToString();
        if (readable.Length > 100) readable = readable[..100];
        return $"{readable}~{h:x16}";
    }

    private void BackupSaves(string slotDir, string label)
    {
        if (!Directory.Exists(slotDir)) return;
        var bak = Path.Combine(_root, "data", "7952987A", $"saves-backup-{label}-{DateTime.Now:yyyyMMdd-HHmmss}");
        CopyDirectory(slotDir, bak);
    }

    private static void CopyDirectory(string src, string dst)
    {
        Directory.CreateDirectory(dst);
        foreach (var file in Directory.GetFiles(src))
            File.Copy(file, Path.Combine(dst, Path.GetFileName(file)), overwrite: true);
        foreach (var dir in Directory.GetDirectories(src))
            CopyDirectory(dir, Path.Combine(dst, Path.GetFileName(dir)));
    }

    private void FixSaves()
    {
        var slotDir = SavesSlotDir();
        Directory.CreateDirectory(slotDir);
        BackupSaves(slotDir, "before-fix");

        var actions = new List<string>();

        foreach (var containerDir in Directory.GetDirectories(slotDir).ToList())
        {
            // Clean leftover .new / .gone temp folders
            foreach (var sub in Directory.GetDirectories(containerDir))
            {
                var name = Path.GetFileName(sub);
                if (name.EndsWith(".new", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".gone", StringComparison.OrdinalIgnoreCase))
                {
                    try { Directory.Delete(sub, true); actions.Add($"Removed temp folder {name}"); } catch { }
                }
            }

            // Check manifest container name vs folder hash
            var manifest = Directory.GetFiles(containerDir, "manifest", SearchOption.AllDirectories)
                .OrderByDescending(f => f)
                .FirstOrDefault();
            if (manifest == null) continue;

            var cname = ReadManifestContainerName(manifest);
            if (string.IsNullOrWhiteSpace(cname)) continue;

            var expectedFolder = ComputeContainerFolderName(cname);
            var actualFolder = Path.GetFileName(containerDir);
            if (!string.Equals(actualFolder, expectedFolder, StringComparison.OrdinalIgnoreCase))
            {
                var target = Path.Combine(slotDir, expectedFolder);
                if (Directory.Exists(target)) Directory.Delete(target, true);
                Directory.Move(containerDir, target);
                actions.Add($"Fixed container hash: {actualFolder} -> {expectedFolder}");
            }
        }

        // Reset SARC0015 autosave container if present (already backed up above) so stuck autosave clears
        var sarc15 = Path.Combine(slotDir, ComputeContainerFolderName("SARC0015"));
        if (Directory.Exists(sarc15))
        {
            Directory.Delete(sarc15, true);
            actions.Add("Reset SARC0015 autosave slot (backed up) so next autosave creates a clean slot");
        }

        RefreshSaves();
        var summary = actions.Count > 0 ? string.Join("\n• ", actions) : "All save containers already look healthy (backup created).";
        MessageBox.Show($"Save check complete:\n\n• {summary}", "Doomsday Save Fix", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ImportSaveZip(string zipPath)
    {
        var slotDir = SavesSlotDir();
        Directory.CreateDirectory(slotDir);
        BackupSaves(slotDir, "before-import");

        var tmp = Path.Combine(Path.GetTempPath(), "doomsday-save-import-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            ZipFile.ExtractToDirectory(zipPath, tmp, overwriteFiles: true);
            var manifests = Directory.GetFiles(tmp, "manifest", SearchOption.AllDirectories);
            if (manifests.Length == 0)
            {
                MessageBox.Show("No valid save manifest files were found inside that .zip.", "Save Import", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int imported = 0;
            foreach (var mf in manifests)
            {
                var cname = ReadManifestContainerName(mf);
                if (string.IsNullOrWhiteSpace(cname)) continue;

                var verDir = Path.GetDirectoryName(mf)!;
                var verName = Path.GetFileName(verDir);
                if (!Regex.IsMatch(verName, @"^v[1-9][0-9]*$")) verName = "v1";

                var destContainer = Path.Combine(slotDir, ComputeContainerFolderName(cname));
                if (Directory.Exists(destContainer)) Directory.Delete(destContainer, true);
                CopyDirectory(verDir, Path.Combine(destContainer, verName));
                imported++;
            }

            RefreshSaves();
            MessageBox.Show($"Imported {imported} save container(s) from:\n{Path.GetFileName(zipPath)}\n\n(Previous saves were backed up in data\\7952987A\\.)", "Save Import Complete", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to import save .zip:\n{ex.Message}", "Save Import Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
        }
    }

    private void BrowseGameDir()
    {
        var dlg = new OpenFileDialog { Title = "Select game_scarlett_master.exe", Filter = "game_scarlett_master.exe|game_scarlett_master.exe|All files|*.*" };
        if (dlg.ShowDialog() == true)
        {
            _gameDirBox.Text = Path.GetDirectoryName(dlg.FileName) ?? _gameDirBox.Text;
            SaveConfig();
        }
    }

    private void AutoFindGameDir(bool notifyIfMissing)
    {
        var candidates = new[]
        {
            _root,
            Directory.GetParent(_root)?.FullName ?? "",
            @"C:\GTA6", @"D:\GTA6", @"E:\GTA6", @"F:\GTA6",
            @"C:\Games\GTA6", @"D:\Games\GTA6", @"E:\Games\GTA6", @"F:\Games\GTA6",
            @"C:\Games\GTA VI", @"D:\Games\GTA VI", @"E:\Games\GTA VI", @"F:\Games\GTA VI"
        };
        foreach (var dir in candidates.Where(d => !string.IsNullOrWhiteSpace(d)))
        {
            if (File.Exists(Path.Combine(dir, "game_scarlett_master.exe")))
            {
                _gameDirBox.Text = dir;
                SaveConfig();
                return;
            }
        }
        if (notifyIfMissing)
            MessageBox.Show("Could not auto-find game_scarlett_master.exe. Please click Browse... and select it.", "Doomsday Launcher", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ShowTab(string tab)
    {
        _viewHome.Visibility = tab == "Home" ? Visibility.Visible : Visibility.Collapsed;
        _viewSettings.Visibility = tab == "Settings" ? Visibility.Visible : Visibility.Collapsed;
        _viewLogs.Visibility = tab == "Logs" ? Visibility.Visible : Visibility.Collapsed;
        _viewSaves.Visibility = tab == "Saves" ? Visibility.Visible : Visibility.Collapsed;
        _viewHelp.Visibility = tab == "Help" ? Visibility.Visible : Visibility.Collapsed;

        foreach (var b in _navBtns)
        {
            bool active = string.Equals(b.Content as string, tab, StringComparison.Ordinal);
            b.Background = active ? Brush("#102417") : Brushes.Transparent;
            b.Foreground = active ? AccentLight : TextMuted;
        }
        if (tab == "Saves") RefreshSaves();
    }

    private void LoadConfig()
    {
        _loading = true;
        try
        {
            var gameDirFile = Path.Combine(_root, "game-dir.txt");
            var saved = File.Exists(gameDirFile) ? (File.ReadLines(gameDirFile).FirstOrDefault()?.Trim() ?? "") : "";
            if (!string.IsNullOrEmpty(saved) && File.Exists(Path.Combine(saved, "game_scarlett_master.exe")))
                _gameDirBox.Text = saved;
            else
            {
                AutoFindGameDir(notifyIfMissing: false);
                if (string.IsNullOrWhiteSpace(_gameDirBox.Text)) _gameDirBox.Text = saved;
            }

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
                    if (k == "frame_rate") SelectCombo(_fpsBox, v);
                    if (k == "stream_budget") SelectCombo(_budgetBox, v);
                }
            }

            var envFile = Path.Combine(_root, "extra-env.txt");
            if (File.Exists(envFile)) _extraEnvBox.Text = File.ReadAllText(envFile);
        }
        finally { _loading = false; }
        UpdateSubtitle();
    }

    private void SaveConfig()
    {
        var gameDir = _gameDirBox.Text.Trim();
        if (!string.IsNullOrEmpty(gameDir))
            File.WriteAllText(Path.Combine(_root, "game-dir.txt"), gameDir);

        File.WriteAllText(Path.Combine(_root, "options.ini"),
            $"frame_rate = {SelectedText(_fpsBox)}\r\nstream_budget = {SelectedText(_budgetBox)}\r\n");

        File.WriteAllText(Path.Combine(_root, "extra-env.txt"), _extraEnvBox.Text.Trim());
    }

    private void LaunchSelected()
    {
        int idx = _runtimeBox.SelectedIndex;
        if (idx == 0) LaunchLarp(File.Exists(Path.Combine(_bin, "doomsday.exe")) ? "doomsday.exe" : "larp.exe");
        else if (idx == 1) LaunchLarp("larp.exe");
        else if (idx == 2) LaunchVictory(Path.Combine(_bin, "victory-nvidia", "victory.exe"), isFoxhound: false);
        else if (idx == 3) LaunchVictory(Path.Combine(_bin, "foxhound", "victory.exe"), isFoxhound: true);
    }

    private void LaunchVictory(string hostExe, bool isFoxhound)
    {
        if (_gameProc != null && !_gameProc.HasExited) return;
        SaveConfig();

        var gameDir = _gameDirBox.Text.Trim();
        var titleExe = Path.Combine(gameDir, "game_scarlett_master.exe");
        if (!File.Exists(titleExe))
        {
            MessageBox.Show("game_scarlett_master.exe not found. Please click Browse... on Home to select your GTA VI folder.", "Doomsday Launcher", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (!File.Exists(hostExe))
        {
            MessageBox.Show($"Runtime not found:\n{hostExe}", "Doomsday Launcher", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        Directory.CreateDirectory(Path.Combine(_root, "data"));
        Directory.CreateDirectory(Path.Combine(_root, "cache"));
        Directory.CreateDirectory(Path.Combine(_root, "logs"));

        var seriesS = _consoleBox.SelectedIndex == 0;
        var fps = SelectedText(_fpsBox);
        var args = $"play \"{titleExe}\"";
        if (seriesS) args += " --series-s";
        if (!isFoxhound) args += " --dlss performance --fg 2";

        var psi = new ProcessStartInfo
        {
            FileName = hostExe,
            Arguments = args,
            WorkingDirectory = Path.GetDirectoryName(hostExe)!,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        psi.Environment["VICTORY_HOME"] = _root;
        psi.Environment["VICTORY_STREAMLINE_DIR"] = Path.Combine(_bin, "streamline");
        psi.Environment["VICTORY_MENU_FPS"] = fps;
        psi.Environment["VICTORY_MENU_CONSOLE"] = seriesS ? "series-s" : "series-x";
        psi.Environment["VICTORY_MENU_DLSS"] = "performance";
        psi.Environment["VICTORY_MENU_FRAMEGEN"] = "2";
        psi.Environment["VICTORY_PIPELINE_LOWEST"] = "1";
        psi.Environment["VICTORY_VRAM_BUDGET_MB"] = "6656";
        psi.Environment["VICTORY_KEEP_RAM_GB"] = "2";
        psi.Environment["VICTORY_ACTIVATE_RAYS"] = "0";
        ApplyExtraEnv(psi);
        StartLoggedProcess(psi);
    }

    private void LaunchLarp(string exeName)
    {
        if (_gameProc != null && !_gameProc.HasExited) return;
        SaveConfig();

        var gameDir = _gameDirBox.Text.Trim();
        var titleExe = Path.Combine(gameDir, "game_scarlett_master.exe");
        if (!File.Exists(titleExe))
        {
            MessageBox.Show("game_scarlett_master.exe not found. Please click Browse... on Home to select your GTA VI folder.", "Doomsday Launcher", MessageBoxButton.OK, MessageBoxImage.Warning);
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

        var fps = SelectedText(_fpsBox);
        var budget = SelectedText(_budgetBox);
        var seriesS = _consoleBox.SelectedIndex == 0;

        var args = $"run \"{titleExe}\" --execute";
        if (seriesS) args += " --console series-s";
        if (!string.Equals(budget, "default", StringComparison.OrdinalIgnoreCase))
            args += $" --stream-budget {budget}";
        if (_skipIntroBox.IsChecked == true)
            args += " -- -skipToIIS";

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
        ApplyExtraEnv(psi);
        StartLoggedProcess(psi);
    }

    private void ApplyExtraEnv(ProcessStartInfo psi)
    {
        foreach (var raw in _extraEnvBox.Text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var t = raw.Trim();
            if (t.StartsWith("#") || !t.Contains('=')) continue;
            var kv = t.Split('=', 2);
            if (!string.IsNullOrWhiteSpace(kv[0]))
                psi.Environment[kv[0].Trim()] = kv[1].Trim();
        }
    }

    private void StartLoggedProcess(ProcessStartInfo psi)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_logPath)!);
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

    private void StopGame()
    {
        try
        {
            if (_gameProc != null && !_gameProc.HasExited)
                _gameProc.Kill(entireProcessTree: true);
        }
        catch { }
    }

    private void RefreshState()
    {
        bool running = _gameProc != null && !_gameProc.HasExited;
        _playBtn.IsEnabled = !running;
        _stopBtn.IsEnabled = running;
        _stopBtn.Foreground = running ? Brush("#FCA5A5") : Brush("#94A3B8");
        _stopBtn.BorderBrush = running ? Brush("#DC2626") : Brush("#334155");
        _heroEyebrow.Text = running ? "RUNNING" : "READY TO PLAY";
        _statusDot.Fill = running ? AccentLight : AccentGreen;
        _statusText.Text = running
            ? $"Running {_gameProc!.ProcessName}.exe (PID {_gameProc.Id})"
            : "Data, cache & saves stored locally in this launcher folder";

        if (!File.Exists(_logPath)) return;
        try
        {
            using var fs = new FileStream(_logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var sr = new StreamReader(fs);
            var lines = sr.ReadToEnd().Split('\n');
            var tail = string.Join("\n", lines.Skip(Math.Max(0, lines.Length - 120)));
            if (_fullLogBox.Text != tail)
            {
                _fullLogBox.Text = tail;
                _fullLogBox.ScrollToEnd();
            }

            for (int i = lines.Length - 1; i >= Math.Max(0, lines.Length - 60); i--)
            {
                var l = lines[i];
                var fm = Regex.Match(l, @"([0-9]+\.[0-9]+)\s+fps,\s+([0-9]+\.[0-9]+)\s+ms/frame.*?(\d+)\s+draws/frame");
                if (fm.Success)
                {
                    _statFps.Text = $"{fm.Groups[1].Value} fps";
                    _statDraws.Text = fm.Groups[3].Value;
                    break;
                }
            }
            for (int i = lines.Length - 1; i >= Math.Max(0, lines.Length - 60); i--)
            {
                var l = lines[i];
                var mm = Regex.Match(l, @"committed\s+(\d+)\s+MB.*card's own\s+(\d+)\s+MB in use of a budget of\s+(\d+)\s+MB");
                if (mm.Success)
                {
                    _statRam.Text = $"{mm.Groups[1].Value} MB";
                    _statVram.Text = $"{mm.Groups[2].Value}/{mm.Groups[3].Value} MB";
                    break;
                }
            }
        }
        catch { }
    }

    private void RefreshSaves()
    {
        _savesList.Items.Clear();
        var dir = SavesSlotDir();
        if (!Directory.Exists(dir)) { _savesList.Items.Add("No save containers found yet."); return; }
        foreach (var d in Directory.GetDirectories(dir))
        {
            var info = new DirectoryInfo(d);
            _savesList.Items.Add($"{info.Name}   (modified {info.LastWriteTime:yyyy-MM-dd HH:mm})");
        }
    }

    private void UpdateSubtitle()
    {
        var rt = SelectedText(_runtimeBox);
        var con = _consoleBox.SelectedIndex == 0 ? "Series S" : "Series X";
        _heroSub.Text = $"{rt} · {con} · {SelectedText(_fpsBox)} FPS cap · stream budget {SelectedText(_budgetBox)}";
    }

    private void OpenFolder(string rel)
    {
        var path = Path.Combine(_root, rel);
        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
    }

    private void OpenLog()
    {
        if (File.Exists(_logPath)) Process.Start(new ProcessStartInfo(_logPath) { UseShellExecute = true });
        else OpenFolder("logs");
    }

    private void StyleCombo(ComboBox box, string[] items, int defaultIndex)
    {
        box.Background = BgComboLight;
        box.Foreground = TextBlack;
        box.BorderBrush = AccentGreen;
        box.BorderThickness = new Thickness(1);
        box.Padding = new Thickness(10, 6, 10, 6);
        box.FontSize = 13;
        box.FontWeight = FontWeights.SemiBold;
        foreach (var item in items)
        {
            box.Items.Add(new ComboBoxItem
            {
                Content = item,
                Foreground = TextBlack,
                Background = Brushes.White,
                FontWeight = FontWeights.SemiBold
            });
        }
        box.SelectedIndex = defaultIndex;
        box.SelectionChanged += (_, _) => { if (!_loading && IsLoaded) UpdateSubtitle(); };
    }

    private static void SelectCombo(ComboBox box, string value)
    {
        for (int i = 0; i < box.Items.Count; i++)
        {
            var txt = (box.Items[i] as ComboBoxItem)?.Content?.ToString() ?? box.Items[i]?.ToString();
            if (string.Equals(txt, value, StringComparison.OrdinalIgnoreCase))
            {
                box.SelectedIndex = i;
                return;
            }
        }
    }

    private static string SelectedText(ComboBox box) =>
        (box.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? box.SelectedItem?.ToString() ?? "";

    private static StackPanel Labeled(string label, UIElement control, int col, Thickness margin)
    {
        var sp = new StackPanel { Margin = margin };
        sp.Children.Add(new TextBlock { Text = label, Foreground = TextMuted, FontSize = 11.5, Margin = new Thickness(0, 0, 0, 4) });
        sp.Children.Add(control);
        Grid.SetColumn(sp, col);
        return sp;
    }

    private static Border StatCard(string label, TextBlock valueBlock, int col, Thickness margin)
    {
        var b = MakeCard(new Thickness(12, 10, 12, 10), margin);
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = label, FontSize = 10.5, FontWeight = FontWeights.Bold, Foreground = TextMuted });
        sp.Children.Add(valueBlock);
        b.Child = sp;
        Grid.SetColumn(b, col);
        return b;
    }

    private static Border MakeCard(Thickness pad, Thickness margin) =>
        new() { Background = BgCard, BorderBrush = BorderGreen, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = pad, Margin = margin };

    private Button MakeNavButton(string label)
    {
        var b = new Button { Content = label, Background = Brushes.Transparent, Foreground = TextMuted, FontWeight = FontWeights.SemiBold, FontSize = 13.5, Padding = new Thickness(14, 10, 14, 10), HorizontalContentAlignment = HorizontalAlignment.Left, BorderThickness = new Thickness(0), Margin = new Thickness(0, 2, 0, 2) };
        b.Click += (_, _) => ShowTab(label);
        return b;
    }

    private static Button MakePrimaryButton(string text, RoutedEventHandler onClick)
    {
        var b = new Button { Content = text, Background = AccentGreen, Foreground = TextBlack, FontWeight = FontWeights.Bold, FontSize = 13.5, Padding = new Thickness(18, 9, 18, 9), BorderThickness = new Thickness(0) };
        b.Click += onClick;
        return b;
    }

    private static Button MakeGhostButton(string text, RoutedEventHandler onClick)
    {
        var b = new Button { Content = text, Background = Brush("#0F1B13"), Foreground = Brush("#A7F3D0"), FontWeight = FontWeights.SemiBold, FontSize = 12, Padding = new Thickness(13, 7, 13, 7), BorderBrush = Brush("#225435"), BorderThickness = new Thickness(1) };
        b.Click += onClick;
        return b;
    }

    private static Button MakeStopButton(string text, RoutedEventHandler onClick)
    {
        var b = new Button { Content = text, Background = Brush("#1A0D0E"), Foreground = Brush("#94A3B8"), FontWeight = FontWeights.SemiBold, FontSize = 12, Padding = new Thickness(13, 7, 13, 7), BorderBrush = Brush("#334155"), BorderThickness = new Thickness(1) };
        b.Click += onClick;
        return b;
    }

    private static SolidColorBrush Brush(string hex) => (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
}
