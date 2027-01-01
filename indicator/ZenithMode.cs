// Shows when the Zenith keyboard switches between typing and game mode.
// The keyboard holds an unused media key (GAME_FLAG in config/behaviors.dtsi) while game mode is on.
// This reads the media-key channel straight from the keyboard, because games such as Path of Exile
// block normal key signals. It never sees ordinary typing, and never touches the game.
// shortcut: changing between USB and Bluetooth during game mode clears the flag, so this shows
// typing mode until the next switch.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Text;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using Microsoft.Win32.SafeHandles;
using Forms = System.Windows.Forms;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

class ZenithMode : Window
{
    const int ShowMs = 1500, FadeInMs = 220, FadeOutMs = 450, Shadow = 24, FromTop = 48, ReportLength = 13;
    const string GameGlyph = "\uE7FC", TypeGlyph = "\uE765";

    // Each pair is typing (green), then game (yellow).
    static readonly Color[] Bright = Pair("#30D158", "#FFD60A"), Card = Pair("#142B1B", "#3A3212"), Edge = Pair("#5230D158", "#52FFD60A"),
        Track = Pair("#1A30D158", "#1AFFD60A"), Words = Pair("#86EFA0", "#FFE566"), Lit = Pair("#00210B", "#1F1A00"), Unlit = Pair("#7FB08D", "#B5A76A");

