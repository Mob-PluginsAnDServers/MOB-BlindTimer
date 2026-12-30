using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Mob.BlindTimer
{
    public partial class MainWindow : Window
    {
        static readonly Color Green = C("#00FFA3"), Red = C("#FF4D6D"), Amber = C("#FFC24D"), Grey = C("#9A9AAA");
        static Color C(string s) => (Color)ColorConverter.ConvertFromString(s);

        readonly Config cfg = Config.Load();
        readonly Core core;
        readonly Stopwatch clock = Stopwatch.StartNew(), fxClock = new Stopwatch();
        readonly DispatcherTimer fxTimer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) };
        readonly DispatcherTimer splashTimer = new DispatcherTimer();
        readonly Random rnd = new Random();
        SoundPlayer hit, fail; MediaPlayer custom; string customPath;
        bool first = true, splash = true; int fxIndex = -1, failRun; double s = 1;
        string binding, newBind, newReset, newSong;     // stan otwartych ustawień
        WindowStyle oldStyle; WindowState oldState; bool fullscreen;

        public MainWindow()
        {
            core = new Core(cfg);
            InitializeComponent();
            RestoreWindow();
            Root.SizeChanged += (o, e) => Rescale();
            SourceInitialized += (o, e) => DarkTitle();
            Loaded += (o, e) => Start();
            Closing += (o, e) => SaveWindow();

            Btn.MouseLeftButtonDown += (o, e) => { e.Handled = true; Press(); };
            Btn.MouseEnter += (o, e) => To(CircleHi, OpacityProperty, 0.08, 120);
            Btn.MouseLeave += (o, e) => To(CircleHi, OpacityProperty, 0, 160);
            ResetBtn.Click += (o, e) => ResetAll();
            Gear.Click += (o, e) => OpenSettings();
            Full.MouseLeftButtonDown += (o, e) => { e.Handled = true; ClearFx(); };
            Square.MouseLeftButtonDown += (o, e) => { e.Handled = true; ClearFx(); };
            Splash.MouseLeftButtonDown += (o, e) => EndSplash();
            splashTimer.Tick += (o, e) => EndSplash();
            fxTimer.Tick += (o, e) => FxTick();

            BindMain.Click += (o, e) => StartBinding("main");
            BindReset.Click += (o, e) => StartBinding("reset");
            PickSong.Click += (o, e) => Pick();
            TestSong.Click += (o, e) => PlaySong(newSong);
            SaveBtn.Click += (o, e) => { if (SaveSettings()) CloseSettings(); };
            TbTol.TextChanged += (o, e) => TolText();
            TbTarget.TextChanged += (o, e) => TolText();
            PreviewKeyDown += OnKey;
            PreviewMouseDown += OnMouse;
#if SHOTS
            Loaded += (o, e) => RunShots();
#endif
        }

        // ---------- okno i skalowanie ----------
        void RestoreWindow()
        {
            var wa = SystemParameters.WorkArea;
            double h = Math.Min(860, wa.Height * 0.92); Height = h; Width = h * 0.6;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            if (cfg.W >= MinWidth && cfg.H >= MinHeight && cfg.W <= SystemParameters.VirtualScreenWidth && cfg.H <= SystemParameters.VirtualScreenHeight)
            {
                Width = cfg.W; Height = cfg.H;
                double vx = SystemParameters.VirtualScreenLeft, vy = SystemParameters.VirtualScreenTop;
                if (cfg.X >= vx - 8 && cfg.Y >= vy - 8 && cfg.X + cfg.W / 2 < vx + SystemParameters.VirtualScreenWidth && cfg.Y + 60 < vy + SystemParameters.VirtualScreenHeight)
                { WindowStartupLocation = WindowStartupLocation.Manual; Left = cfg.X; Top = cfg.Y; }
            }
            if (cfg.Max) WindowState = WindowState.Maximized;
        }
        void SaveWindow()
        {
            var b = RestoreBounds;
            if (!b.IsEmpty && b.Width > 0) { cfg.X = b.X; cfg.Y = b.Y; cfg.W = b.Width; cfg.H = b.Height; }
            cfg.Max = !fullscreen && WindowState == WindowState.Maximized; cfg.Save();
        }
        static double Clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));
        static void Scale(ScaleTransform t, double k) { t.ScaleX = t.ScaleY = k; }
        void Rescale()
        {
            double w = Root.ActualWidth, h = Root.ActualHeight; if (w < 1 || h < 1) return;
            s = Math.Min(w / 460, h / 800);
            Scale(MainScale, s); Scale(GearScale, Clamp(s, 0.85, 2)); Scale(SplashScale, Math.Min(w / 460, h / 660));
            Scale(SetScale, Clamp(Math.Min(w / 466, h / 700), 0.72, 2.4));
            Cross.Width = Cross.Height = Math.Min(w, h) * 0.3;
            if (fxIndex >= 0) ShowFrame(fxIndex);
        }
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
        void DarkTitle()
        {
            var h = new WindowInteropHelper(this).Handle; int on = 1, bg = 0x120D0D;
            try { DwmSetWindowAttribute(h, 20, ref on, 4); DwmSetWindowAttribute(h, 35, ref bg, 4); } catch { }
        }
        void ToggleFullscreen()
        {
            if (!fullscreen)
            {
                oldStyle = WindowStyle; oldState = WindowState; fullscreen = true;
                WindowState = WindowState.Normal; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; WindowState = WindowState.Maximized;
            }
            else { fullscreen = false; WindowState = WindowState.Normal; ResizeMode = ResizeMode.CanResize; WindowStyle = oldStyle; WindowState = oldState; }
        }

        // ---------- animacje ----------
        static void To(IAnimatable o, DependencyProperty p, double to, int ms, int delay = 0, IEasingFunction ease = null, Action done = null, double? from = null)
        {
            var a = new DoubleAnimation { To = to, From = from, Duration = TimeSpan.FromMilliseconds(ms), BeginTime = TimeSpan.FromMilliseconds(delay), EasingFunction = ease };
            if (done != null) a.Completed += (x, e) => done();
            o.BeginAnimation(p, a);
        }
        static void ScaleTo(ScaleTransform t, double from, double to, int ms, int delay, IEasingFunction e)
        {
            t.ScaleX = t.ScaleY = from;
            To(t, ScaleTransform.ScaleXProperty, to, ms, delay, e); To(t, ScaleTransform.ScaleYProperty, to, ms, delay, e);
        }
        void Start()
        {
            Render(); LoadSounds(); Activate(); Focus();
            if (!cfg.Anim) { splash = false; Splash.Visibility = Visibility.Collapsed; return; }
            var dec = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            To(SLogo, OpacityProperty, 1, 600); ScaleTo((ScaleTransform)SLogo.RenderTransform, 0.6, 1, 800, 0, new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut });
            To(STitle, OpacityProperty, 1, 600, 400, dec); To(STitle.RenderTransform, TranslateTransform.YProperty, 0, 600, 400, dec, null, 18);
            var g = (TransformGroup)SSkin.RenderTransform; var back = new BackEase { Amplitude = 0.4, EasingMode = EasingMode.EaseOut };
            To(SSkin, OpacityProperty, 1, 500, 750); ScaleTo((ScaleTransform)g.Children[0], 0.4, 1, 700, 750, back);
            To(g.Children[1], TranslateTransform.YProperty, 0, 700, 750, back, null, 40);
            To(SBy, OpacityProperty, 1, 600, 1300, dec); To(SBy.RenderTransform, TranslateTransform.YProperty, 0, 600, 1300, dec, null, 10);
            var k = new DoubleAnimationUsingKeyFrames { BeginTime = TimeSpan.FromMilliseconds(1450) }; double t = 0; var io = new SineEase { EasingMode = EasingMode.EaseInOut };
            void K(double v, int ms) { t += ms; k.KeyFrames.Add(new EasingDoubleKeyFrame(v, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(t)), io)); }
            K(0, 0); K(-125, 350); for (int i = 0; i < 6; i++) K(i % 2 == 0 ? -165 : -125, 200); K(0, 350);
            Arm.BeginAnimation(RotateTransform.AngleProperty, k);
            splashTimer.Interval = TimeSpan.FromMilliseconds(3600); splashTimer.Start();
        }
        void EndSplash()
        {
            if (!splash) return; splash = false; splashTimer.Stop(); Splash.IsHitTestVisible = false;
            var e = new QuadraticEase { EasingMode = EasingMode.EaseIn };
            To(Splash, OpacityProperty, 0, 350, 0, e, () => Splash.Visibility = Visibility.Collapsed);
            ScaleTo(SplashOut, 1, 1.12, 350, 0, e);
        }

        // ---------- sterowanie ----------
        void Press()
        {
            long now = clock.ElapsedMilliseconds;           // czas łapany od razu przy wciśnięciu
            if (splash) { EndSplash(); return; }
            if (Full.Visibility == Visibility.Visible) { ClearFx(); return; }
            var a = core.Press(now); if (a == Act.None) return;
            first = false; StopAudio(); ClearFx(); Render();
            BtnScale.BeginAnimation(ScaleTransform.ScaleXProperty, null); BtnScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            ScaleTo(BtnScale, 0.94, 1, 180, 0, new QuadraticEase { EasingMode = EasingMode.EaseOut });
            if (a != Act.Stop) return;
            if (core.Over) { fail?.Play(); if (cfg.Anim) FailFx(); }
            else if (core.Hit) { PlaySong(cfg.Song); if (cfg.Anim && !cfg.Safe) Celebrate(); }
        }
        void ResetAll() { if (splash) { EndSplash(); return; } StopAudio(); ClearFx(); core.Reset(); first = false; Render(); }

        void Render()
        {
            var st = core.State; Color col = st == State.Zero ? Green : st == State.Running ? Red : Amber;
            string head = "BLIND TIMER", res = "0.00 s", hint, main = KeyName(cfg.Bind), rst = KeyName(cfg.Reset); Color hc = Grey; string btn = "START";
            string edit = cfg.Edit ? $"EDIT MODE: cel {Core.Sec(cfg.Target)} (±{cfg.Tol} ms)\n" : "", safe = cfg.Safe ? $"SAFE MODE: nie przekraczaj {Core.Sec(cfg.Target)}\n" : "";
            string more = $"{main} lub klik: czas znika i liczy dalej\n{rst} lub RESET: wyzeruj do 0";
            if (st == State.Zero) hint = safe + edit + (first ? $"Kliknij START albo naciśnij: {main}.\nCzasu nie zobaczysz, dopóki nie zatrzymasz." : "Naciśnij START, liczba zniknie");
            else if (st == State.Running) { btn = "STOP"; head = "LICZYSZ…"; res = ""; hint = safe + edit + "Czas jest ukryty"; }
            else
            {
                btn = "DALEJ"; res = Core.Format(core.Elapsed); head = "TWÓJ CZAS"; hint = more;
                if (cfg.Safe && core.Over)
                {
                    head = "PRZEKROCZONO!"; hc = Red; btn = "KONIEC";
                    hint = $"Limit: {Core.Sec(cfg.Target)} | przekroczono o {Core.Sec(Core.TruncDiff(core.Elapsed, cfg.Target))}\n{rst} lub RESET: zagraj od nowa";
                }
                else if (cfg.Safe) { head = "BEZPIECZNIE"; hc = Green; res = "???"; hint = $"Limit: {Core.Sec(cfg.Target)}\n" + more; }
                else if (cfg.Edit)
                {
                    long d = Core.TruncDiff(core.Elapsed, cfg.Target); if (core.Hit) { head = "TRAFIONE!"; hc = Green; }
                    hint = $"Cel: {Core.Sec(cfg.Target)} | różnica: {(d > 0 ? "+" : "")}{d} ms\n" + more;
                }
            }
            Status.Text = head; Status.Color = hc; Result.Text = res; Hint.Text = hint; BtnText.Text = btn; Circle.Fill = new SolidColorBrush(col);
            Result.Foreground = new SolidColorBrush(core.Over && st == State.Stopped ? Red : Green);
            Color G(byte a) => Color.FromArgb(a, col.R, col.G, col.B);
            Glow.Fill = new RadialGradientBrush(new GradientStopCollection { new GradientStop(G(70), 0.68), new GradientStop(G(26), 0.82), new GradientStop(G(0), 1) });
        }

        // ---------- efekty ----------
        void Celebrate()
        {
            (cfg.Full ? Full : Square).Visibility = Visibility.Visible; Gear.Visibility = cfg.Full ? Visibility.Collapsed : Visibility.Visible;
            ShowFrame(0); fxClock.Restart(); fxTimer.Start();
        }
        void FxTick()
        {
            long t = fxClock.ElapsedMilliseconds, a = 0; int i = 0;
            while (i < Frames.All.Count && (a += Frames.All[i].Ms) <= t) i++;
            if (i >= Frames.All.Count) ClearFx(); else if (i != fxIndex) ShowFrame(i);
        }
        void ShowFrame(int i)
        {
            bool same = i == fxIndex; fxIndex = i; var f = Frames.All[i]; var box = cfg.Full ? Full : Square; var m = cfg.Full ? FullMath : SquareMath;
            box.Background = new SolidColorBrush(C(f.Bg));
            double em = cfg.Full ? f.Size * 1.05 * Math.Min(Root.ActualWidth / 420, Root.ActualHeight / 420) : f.Size * 0.6;
            m.Show(f.Tex, C(f.Fg), em, f.Glitch ? (same ? m.Shift : (rnd.NextDouble() - 0.5) * 0.24) : 0);
        }
        void ClearFx()
        {
            fxTimer.Stop(); fxIndex = -1; failRun++; Full.Visibility = Square.Visibility = Fail.Visibility = Visibility.Collapsed; Gear.Visibility = Visibility.Visible;
            ResultShake.BeginAnimation(TranslateTransform.XProperty, null);
        }
        void FailFx()
        {
            int run = ++failRun; Fail.BeginAnimation(OpacityProperty, null); Fail.Opacity = 1; Fail.Visibility = Visibility.Visible;
            ScaleTo(CrossScale, 0.2, 1, 450, 0, new BackEase { Amplitude = 0.9, EasingMode = EasingMode.EaseOut });
            To(Fail, OpacityProperty, 0, 900, 600, null, () => { if (run == failRun) Fail.Visibility = Visibility.Collapsed; }, 1);
            var k = new DoubleAnimationUsingKeyFrames();
            for (int i = 0; i <= 20; i++) k.KeyFrames.Add(new LinearDoubleKeyFrame(18 * Math.Sin(i / 20.0 * 5 * 2 * Math.PI), KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(i * 25))));
            ResultShake.BeginAnimation(TranslateTransform.XProperty, k);
        }

        // ---------- dźwięk ----------
        void LoadSounds() { hit = Snd("hit_song"); fail = Snd("fail_buzzer"); LoadCustom(cfg.Song); }
        static SoundPlayer Snd(string n)
        {
            try
            {
                var m = new MemoryStream(); using (var r = Application.GetResourceStream(new Uri("assets/" + n + ".wav", UriKind.Relative)).Stream) r.CopyTo(m);
                m.Position = 0; var p = new SoundPlayer(m); p.Load(); return p;
            }
            catch { return null; }
        }
        void LoadCustom(string path)
        {
            if (customPath == path && custom != null) return; custom?.Close(); custom = null; customPath = path;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            var m = new MediaPlayer(); m.MediaFailed += (o, e) => { if (custom == m) { custom = null; hit?.Play(); } };
            m.Open(new Uri(path)); custom = m;
        }
        void PlaySong(string path)
        {
            StopAudio(); LoadCustom(path);
            if (custom != null) { custom.Position = TimeSpan.Zero; custom.Play(); } else hit?.Play();
        }
        void StopAudio() { hit?.Stop(); fail?.Stop(); custom?.Stop(); }

        // ---------- klawisze ----------
        static Key Real(KeyEventArgs e) => e.Key == Key.System ? e.SystemKey : e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key;
        void OnKey(object o, KeyEventArgs e)
        {
            var k = Real(e);
            if (binding != null) { e.Handled = true; if (k == Key.Escape) EndBinding(null); else EndBinding("K:" + k); return; }
            if (k == Key.System || (k == Key.F4 && Keyboard.Modifiers == ModifierKeys.Alt)) return;
            if (Settings.Visibility == Visibility.Visible)
            {
                if (k == Key.Escape) { e.Handled = true; CloseSettings(); }
                else if (k == Key.Enter) { e.Handled = true; if (SaveSettings()) CloseSettings(); }
                return;
            }
            if (Trigger("K:" + k, e.IsRepeat)) { e.Handled = true; return; }
            if (k == Key.F11 && !e.IsRepeat) { e.Handled = true; ToggleFullscreen(); }
            else if (k == Key.Escape && !e.IsRepeat) { e.Handled = true; if (fxIndex >= 0) ClearFx(); else if (fullscreen) ToggleFullscreen(); }
        }
        void OnMouse(object o, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left) { if (binding != null) { EndBinding(null); e.Handled = true; } return; }
            string n = "M:" + e.ChangedButton;
            if (binding != null) { e.Handled = true; EndBinding(n); return; }
            if (Settings.Visibility != Visibility.Visible && Trigger(n, false)) e.Handled = true;
        }
        bool Trigger(string n, bool repeat)
        {
            if (n == cfg.Bind) { if (!repeat) Press(); return true; }
            if (n == cfg.Reset) { if (!repeat) ResetAll(); return true; }
            return false;
        }
        static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            ["K:Space"] = "Spacja", ["K:Return"] = "Enter", ["K:Back"] = "Backspace", ["K:LeftShift"] = "Lewy Shift", ["K:RightShift"] = "Prawy Shift", ["K:LeftCtrl"] = "Lewy Ctrl", ["K:RightCtrl"] = "Prawy Ctrl",
            ["K:LeftAlt"] = "Lewy Alt", ["K:RightAlt"] = "Prawy Alt", ["K:Capital"] = "Caps Lock", ["K:Up"] = "Strzałka w górę", ["K:Down"] = "Strzałka w dół", ["K:Left"] = "Strzałka w lewo", ["K:Right"] = "Strzałka w prawo",
            ["K:Prior"] = "Page Up", ["K:Next"] = "Page Down", ["K:OemComma"] = ",", ["K:OemPeriod"] = ".", ["K:OemMinus"] = "-", ["K:OemPlus"] = "=", ["K:Oem3"] = "~", ["K:Oem1"] = ";", ["K:Oem7"] = "'", ["K:OemQuotes"] = "'",
            ["K:OemOpenBrackets"] = "[", ["K:Oem6"] = "]", ["K:Oem5"] = "\\", ["K:OemQuestion"] = "/", ["K:Add"] = "Num +", ["K:Subtract"] = "Num -", ["K:Multiply"] = "Num *", ["K:Divide"] = "Num /", ["K:Decimal"] = "Num ,",
            ["M:Right"] = "Prawy przycisk myszy", ["M:Middle"] = "Środkowy przycisk myszy", ["M:XButton1"] = "Boczny przycisk myszy 1", ["M:XButton2"] = "Boczny przycisk myszy 2",
        };
        static string KeyName(string b)
        {
            if (Names.TryGetValue(b, out var n)) return n; n = b.Substring(Math.Min(2, b.Length));
            if (n.Length == 2 && n[0] == 'D' && char.IsDigit(n[1])) return n.Substring(1);
            return n.StartsWith("NumPad") ? "Num " + n.Substring(6) : n;
        }

        // ---------- ustawienia ----------
        void OpenSettings()
        {
            if (splash) return; StopAudio(); ClearFx();
            SwEdit.IsChecked = cfg.Edit; SwSafe.IsChecked = cfg.Safe; SwAnim.IsChecked = cfg.Anim; SwFull.IsChecked = cfg.Full;
            TbTarget.Text = (cfg.Target / 1000.0).ToString("0.00", CultureInfo.InvariantCulture); TbTol.Text = cfg.Tol.ToString();
            newBind = cfg.Bind; newReset = cfg.Reset; newSong = cfg.Song; binding = null; Err.Visibility = Visibility.Collapsed;
            SettingsTexts(); TolText(); Settings.Visibility = Visibility.Visible;
        }
        void SettingsTexts()
        {
            string P = "Naciśnij przycisk…"; Brush on = new SolidColorBrush(C("#7A5A1E")), off = new SolidColorBrush(C("#2A2A33"));
            BindMain.Content = Short(binding == "main" ? P : KeyName(newBind)); BindReset.Content = Short(binding == "reset" ? P : KeyName(newReset));
            BindMain.Background = binding == "main" ? on : off; BindReset.Background = binding == "reset" ? on : off;
            BindInfo.Text = binding != null ? "Klawisz albo środkowy, prawy lub boczny przycisk myszy. Esc anuluje." : "Kliknij pole i naciśnij klawisz. Lewy przycisk myszy działa zawsze.";
            SongLabel.Text = "Piosenka: " + (string.IsNullOrEmpty(newSong) ? "Math edit (domyślna)" : Path.GetFileName(newSong));
        }
        static string Short(string n) => n.Replace("przycisk myszy", "myszy");
        bool Parse(out long target, out long tol)
        {
            tol = 0; target = 0;
            if (!double.TryParse(TbTarget.Text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var d) || d < 0.01 || d > 36000) return false;
            target = (long)Math.Round(d * 1000);
            if (!long.TryParse(TbTol.Text.Trim(), out tol)) tol = 10; tol = Math.Max(0, Math.Min(1000, tol)); return true;
        }
        void TolText()
        {
            if (TolInfo == null) return; if (!Parse(out var t, out var o)) { TolInfo.Text = "Wpisz poprawny czas, np. 1.00"; return; }
            long k = o / 10 * 10; TolInfo.Text = k == 0 ? $"Trafienie: dokładnie {Core.Sec(t)}" : $"Trafienie: od {Core.Sec(Math.Max(0, t - k))} do {Core.Sec(t + k)} (10 ms = 0.01 s)";
        }
        void Error(string m) { Err.Text = m; Err.Visibility = Visibility.Visible; }
        void StartBinding(string w) { binding = w; Keyboard.ClearFocus(); Focus(); SettingsTexts(); }
        void EndBinding(string n)
        {
            string w = binding; binding = null; Err.Visibility = Visibility.Collapsed;
            if (n != null)
            {
                if (n == (w == "main" ? newReset : newBind)) Error("Ten przycisk jest już zajęty. Wybierz inny.");
                else if (n == "K:F11") Error("F11 włącza pełny ekran. Wybierz inny.");
                else if (w == "main") newBind = n; else newReset = n;
            }
            SettingsTexts();
        }
        void Pick()
        {
            var d = new Microsoft.Win32.OpenFileDialog { Title = "Wybierz piosenkę", Filter = "Muzyka|*.mp3;*.wav;*.m4a;*.wma;*.aac;*.flac|Wszystkie pliki|*.*" };
            if (d.ShowDialog(this) == true) { newSong = d.FileName; SettingsTexts(); }
        }
        bool SaveSettings()
        {
            if (!Parse(out var t, out var o)) { Error("Wpisz poprawny czas, np. 1.00"); return false; }
            cfg.Target = t; cfg.Tol = o; cfg.Edit = SwEdit.IsChecked == true; cfg.Safe = SwSafe.IsChecked == true; cfg.Anim = SwAnim.IsChecked == true; cfg.Full = SwFull.IsChecked == true;
            cfg.Bind = newBind; cfg.Reset = newReset; cfg.Song = newSong; cfg.Save(); return true;
        }
        void CloseSettings() { binding = null; StopAudio(); LoadCustom(cfg.Song); Settings.Visibility = Visibility.Collapsed; Keyboard.ClearFocus(); Focus(); Render(); }
    }
}
