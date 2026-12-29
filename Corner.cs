using System;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using WinRT;
using Windows.UI;
using Windows.UI.ViewManagement;
using static System.Runtime.InteropServices.Marshal;
partial class Corner : Application
{
    [STAThread] static void Main() { ComWrappersSupport.InitializeComWrappers(); Start(_ => new Corner()); }
    [DllImport("user32")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32")] static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, int flags);
    [DllImport("user32")] static extern int GetSystemMetrics(int i);
    [DllImport("user32")] static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int key, ref int val, int size);
    Window win; DesktopAcrylicController ac; SystemBackdropConfiguration config;
    IntPtr hwnd;
    TextBlock icon, num;
    Border bar, track;
    DispatcherTimer timer = new();
    static SolidColorBrush Brush(uint c) => new(Color.FromArgb((byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c));
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        win = new Window(); hwnd = WinRT.Interop.WindowNative.GetWindowHandle(win);
        var pres = (OverlappedPresenter)win.AppWindow.Presenter;
        pres.IsAlwaysOnTop = true; pres.IsResizable = false; pres.SetBorderAndTitleBar(false, false);
        SetWindowLong(hwnd, -16, unchecked((int)0x80000000));
        // Omit WS_EX_NOREDIRECTIONBITMAP (0x00200000): passing it to SetWindowLong fails with error 87.
        SetWindowLong(hwnd, -20, (GetWindowLong(hwnd, -20) & ~0x00200000) | 0x08000080);
        int border = unchecked((int)0xFFFFFFFE); DwmSetWindowAttribute(hwnd, 34, ref border, 4); int v = 2; DwmSetWindowAttribute(hwnd, 33, ref v, 4);
        var root = new Canvas(); win.Content = root; root.RenderTransform = new TranslateTransform { X = -1, Y = -1 };
        void Add(FrameworkElement el, double x, double y) { Canvas.SetLeft(el, x); Canvas.SetTop(el, y); root.Children.Add(el); }
        icon = new TextBlock { FontFamily = new FontFamily("Segoe Fluent Icons"), FontSize = 16, Opacity = .94, Width = 24, TextAlignment = TextAlignment.Center };
        num = new TextBlock { FontFamily = new FontFamily("Segoe UI Variable Text"), FontSize = 14, Width = 32, TextAlignment = TextAlignment.Center };
        Grain(root); Speaker(root); BuildGlyph(root); Add(icon, 10, 17); Add(num, 157, 16);
        track = new Border { Width = 110, Height = 4, CornerRadius = new CornerRadius(2) };
        bar = new Border { Height = 4, CornerRadius = new CornerRadius(2) };
        Add(track, 43, 22); Add(bar, 43, 22);
        config = new SystemBackdropConfiguration { IsInputActive = true };
        ac = new DesktopAcrylicController();
        ac.AddSystemBackdropTarget(win.As<Microsoft.UI.Composition.ICompositionSupportsSystemBackdrop>());
        ac.SetSystemBackdropConfiguration(config);
        win.Title = "CornerVolumeRenderer";
        timer.Interval = TimeSpan.FromMilliseconds(16);
        timer.Tick += (s, e) => { if (Hover() || DateTime.UtcNow > until) Hide(); };
        win.AppWindow.IsShownInSwitchers = false; Ready();
    }
    bool centered;
    DateTime until;
    void EnforceTopmost()
    {
        int style = GetWindowLong(hwnd, -20);
        if ((style & 0x08000080) != 0x08000080)
            SetWindowLong(hwnd, -20, (style & ~0x00200000) | 0x08000080);
        if ((GetWindowLong(hwnd, -20) & 8) == 0)
        {
            // WinUI's OverlappedPresenter can leave WS_EX_TOPMOST unset while caching IsAlwaysOnTop=true.
            var presenter = (OverlappedPresenter)win.AppWindow.Presenter;
            presenter.IsAlwaysOnTop = false;
            presenter.IsAlwaysOnTop = true;
            SetWindowPos(hwnd, -2, 0, 0, 0, 0, 0x13);
        }
        SetWindowPos(hwnd, -1, 0, 0, 0, 0, 0x13);
        if (shadow != 0) SetWindowPos(shadow, hwnd, 0, 0, 0, 0, 0x13);
    }
    void Show(int level, bool mute)
    {
        var ui = new UISettings(); bool dark = ui.GetColorValue(UIColorType.Background).R < 128;
        config.Theme = dark ? SystemBackdropTheme.Dark : SystemBackdropTheme.Light;
        icon.Foreground = num.Foreground = Brush(dark ? 0xffffffff : 0xe4000000);
        speaker96.Visibility = Visibility.Collapsed;
        waves.Stroke = icon.Foreground; waves.Visibility = !mute && level >= 34 && level < 67 ? Visibility.Visible : Visibility.Collapsed; icon.Visibility = waves.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        if (dark && waves.Visibility == Visibility.Visible && GetDpiForWindow(hwnd) == 96) { waves.Visibility = Visibility.Collapsed; speaker96.Visibility = Visibility.Visible; }
        icon.Text = char.ConvertFromUtf32(mute ? 0xe74f : level == 0 ? 0xe992 : level < 34 ? 0xe993 : level < 67 ? 0xe994 : 0xe995);
        num.Text = level.ToString(); track.Background = Brush(dark ? 0x8cffffff : 0x73000000);
        bar.Background = new SolidColorBrush(ui.GetColorValue(dark ? UIColorType.AccentLight2 : UIColorType.AccentDark1)); bar.Width = Math.Round(level * 1.1);
        int P(int n) => (int)Math.Round(n * GetDpiForWindow(hwnd) / 96d);
        int screen = GetSystemMetrics(0);
        if (!win.AppWindow.IsVisible)
        {
            GetCursorPos(out var cursor);
            int rightSlot = screen - P(216);
            // Keep the chosen slot for the entire burst of volume key presses.
            centered = cursor.X >= rightSlot && cursor.X < rightSlot + P(194)
                && cursor.Y >= P(24) && cursor.Y < P(24) + P(49);
        }
        int left = centered ? (screen - P(194)) / 2 : screen - P(216);
        if (!win.AppWindow.IsVisible)
        {
            SetWindowPos(hwnd, -1, left + P(1), P(25), P(192), P(47), 0x30);
            win.AppWindow.Show(false);
        }
        Shadow(left, P(24), P(194), P(49));
        SetWindowPos(hwnd, -1, left + P(1), P(25), P(192), P(47), 0x70);
        EnforceTopmost();
        win.DispatcherQueue.TryEnqueue(() => {
            if (!win.AppWindow.IsVisible) return;
            EnforceTopmost();
        });
        until = DateTime.UtcNow.AddMilliseconds(Environment.GetCommandLineArgs().Length == 1 ? 30000 : 1100); timer.Start(); if (Hover()) Hide();
    }
}