    readonly SolidColorBrush card = new SolidColorBrush(), edge = new SolidColorBrush(), trackFill = new SolidColorBrush(), thumbFill = new SolidColorBrush(),
        typeInk = new SolidColorBrush(), gameInk = new SolidColorBrush();
    readonly Border thumb = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(20), HorizontalAlignment = HorizontalAlignment.Left };
    readonly TextBlock typeIcon = Glyph(TypeGlyph), gameIcon = Glyph(GameGlyph);
    readonly TextBlock typeWord = Word("Typing mode", Words[0]), gameWord = Word("Game mode", Words[1]);
    readonly Grid root = new Grid();
    readonly Forms.NotifyIcon tray = new Forms.NotifyIcon();
    readonly System.Drawing.Icon trayType, trayGame;
    readonly SoundPlayer up = Chime(true), down = Chime(false);
    readonly string muteFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ZenithMode.muted");
    readonly HashSet<string> open = new HashSet<string>();
    IntPtr handle;
    int turn;
    bool gaming;

    [STAThread]
    static int Main()
    {
        bool first;
        using (new Mutex(true, "ZenithMode", out first))
        {
            if (!first) return 0;
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var window = new ZenithMode();
            window.Start();
            app.Run();
            window.tray.Visible = false;
            return 0;
        }
    }

    ZenithMode()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        IsHitTestVisible = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        UseLayoutRounding = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Title = "Zenith mode";

        var track = new Grid { Width = 80, Height = 40 };
        gameIcon.HorizontalAlignment = HorizontalAlignment.Right;
        typeIcon.HorizontalAlignment = HorizontalAlignment.Left;
        thumb.Background = thumbFill;
        typeIcon.Foreground = typeInk;
        gameIcon.Foreground = gameInk;
        track.Children.Add(thumb);
        track.Children.Add(typeIcon);
        track.Children.Add(gameIcon);

        var words = new Grid { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        words.Children.Add(typeWord);
        words.Children.Add(gameWord);

        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(new Border { Child = track, Padding = new Thickness(2), CornerRadius = new CornerRadius(22), Background = trackFill });
        row.Children.Add(words);

        // The shadow sits on its own shape behind the card, so it does not blur the text.
        root.Margin = new Thickness(Shadow);
        root.Opacity = 0;
        root.Children.Add(new Border { CornerRadius = new CornerRadius(28), Background = card, Effect = new DropShadowEffect { BlurRadius = 20, ShadowDepth = 6, Direction = 270, Opacity = 0.4 } });
        root.Children.Add(new Border
        {
            Child = row, Height = 56, Padding = new Thickness(5, 0, 20, 0), CornerRadius = new CornerRadius(28), Background = card,
            BorderThickness = new Thickness(1), BorderBrush = edge
        });
        Content = root;

        trayType = TrayIcon(TypeGlyph, Bright[0]);
        trayGame = TrayIcon(GameGlyph, Bright[1]);
        var sound = new Forms.MenuItem("Sound") { Checked = !File.Exists(muteFile) };
        sound.Click += delegate
        {
            try { if (sound.Checked) File.WriteAllText(muteFile, ""); else File.Delete(muteFile); }
            catch (Exception e) { MessageBox.Show("Could not save the sound setting: " + e.Message, "Zenith mode"); return; }
            sound.Checked = !sound.Checked;
        };
        var quit = new Forms.MenuItem("Quit");
        quit.Click += delegate { Application.Current.Shutdown(); };
        tray.ContextMenu = new Forms.ContextMenu(new[] { sound, quit });
        SetTray(false);
        tray.Visible = true;
    }

    void Start()
    {
        handle = new WindowInteropHelper(this).EnsureHandle();
        // Clicks go through, it never takes focus, and it stays out of Alt+Tab.
        SetWindowLong(handle, -20, GetWindowLong(handle, -20) | 0x20 | 0x80 | 0x08000000);
        HwndSource.FromHwnd(handle).AddHook(OnMessage);
        FindKeyboard();
    }

    IntPtr OnMessage(IntPtr window, int message, IntPtr wparam, IntPtr lparam, ref bool handled)
    {
        if (message == 0x0219) FindKeyboard(); // a device came or went
        return IntPtr.Zero;
    }

    // The media-key part (col02) of the Zenith, over USB and Bluetooth.
    void FindKeyboard()
    {
        Guid hid = new Guid("4d1e55b2-f16f-11cf-88cb-001111000030");
        int length;
        if (CM_Get_Device_Interface_List_Size(out length, ref hid, null, 0) != 0) return;
        var names = new char[length];
        if (CM_Get_Device_Interface_List(ref hid, null, names, length, 0) != 0) return;
        foreach (string name in new string(names).ToLowerInvariant().Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries))
            if (name.Contains("1d50") && name.Contains("615e") && name.Contains("col02") && open.Add(name))
                new Thread(Read) { IsBackground = true }.Start(name);
    }

    void Read(object name)
    {
        using (var device = CreateFile((string)name, 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
        {
            if (!device.IsInvalid)
            {
                // Ask for the current mode first, in case game mode is already on.
                var report = new byte[ReportLength];
                report[0] = 2;
                if (HidD_GetInputReport(device, report, report.Length)) Report(report, false);
                int got;
                while (ReadFile(device, report, report.Length, out got, IntPtr.Zero)) if (got == report.Length) Report(report, true);
                Report(new byte[ReportLength], false); // keyboard gone
            }
        }
        Dispatcher.BeginInvoke(new Action(delegate { open.Remove((string)name); }));
    }

    // Report id, then six 16-bit media keys.
    static bool HasFlag(byte[] report)
    {
        for (int i = 1; i < report.Length; i += 2)
            if (BitConverter.ToUInt16(report, i) == 0xFF) return true;
        return false;
    }

    void Report(byte[] report, bool announce)
    {
        bool game = HasFlag(report);
        Dispatcher.BeginInvoke(new Action(delegate
        {
            if (game == gaming) return;
            gaming = game;
            if (announce) Switch(game); else SetTray(game);
        }));
    }

    void Switch(bool game)
    {
        SetTray(game);
        if (!File.Exists(muteFile)) (game ? up : down).Play();
        Draw(game);
        if (!IsVisible) Show();
        Place();
    }

    void Draw(bool game)
    {
        // Same timing as the mockup. Follows the "Animation effects" setting in Windows: slide, or only fade.
        int now = game ? 1 : 0, before = 1 - now;
        if (SystemParameters.ClientAreaAnimation)
        {
            var slide = new TranslateTransform(before * 40, 0);
            thumb.RenderTransform = slide;
            slide.BeginAnimation(TranslateTransform.XProperty, Spline(before * 40, now * 40));
        }
        else
        {
            thumb.RenderTransform = new TranslateTransform(now * 40, 0);
            thumb.BeginAnimation(OpacityProperty, Fade(0, 1, 80, 250));
        }
        // Only a message already on screen changes colour; a new one fades in with its own.
        int start = IsVisible ? before : now;
        Tint(card, Card[start], Card[now]);
        Tint(edge, Edge[start], Edge[now]);
        Tint(trackFill, Track[start], Track[now]);
        Tint(thumbFill, Bright[start], Bright[now]);
        Tint(typeInk, game ? Lit[0] : Unlit[1], game ? Unlit[1] : Lit[0]);
        Tint(gameInk, game ? Unlit[0] : Lit[1], game ? Lit[1] : Unlit[0]);
        typeWord.Visibility = game ? Visibility.Hidden : Visibility.Visible;
        gameWord.Visibility = game ? Visibility.Visible : Visibility.Hidden;
        (game ? gameWord : typeWord).BeginAnimation(OpacityProperty, Fade(0, 1, 80, 167));

        // A switch while it still shows continues from the current opacity, so it never blinks.
        int mine = ++turn;
        double from = IsVisible ? root.Opacity : 0;
        var life = new DoubleAnimationUsingKeyFrames
        {
            KeyFrames = { new DiscreteDoubleKeyFrame(from, At(0)), new LinearDoubleKeyFrame(1, At(FadeInMs)), new DiscreteDoubleKeyFrame(1, At(ShowMs - FadeOutMs)), new LinearDoubleKeyFrame(0, At(ShowMs)) }
        };
        // Hidden completely afterwards: a see-through window on top can slow a game down.
        life.Completed += delegate { if (mine == turn) Hide(); };
        root.BeginAnimation(OpacityProperty, life);
    }

    // Top middle of the screen you are working on.
    void Place()
    {
        UpdateLayout();
        var screen = Forms.Screen.FromHandle(GetForegroundWindow()).Bounds;
        var scale = PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
        int left = screen.Left + (int)(screen.Width - ActualWidth * scale) / 2;
        SetWindowPos(handle, new IntPtr(-1), left, screen.Top + (int)((FromTop - Shadow) * scale), 0, 0, 0x0001 | 0x0010);
    }

    void SetTray(bool game)
    {
        tray.Icon = game ? trayGame : trayType;
        tray.Text = game ? "Zenith: game mode" : "Zenith: typing mode";
    }

    static KeyTime At(int ms) { return KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(ms)); }

    static DoubleAnimationUsingKeyFrames Spline(double from, double to)
    {
        return new DoubleAnimationUsingKeyFrames { KeyFrames = { new DiscreteDoubleKeyFrame(from, At(0)), new DiscreteDoubleKeyFrame(from, At(120)), new SplineDoubleKeyFrame(to, At(370), new KeySpline(0, 0, 0, 1)) } };
    }

    static DoubleAnimationUsingKeyFrames Fade(double from, double to, int start, int length)
    {
        return new DoubleAnimationUsingKeyFrames { KeyFrames = { new DiscreteDoubleKeyFrame(from, At(0)), new DiscreteDoubleKeyFrame(from, At(start)), new LinearDoubleKeyFrame(to, At(start + length)) } };
    }

    static Color[] Pair(string typing, string game)
    {
        return new[] { (Color)ColorConverter.ConvertFromString(typing), (Color)ColorConverter.ConvertFromString(game) };
    }

    static void Tint(SolidColorBrush brush, Color from, Color to)
    {
        brush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(from, to, TimeSpan.FromMilliseconds(250)));
    }

    static TextBlock Glyph(string glyph)
    {
        return new TextBlock { Text = glyph, Width = 40, FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 22, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }

    static TextBlock Word(string text, Color color)
    {
        return new TextBlock { Text = text, FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI"), FontSize = 20, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(color) };
    }

    static System.Drawing.Icon TrayIcon(string glyph, Color color)
    {
        int size = Forms.SystemInformation.SmallIconSize.Width;
        using (var picture = new System.Drawing.Bitmap(size, size))
        using (var g = System.Drawing.Graphics.FromImage(picture))
        using (var font = new System.Drawing.Font("Segoe Fluent Icons", size, System.Drawing.GraphicsUnit.Pixel))
        using (var brush = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(color.R, color.G, color.B)))
        {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.DrawString(glyph, font, brush, 0, 0, System.Drawing.StringFormat.GenericTypographic);
            return System.Drawing.Icon.FromHandle(picture.GetHicon());
        }
    }

    // One soft chord that swells and fades. A quick rise or fall of two notes sounds like a USB or error alert.
    static SoundPlayer Chime(bool game)
    {
        const int Rate = 48000, Samples = Rate * 13 / 10;
        double[] notes = game ? new[] { 220, 329.63, 440 } : new[] { 174.61, 261.63, 349.23 };
        var wave = new double[Samples];
        double peak = 0;
        for (int i = 0; i < Samples; i++)
        {
            double t = (double)i / Rate;
            double level = t < 0.16 ? 0.5 - 0.5 * Math.Cos(Math.PI * t / 0.16) : Math.Exp(-(t - 0.16) / 0.24);
            level *= Math.Min(1, (1.3 - t) / 0.15);
            // Each note is a pair slightly out of tune, which makes it warm.
            foreach (double note in notes)
                wave[i] += level * (Math.Sin(2 * Math.PI * (note - 0.4) * t) + Math.Sin(2 * Math.PI * (note + 0.4) * t));
            peak = Math.Max(peak, Math.Abs(wave[i]));
        }
        var stream = new MemoryStream();
        var wav = new BinaryWriter(stream);
        wav.Write(0x46464952); wav.Write(36 + Samples * 2); wav.Write(0x45564157);
        wav.Write(0x20746D66); wav.Write(16); wav.Write((short)1); wav.Write((short)1); wav.Write(Rate); wav.Write(Rate * 2); wav.Write((short)2); wav.Write((short)16);
        wav.Write(0x61746164); wav.Write(Samples * 2);
        foreach (double value in wave) wav.Write((short)(value / peak * (game ? 0.13 : 0.09) * short.MaxValue));
        stream.Position = 0;
        var player = new SoundPlayer(stream);
        player.Load();
        return player;
    }

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_Size(out int length, ref Guid type, string device, int flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_List(ref Guid type, string device, [Out] char[] list, int length, int flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint mode, uint flags, IntPtr template);
    [DllImport("kernel32.dll")] static extern bool ReadFile(SafeFileHandle file, [Out] byte[] data, int length, out int got, IntPtr overlapped);
    [DllImport("hid.dll")] static extern bool HidD_GetInputReport(SafeFileHandle device, [In, Out] byte[] report, int length);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr window, int index, int value);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
}
