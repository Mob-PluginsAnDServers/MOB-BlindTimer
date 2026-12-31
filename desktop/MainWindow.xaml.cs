using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Mob.BlindTimer
{
    public partial class MainWindow : Window
    {
        static Color C(string s) => (Color)ColorConverter.ConvertFromString(s);
        readonly Config cfg = Config.Load(); readonly Core core; readonly Stopwatch clock = Stopwatch.StartNew(), fxClock = new Stopwatch(); readonly DispatcherTimer fxTimer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) }; readonly Random rnd = new Random();
        readonly Backdrop back = new Backdrop(); readonly Home home; readonly FxView fx; readonly Settings set; readonly Scaler homeS, fxS, setS; Scaler duelS; Duel duel; readonly Border full = new Border(), square = new Border { CornerRadius = new CornerRadius(20), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; readonly MathView fullM = new MathView(), squareM = new MathView();
        Intro intro; SoundPlayer hit, fail; MediaPlayer custom; string customPath; Click cDown, cUp; bool first = true, splash = true, open, testing, sure; int fxIndex = -1; string binding, nBind, nBind2, nReset, nSong; WindowStyle oldStyle; WindowState oldState; bool fullscreen;

        public MainWindow()
        {
            core = new Core(cfg); Ui.init(); home = new Home(); fx = new FxView(); set = new Settings(); InitializeComponent(); RestoreWindow();
            homeS = new Scaler(home, HomeK); fxS = new Scaler(fx, HomeK) { IsHitTestVisible = false }; setS = new Scaler(set, z => z.Width > z.Height * 1.1 && z.Width > 700 ? Math.Max(.72, Math.Min(1.7, z.Width / 1080)) : Math.Max(.72, Math.Min(1.5, z.Width / 480))) { Visibility = Visibility.Collapsed };
            homeS.scaled = k => home.Cache(k * Dpi); full.Child = fullM; square.Child = squareM; full.Visibility = square.Visibility = Visibility.Collapsed; foreach (var e in new UIElement[] { back, homeS, square, full, setS, fxS }) Root.Children.Add(e);
            Root.SizeChanged += (o, e) => { Canvas.ppd = Dpi; if (fxIndex >= 0) ShowFrame(fxIndex); }; SourceInitialized += (o, e) => DarkTitle(); Loaded += (o, e) => Start(); Closing += (o, e) => SaveWindow();
            home.dome.tap = home.deck.tap = () => Press(); home.reset.tap = ResetAll; home.gear.tap = OpenSettings; Sound(home.dome); for (int i = 0; i < 4; i++) { int n = i; home.chip[i].tap = () => { if (core.State != State.Zero) return; if (n < 3) Quick(Home.QUICK[n] * 1000L); else OpenDuel(); }; }
            full.MouseLeftButtonDown += (o, e) => { e.Handled = true; ClearFx(true); }; square.MouseLeftButtonDown += (o, e) => { e.Handled = true; ClearFx(true); }; fxTimer.Tick += (o, e) => FxTick();
            set.close.tap = CloseSettings; set.save.tap = () => { if (SaveSettings()) CloseSettings(); }; set.k1.b.tap = () => Bind("main"); set.k2.b.tap = () => Bind("reset"); set.k3.b.tap = () => Bind("p2"); set.pick.tap = Pick; set.test.tap = () => { if (testing) StopAudio(); else { PlaySong(nSong); Testing(true); } }; set.wipe.tap = () => { if (!sure) { sure = true; set.wipe.text = "Na pewno? Kliknij jeszcze raz"; set.wipe.invalidate(); return; } core.Clear(); Results(); };
            PreviewKeyDown += OnKey; PreviewKeyUp += (o, e) => Lift("K:" + Real(e)); PreviewMouseDown += OnMouse; PreviewMouseUp += (o, e) => Lift("M:" + e.ChangedButton); Deactivated += (o, e) => Lift(null);
#if SHOTS
            Loaded += (o, e) => RunShots();
#endif
        }
        /// <summary>Skala układu telefonowego: okno pionowe albo poziome, zawsze wektorowo ostre.</summary>
        static double HomeK(Size z) => z.Width > z.Height ? Math.Min(z.Width / 860, z.Height / 420) : Math.Min(z.Width / 400, z.Height / 760);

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

        double Dpi => VisualTreeHelper.GetDpi(this).PixelsPerDip;
        protected override void OnDpiChanged(DpiScale a, DpiScale b) { base.OnDpiChanged(a, b); Canvas.ppd = b.PixelsPerDip; homeS.InvalidateMeasure(); duelS?.InvalidateMeasure(); }
        protected override void OnStateChanged(EventArgs e) { base.OnStateChanged(e); Live(); }
        /// <summary>Tło stoi, gdy go nie widać: pod ustawieniami i po zminimalizowaniu.</summary>
        void Live() { back.live = cfg.Anim && !splash && !open && WindowState != WindowState.Minimized; if (back.live) back.invalidate(); }
        /// <summary>Chwila wciśnięcia, a nie chwila, w której program zdążył je obsłużyć.</summary>
        long Now() { int lag = Environment.TickCount - stamp; stamp = 0; long n = clock.ElapsedMilliseconds; return lag > 16 && lag < 8000 ? n - lag + 8 : n; }
        int stamp;

        // ---------- start ----------
        void Start()
        {
            Style(); Motion(); Render(); Activate(); Focus(); cDown = new Click("click_down", 1); cUp = new Click("click_up", .5);
            if (!cfg.Anim) { splash = false; hit = Snd("hit_song"); fail = Snd("fail_buzzer"); LoadCustom(cfg.Song); home.Enter(false); return; }
            back.live = false; homeS.Opacity = 0;
            // prawdziwe zadania startowe, od nich zależy pasek postępu
            intro = new Intro(new Action[] { () => hit = Snd("hit_song"), () => fail = Snd("fail_buzzer"), () => LoadCustom(cfg.Song), WarmFormulas, () => { LoadSettings(); set.Measure(new Size(480, 800)); } }, Root.ActualWidth > Root.ActualHeight * 1.15);
            intro.MouseLeftButtonDown += (o, e) => { e.Handled = true; intro.Skip(); }; intro.Finished += () => { splash = false; back.live = true; back.invalidate(); homeS.Opacity = 1; home.Enter(true); }; Root.Children.Add(intro);
        }
        void WarmFormulas() { var m = new MathView { Width = 200, Height = 200 }; m.Measure(new Size(200, 200)); m.Arrange(new Rect(0, 0, 200, 200)); foreach (var f in Frames.All) m.Show(f.Tex, Colors.White, 20, 0); }
        void Style() { home.style(cfg.Led, cfg.Big, cfg.Color); home.setRec(cfg.Rec); home.watch.tap = cfg.Big || cfg.Rec ? (Action)null : () => { home.deck.strike(); Press(); home.deck.release(); }; foreach (var d in new[] { home.led, home.watch }) { d.hold = cfg.Rec ? OpenSettings : (Action)null; d.IsHitTestVisible = cfg.Rec || d == home.watch && !cfg.Big; d.Cursor = d == home.watch && home.watch.tap != null ? Cursors.Hand : null; } }
        void Motion() { home.led.animated = home.watch.animated = home.dome.ambient = home.deck.ambient = set.save.ambient = cfg.Anim; Live(); home.dial.invalidate(); home.dome.invalidate(); home.deck.invalidate(); }
        void Sound(DomeView d) { d.down = () => { if (cfg.Click) cDown?.Play(); }; d.up = () => { if (cfg.Click) cUp?.Play(); }; }

        // ---------- sterowanie ----------
        void Press()
        {
            long now = Now(); if (splash) { intro?.Skip(); return; } if (fxIndex >= 0) { ClearFx(true); return; } if (!cfg.Big && cfg.Click) cDown?.Play();
            var a = core.Press(now); if (a == Act.None) { home.dial.nudge(); home.reset.setHot(true); return; } first = false; StopAudio(); ClearFx(false); Render(); if (a != Act.Stop) return; home.dial.kick.vel = 6;
            if (core.Over) { fail?.Play(); if (cfg.Anim) { fx.by = home.dial.T + home.dial.cy(); fx.fx0 = home.dial.L + home.dial.getWidth() / 2; fx.fail(); home.dial.nudge(); back.energy = 1; } }
            else if (core.Hit) { PlaySong(cfg.Song); if (cfg.Anim) { back.energy = 1; if (!cfg.Safe) Celebrate(); } }
        }
        void ResetAll() { if (splash) { intro?.Skip(); return; } StopAudio(); ClearFx(false); core.Reset(); home.reset.doSpin(); Render(); }
        void Quick(long ms) { bool on = !cfg.Edit && !cfg.Safe; cfg.Target = ms; if (on) { cfg.Edit = true; fx.note("Edit mode włączony, cel " + Core.Sec(ms), true); } cfg.Save(); Render(); }

        void Render()
        {
            var d = new InfoCard.Data(); var st = core.State; bool goal = cfg.Edit || cfg.Safe, over = st == State.Stopped && core.Over, ok = st == State.Stopped && core.Hit, hide = false; int[] th = Ui.THEMES[cfg.Color]; string key = KeyName(cfg.Bind), rst = KeyName(cfg.Reset); int ds = DialView.IDLE; string lb = cfg.Edit ? cfg.Safe ? "EDIT + SAFE" : "EDIT MODE" : cfg.Safe ? "SAFE MODE" : "GOTOWY", tm = home.dial.fmt(0);
            string[] cel = { cfg.Edit ? cfg.Safe ? "Cel i limit" : "Cel" : "Limit", Core.Sec(cfg.Target) }, tl = { "Tolerancja", "±" + cfg.Tol + " ms" }; var best = cfg.Edit && !cfg.Safe ? core.Best(cfg.Target) : null; var hs = core.History; home.setZero(st == State.Zero); for (int i = 0; i < 3; i++) home.chip[i].setHot(goal && cfg.Target == Home.QUICK[i] * 1000L);
            if (goal) d.metrics = cfg.Edit ? st == State.Zero && best != null ? new[] { cel, tl, new[] { "Rekord", Core.Signed(best.Value) } } : new[] { cel, tl } : new[] { cel };
            if (st == State.Zero) { d.chips = true; if (!goal) { d.title = "Kliknij albo naciśnij: " + key; d.lines = new[] { new[] { "", !first && hs.Length > 0 && hs[0].StartsWith("0:") ? "Ostatnio: " + Core.Sec(long.Parse(hs[0].Substring(2))) : "Wybierz cel albo graj bez celu." } }; } home.main("play", "START", th[1], th[2], false); }
            else if (st == State.Running) { ds = DialView.RUN; lb = "LICZYSZ…"; hide = true; d.tint = Ui.CORAL; if (goal) d.lines = new[] { new[] { "eyeoff", "Czas jest ukryty." } }; else { d.title = "Czas jest ukryty"; d.lines = new[] { new[] { "", "Licz w głowie. Zatrzymasz: " + key + "." } }; } home.main("stop", "STOP", Ui.CORAL, Ui.CORAL2, false); }
            else
            {
                ds = DialView.STOP; lb = "TWÓJ CZAS"; tm = home.dial.fmt(core.Elapsed); d.tint = Ui.AMBER; string[] go = { "resume", key + ": czas znika i liczy dalej" }, re = { "reset", rst + ": wyzeruj do 0" }; home.main("resume", "DALEJ", Ui.AMBER, Ui.AMBER2, false);
                if (over) { ds = DialView.OVER; lb = "PRZEKROCZONO!"; d.tint = d.metricCol = Ui.CORAL; d.metrics = new[] { new[] { "Limit", Core.Sec(cfg.Target) }, new[] { "Przekroczono o", Core.Sec(Core.TruncDiff(core.Elapsed, cfg.Target)) } }; d.lines = new[] { new[] { "reset", rst + ": zagraj od nowa" } }; home.main("end", "KONIEC", Ui.CORAL, Ui.CORAL2, true); }
                else if (cfg.Safe) { ds = DialView.SAFE; lb = "BEZPIECZNIE"; hide = true; tm = home.dial.fmt(0); d.tint = Ui.GREEN; d.metrics = new[] { new[] { "Limit", Core.Sec(cfg.Target) } }; d.lines = new[] { go }; }
                else if (cfg.Edit) { long df = Core.TruncDiff(core.Elapsed, cfg.Target); if (ok) { ds = DialView.HIT; lb = "TRAFIONE!"; d.tint = Ui.GREEN; } else if (core.NewBest) lb = "NOWY REKORD!"; d.metricCol = ok ? Ui.GREEN : Ui.AMBER; d.metrics = new[] { cel, new[] { "Różnica", Core.Signed(df) } }; d.gauge = true; d.diff = df; d.tol = cfg.Tol; }
                else d.lines = new[] { go, re };
            }
            home.dial.show(ds, lb, tm, hide); home.card.show(d); home.reset.dim = st == State.Zero; home.reset.setHot(over); back.accent(over ? Ui.CORAL : cfg.Big || cfg.Led ? Ui.mix(th[0], unchecked((int)0xFF000000), .2f) : st == State.Running ? Ui.CORAL : st == State.Stopped && !ok && !cfg.Safe ? Ui.AMBER : ok ? th[1] : th[2]);
        }

        // ---------- 1 na 1 ----------
        void OpenDuel()
        {
            if (duel != null || open || splash) return; ClearFx(false); StopAudio(); duel = new Duel(cfg.Edit || cfg.Safe ? cfg.Target : 10000, cfg.Color, new[] { KeyName(cfg.Bind), KeyName(cfg.Bind2) }, cfg.Anim, Sound, Now); duel.exit.tap = CloseDuel; duel.style(cfg.DuelLed); duel.swap.tap = () => { cfg.DuelLed = !cfg.DuelLed; cfg.Save(); duel?.style(cfg.DuelLed); };
            duel.win = q => { if (!cfg.Anim) return; back.energy = duel.over ? 1 : .5f; if (duel.over) fx.burst(q.L + q.dome.L + q.dome.getWidth() / 2, q.T + q.dome.T + q.dome.cy(), q.dome.radius(), q.th[0], Ui.mix(q.th[0], -1, .5f)); };
            var dl = duel; duelS = new Scaler(duel, HomeK) { scaled = k => dl.Cache(k * Dpi) }; Root.Children.Insert(Root.Children.IndexOf(setS), duelS); var s = duelS; Fade(s, true); Fade(homeS, false);
        }
        void CloseDuel() { if (duel == null) return; duel.stop(); duel = null; var s = duelS; duelS = null; fx.clear(); s.IsHitTestVisible = false; Fade(s, false, () => Root.Children.Remove(s)); Fade(homeS, true); Render(); }
        static readonly Dictionary<UIElement, int> fades = new Dictionary<UIElement, int>();
        static void Fade(UIElement e, bool show, Action done = null) { fades.TryGetValue(e, out int id); fades[e] = ++id; e.IsHitTestVisible = show; if (show) e.Visibility = Visibility.Visible; double a = show ? 0 : e.Opacity; Anim.Run(show ? 260 : 200, k => { if (fades[e] == id) e.Opacity = show ? a + (1 - a) * Ui.ENTER.getInterpolation(k) : a * (1 - k); }, () => { if (fades[e] != id) return; if (!show) e.Visibility = Visibility.Collapsed; fades.Remove(e); fades[e] = id; done?.Invoke(); }); }

        // ---------- efekty ----------
        void Celebrate() { (cfg.Full ? full : square).Visibility = Visibility.Visible; if (!cfg.Full) Burst(); ShowFrame(0); fxClock.Restart(); fxTimer.Start(); }
        void Burst() => fx.burst(home.fxX, home.fxY, home.fxR, Ui.THEMES[cfg.Color][cfg.Big ? 0 : 1], Ui.THEMES[cfg.Color][2]);
        void FxTick() { long t = fxClock.ElapsedMilliseconds, a = 0; int i = 0; while (i < Frames.All.Count && (a += Frames.All[i].Ms) <= t) i++; if (i >= Frames.All.Count) ClearFx(true); else if (i != fxIndex) ShowFrame(i); }
        void ShowFrame(int i)
        {
            bool same = i == fxIndex; fxIndex = i; var f = Frames.All[i]; var box = cfg.Full ? full : square; var m = cfg.Full ? fullM : squareM; box.Background = new SolidColorBrush(C(f.Bg)); double k = homeS.K;
            if (!cfg.Full) { double z = Math.Max(96, Math.Min(190, home.dial.T + home.dial.topEdge() - 12)) * k; square.Width = square.Height = z; square.CornerRadius = new CornerRadius(20 * k); square.Margin = new Thickness((home.dial.L + home.dial.getWidth() / 2) * k - z / 2, 6 * k, 0, 0); }
            double em = cfg.Full ? f.Size * 1.4 * Math.Min(Root.ActualWidth / 420, Root.ActualHeight / 420) : f.Size * .62 * k; m.Show(f.Tex, C(f.Fg), em, f.Glitch ? (same ? m.Shift : (rnd.NextDouble() - .5) * .24) : 0);
        }
        void ClearFx(bool end) { bool was = fxIndex >= 0; fxTimer.Stop(); fxIndex = -1; full.Visibility = square.Visibility = Visibility.Collapsed; fx.clear(); if (was && end && cfg.Full) Burst(); }

        // ---------- dźwięk ----------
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
            var m = new MediaPlayer(); m.MediaEnded += (o, e) => Testing(false); m.MediaFailed += (o, e) => { if (custom == m) { custom = null; hit?.Play(); } };
            m.Open(new Uri(path)); custom = m;
        }
        void PlaySong(string path)
        {
            StopAudio(); LoadCustom(path);
            if (custom != null) { custom.Position = TimeSpan.Zero; custom.Play(); } else hit?.Play();
        }
        void StopAudio() { Testing(false); hit?.Stop(); fail?.Stop(); custom?.Stop(); }

        void Testing(bool on) { if (testing == on) return; testing = on; set.test.busy = on; set.test.text = on ? "Zatrzymaj" : "Odtwórz test"; set.test.invalidate(); }

        // ---------- klawisze ----------
        string heldKey; DomeView heldDome;
        static Key Real(KeyEventArgs e) => e.Key == Key.System ? e.SystemKey : e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key;
        void OnKey(object o, KeyEventArgs e)
        {
            stamp = e.Timestamp; var k = Real(e); if (binding != null) { e.Handled = true; EndBind(k == Key.Escape ? null : "K:" + k); return; } if (k == Key.System || k == Key.F4 && Keyboard.Modifiers == ModifierKeys.Alt) return;
            if (k == Key.F11) { e.Handled = true; if (!e.IsRepeat) ToggleFullscreen(); return; }
            if (open) { if (k == Key.Escape) { e.Handled = true; CloseSettings(); } else if (k == Key.Enter) { e.Handled = true; if (SaveSettings()) CloseSettings(); } return; }
            if (k == Key.Escape) { e.Handled = true; if (e.IsRepeat || splash) return; if (duel != null) CloseDuel(); else if (fxIndex >= 0) ClearFx(true); else if (cfg.Rec) OpenSettings(); else if (fullscreen) ToggleFullscreen(); return; }
            if (Trigger("K:" + k, e.IsRepeat)) e.Handled = true;
        }
        void OnMouse(object o, MouseButtonEventArgs e) { stamp = e.Timestamp; if (e.ChangedButton == MouseButton.Left) { if (binding != null) { EndBind(null); e.Handled = true; } return; } string n = "M:" + e.ChangedButton; if (binding != null) { e.Handled = true; EndBind(n); return; } if (!open && Trigger(n, false)) e.Handled = true; }
        readonly Dictionary<string, Action> lifts = new Dictionary<string, Action>();
        bool Trigger(string n, bool repeat)
        {
            if (duel != null) { int p = n == cfg.Bind ? 0 : n == cfg.Bind2 ? 1 : -1; if (p < 0) return n == cfg.Reset; if (repeat) return true; var d = duel.s[p].dome; d.strike(); duel.press(p); lifts[n] = d.release; return true; }
            if (n == cfg.Bind) { if (!repeat) { if (!splash && fxIndex < 0) { home.strike(); lifts[n] = home.release; } Press(); } return true; }
            if (n == cfg.Reset) { if (!repeat) ResetAll(); return true; } return false;
        }
        void Lift(string n) { if (n == null) { foreach (var a in lifts.Values) a(); lifts.Clear(); } else if (lifts.TryGetValue(n, out var a)) { lifts.Remove(n); a(); } }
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
        void OpenSettings() { if (splash || open || duel != null) return; Lift(null); StopAudio(); ClearFx(false); LoadSettings(); open = true; Live(); set.Top(); Fade(setS, true); }
        void LoadSettings()
        {
            set.edit.init(cfg.Edit); set.safe.init(cfg.Safe); set.anim.init(cfg.Anim); set.full.init(cfg.Full); set.full.setEnabled(cfg.Anim); set.rec.init(cfg.Rec); set.click.init(cfg.Click); set.target.ed.Text = (cfg.Target / 1000.0).ToString("0.00", CultureInfo.InvariantCulture); set.tol.ed.Text = cfg.Tol.ToString(); set.look(cfg.Led, cfg.Big, cfg.Color); nBind = cfg.Bind; nBind2 = cfg.Bind2; nReset = cfg.Reset; nSong = cfg.Song; binding = null; Keys(); Results(); set.Preview();
        }
        void Keys() { set.k1.show(KeyName(nBind), binding == "main"); set.k2.show(KeyName(nReset), binding == "reset"); set.k3.show(KeyName(nBind2), binding == "p2"); set.song.Text = string.IsNullOrEmpty(nSong) ? "Math edit (domyślna)" : System.IO.Path.GetFileName(nSong); }
        void Results()
        {
            sure = false; set.wipe.text = "Wyczyść wyniki"; var h = core.History; var b = core.Best(cfg.Target); string s = b != null ? "Rekord dla " + Core.Sec(cfg.Target) + ":  " + Core.Signed(b.Value) + "\n" : ""; s += h.Length == 0 ? "Tu pojawią się Twoje ostatnie próby." : "Ostatnie próby:";
            for (int i = 0; i < Math.Min(5, h.Length); i++) { var q = h[i].Split(':'); if (q.Length < 2 || !long.TryParse(q[0], out var t) || !long.TryParse(q[1], out var ms)) continue; s += "\n" + (i + 1) + ".  " + Core.Sec(ms) + (t > 0 ? "   (cel " + Core.Sec(t) + ", " + Core.Signed(Core.TruncDiff(ms, t)) + ")" : ""); } set.res.Text = s; set.wipe.IsEnabled = h.Length > 0 || cfg.Best.Count > 0; set.wipe.invalidate();
        }
        void Bind(string w) { binding = w; Keyboard.ClearFocus(); Focus(); Keys(); }
        void EndBind(string n)
        {
            string w = binding; binding = null; if (n != null) { bool taken = w != "main" && n == nBind || w != "reset" && n == nReset || w != "p2" && n == nBind2; if (taken) fx.note("Ten przycisk jest już zajęty"); else if (n == "K:F11") fx.note("F11 włącza pełny ekran"); else if (w == "main") nBind = n; else if (w == "reset") nReset = n; else nBind2 = n; } Keys();
        }
        void Pick() { var d = new Microsoft.Win32.OpenFileDialog { Title = "Wybierz piosenkę", Filter = "Muzyka|*.mp3;*.wav;*.m4a;*.wma;*.aac;*.flac|Wszystkie pliki|*.*" }; if (d.ShowDialog(this) == true) { StopAudio(); nSong = d.FileName; Keys(); } }
        bool SaveSettings()
        {
            if (!set.Parse(out var t, out var o)) { fx.note("Wpisz poprawny czas, np. 1.00"); return false; } bool toRec = set.rec.on && !cfg.Rec; cfg.Target = t; cfg.Tol = o; cfg.Edit = set.edit.on; cfg.Safe = set.safe.on; cfg.Anim = set.anim.on; cfg.Full = set.full.on; cfg.Rec = set.rec.on; cfg.Click = set.click.on; cfg.Led = set.uiLed; cfg.Big = set.uiBig; cfg.Color = set.uiColor; cfg.Bind = nBind; cfg.Bind2 = nBind2; cfg.Reset = nReset; cfg.Song = nSong; cfg.Save(); Style(); Motion(); if (toRec) fx.note("Esc albo przytrzymanie wyświetlacza: ustawienia", true); return true;
        }
        void CloseSettings() { binding = null; StopAudio(); LoadCustom(cfg.Song); open = false; Live(); Fade(setS, false); Keyboard.ClearFocus(); Focus(); Render(); }
    }
}