partial class Corner
{
    delegate nint Sub(nint h, uint msg, nint w, nint l, nint id, nint data);
    Sub callback;
    [DllImport("comctl32")] static extern bool SetWindowSubclass(nint h, Sub cb, nint id, nint data);
    [DllImport("comctl32")] static extern nint DefSubclassProc(nint h, uint msg, nint w, nint l);
    [DllImport("user32")] static extern bool GetCursorPos(out System.Drawing.Point point);
    [DllImport("user32")] static extern bool GetWindowRect(nint h, out Rect rect);
    struct Rect { public int left, top, right, bottom; }
    bool Hover()
    {
        GetCursorPos(out var p); GetWindowRect(hwnd, out var r);
        return p.X >= r.left && p.X < r.right && p.Y >= r.top && p.Y < r.bottom;
    }
    void Hide() { ShowWindow(shadow, 0); win.AppWindow.Hide(); timer.Stop(); }
    nint Handler(nint h, uint msg, nint w, nint l, nint id, nint data)
    {
        if (msg == 0x8042) { Show(Math.Clamp((int)w, 0, 100), l != 0); return 0; }
        return DefSubclassProc(h, msg, w, l);
    }
    void Ready()
    {
        callback = Handler; SetWindowSubclass(hwnd, callback, 1, 0);
        var args = Environment.GetCommandLineArgs();
        if (args.Length == 1) { Show(44, false); return; }
        var parent = System.Diagnostics.Process.GetProcessById(int.Parse(args[1]));
        parent.Exited += (s, e) => Environment.Exit(0);
        parent.EnableRaisingEvents = true;
        if (parent.HasExited) Environment.Exit(0);
        win.Title = "CornerVolumeReady";
    }
    void Grain(Canvas root)
    {
        var b = new Microsoft.UI.Xaml.Media.Imaging.WriteableBitmap(194, 49);
        var pixels = new byte[194 * 49 * 4]; var rng = new Random(17);
        for (int i = 0; i < pixels.Length; i += 4)
        {
            byte value = (byte)rng.Next(0, 4);
            pixels[i] = pixels[i + 1] = pixels[i + 2] = value; pixels[i + 3] = 4;
        }
        using (var stream = System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeBufferExtensions.AsStream(b.PixelBuffer)) stream.Write(pixels);
        root.Children.Add(new Image { Source = b, Width = 194, Height = 49 });
    }
    Microsoft.UI.Xaml.Shapes.Path waves;
    // Grayscale coverage of the system two-wave glyph on this 96 DPI display.
    Image speaker96;
    void BuildGlyph(Canvas root)
    {
        byte[] coverage = { 0, 0, 0, 0, 0, 46, 127, 0, 0, 0, 39, 0, 0, 0, 0, 0, 0, 0, 48, 223, 255, 0, 0, 17, 215, 114, 0, 0, 0, 0, 0, 50, 224, 80, 255, 7, 106, 32, 70, 227, 67, 0, 113, 239, 255, 239, 78, 0, 255, 8, 164, 156, 12, 109, 228, 18, 239, 16, 0, 0, 0, 0, 255, 0, 32, 214, 60, 35, 227, 41, 255, 0, 0, 0, 0, 0, 255, 0, 0, 180, 115, 14, 191, 84, 255, 0, 0, 0, 0, 0, 255, 0, 0, 165, 132, 9, 184, 127, 255, 0, 0, 0, 0, 0, 255, 0, 22, 200, 77, 30, 209, 58, 128, 255, 255, 255, 65, 0, 255, 0, 134, 180, 20, 67, 208, 26, 0, 0, 0, 63, 255, 65, 255, 15, 161, 56, 40, 201, 131, 0, 0, 0, 0, 0, 65, 255, 255, 0, 0, 12, 185, 168, 10, 0, 0, 0, 0, 0, 0, 50, 128, 0, 0, 0, 113, 29, 0, 0 };
        var bitmap = new Microsoft.UI.Xaml.Media.Imaging.WriteableBitmap(14, 12);
        var rgba = new byte[14 * 12 * 4];
        for (int k = 0; k < coverage.Length; k++) Array.Fill(rgba, coverage[k], 4 * k, 4);
        using (var stream = System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeBufferExtensions.AsStream(bitmap.PixelBuffer)) stream.Write(rgba);
        speaker96 = new Image { Source = bitmap, Width = 14, Height = 12 };
        Canvas.SetLeft(speaker96, 14); Canvas.SetTop(speaker96, 19);
        root.Children.Add(speaker96);
    }
    void Speaker(Canvas root)
    {
        waves = (Microsoft.UI.Xaml.Shapes.Path)Microsoft.UI.Xaml.Markup.XamlReader.Load("""
 <Path xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Stroke="White" StrokeThickness="1.04" StrokeLineJoin="Round" StrokeStartLineCap="Round" StrokeEndLineCap="Round" Data="M 14.5 25 L 14.5 23.5 Q 14.5 22.5 15.5 22.5 L 17.7 22.5 L 20 20.2 Q 20.5 19.5 20.5 20.5 V 29.5 Q 20.5 30.5 20 30 L 17.5 27.5 H 15.5 Q 14.5 27.5 14.5 26.5 Z M 22.55 21.85 C 24.48 23.45 24.48 26.55 22.55 28.15 M 24.55 20.15 C 27.65 22.53 27.65 27.47 24.55 29.85"/>
 """);
        root.Children.Add(waves);
    }
}
