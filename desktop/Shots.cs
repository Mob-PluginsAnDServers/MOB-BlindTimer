#if SHOTS
// Tylko do testów w CI (kompilowane osobno, nie trafia do wydania).
using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Mob.BlindTimer
{
    public partial class MainWindow
    {
        void Shot(string n, double dpi = 96)
        {
            UpdateLayout(); var r = new RenderTargetBitmap((int)(Root.ActualWidth * dpi / 96), (int)(Root.ActualHeight * dpi / 96), dpi, dpi, PixelFormats.Pbgra32); r.Render(Root);
            var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(System.IO.Path.Combine("shots", n + ".png"))) e.Save(f);
        }
        static void Is(bool ok, string m) { File.AppendAllText("shots/log.txt", (ok ? "OK   " : "FAIL ") + m + "\n"); }
        void SimKey(Key k) { RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(this), 0, k) { RoutedEvent = PreviewKeyDownEvent }); }
        void KeyDn(Key k) { SimKey(k); } void KeyUpp(Key k) => Lift("K:" + k);
        void Go(long ms) { ResetAll(); Press(); core.t0 = clock.ElapsedMilliseconds - ms; Press(); }
        async Task Size(double w, double h) { Width = w + (ActualWidth - Root.ActualWidth); Height = h + (ActualHeight - Root.ActualHeight); await Task.Delay(300); }
        void Look(bool led, bool big, int col, bool rec = false) { cfg.Led = led; cfg.Big = big; cfg.Color = col; cfg.Rec = rec; Style(); Render(); }
        async Task<double> Fps(int ms) { await Task.Delay(400); int n = 0; TimeSpan l = TimeSpan.Zero; EventHandler q = (o, e) => { var t = ((RenderingEventArgs)e).RenderingTime; if (t != l) { l = t; n++; } }; var w = Stopwatch.StartNew(); CompositionTarget.Rendering += q; await Task.Delay(ms); CompositionTarget.Rendering -= q; return n / w.Elapsed.TotalSeconds; }
        async Task Bench()
        {
            Directory.CreateDirectory("shots"); void L(string x) => File.AppendAllText("shots/log.txt", "BENCH " + x + "\n"); await Size(516, 860); intro.Skip(); while (splash) await Task.Delay(50); await Task.Delay(4000); L("tier " + (RenderCapability.Tier >> 16));
            foreach (bool cache in new[] { false }) { Ticker.slow = false; L("cache=" + cache + " idle " + await Fps(4000)); Ticker.slow = false; back.live = false; L("  bez tla " + await Fps(4000)); back.live = true; back.invalidate(); Ticker.slow = false; Press(); L("  liczenie " + await Fps(4000)); ResetAll(); await Task.Delay(1500); }
            foreach (View v in new View[] { home.led, home.dome, home.card, back, home.gear }) { var pt = Stopwatch.StartNew(); for (int i = 0; i < 60; i++) { var dv = new DrawingVisual(); using (var dc = dv.RenderOpen()) { var c = new Canvas(dc); v.onDraw(c); c.Done(); } } L("rysowanie " + v.GetType().Name + " ms " + (pt.Elapsed.TotalMilliseconds / 60).ToString("0.00")); } Close();
        }
        public async void RunShots()
        {
            if (Environment.GetEnvironmentVariable("BENCH") != null) { try { await Bench(); } catch (Exception ex) { File.AppendAllText("shots/log.txt", ex.ToString()); Close(); } return; }
            try
            {
                Directory.CreateDirectory("shots"); await Size(516, 860); while (intro.Time < 5.4) await Task.Delay(15); Shot("00intro"); Is(intro.FilmPlaying, "film gra"); await Task.Delay(1500); Is(!splash, "ekran ladowania znika"); Shot("01enter"); await Task.Delay(1800); Is(!Root.Children.Contains(intro) && homeS.Opacity == 1, "intro usuniete");
                Is(hit != null && fail != null, "dzwieki wczytane"); File.AppendAllText("shots/log.txt", "INFO klik: " + cDown.Ok + "\n");
                Shot("02idle"); Shot("02idle2x", 192); KeyDn(Key.Space); Is(core.State == State.Running && home.dial.hidden, "spacja startuje, czas ukryty"); Is(home.dome.held, "przycisk wcisniety"); await Task.Delay(120); Shot("03press"); KeyUpp(Key.Space); Is(!home.dome.held, "przycisk puszczony"); await Task.Delay(900); Shot("04run"); KeyDn(Key.Space); KeyUpp(Key.Space); Is(core.State == State.Stopped, "spacja zatrzymuje " + core.Elapsed); await Task.Delay(1500); Shot("05stop"); Is(core.History.Length == 1 && core.History[0].StartsWith("0:"), "proba zapisana");
                SimKey(Key.R); Is(core.State == State.Zero, "R resetuje"); home.chip[0].tap(); Is(cfg.Edit && cfg.Target == 5000, "szybki cel 5 s"); await Task.Delay(500); Shot("06chip"); Go(5230); await Task.Delay(1500); Shot("07miss"); Go(4900); await Task.Delay(1200); Is(core.Best(5000) == -100 && core.NewBest, "rekord " + core.Best(5000)); Shot("08best"); Press(); Press(); Is(core.History.Length == 3, "po DALEJ bez zapisu"); ResetAll(); await Task.Delay(500); Shot("09zero");
                Go(5000); Is(core.Hit && full.Visibility == Visibility.Visible, "trafienie -> animacja"); SimKey(Key.Space); Is(fxIndex < 0 && core.State == State.Stopped, "klawisz zamyka animacje"); await Task.Delay(500); Shot("10hit"); cfg.Full = false; Go(5000); await Task.Delay(300); fxTimer.Stop(); ShowFrame(27); Shot("11square"); cfg.Full = true;
                int n = core.History.Length; cfg.Safe = true; Go(4000); Is(home.dial.hidden && home.dial.time == home.dial.fmt(0) && core.History.Length == n, "safe: czas ukryty i nie zapisany"); await Task.Delay(900); Shot("12safe"); Go(5000); Is(full.Visibility != Visibility.Visible, "safe: bez animacji pi"); Go(5230); Is(core.Over, "safe: przekroczono"); await Task.Delay(350); Shot("13over"); Press(); Is(core.State == State.Stopped, "KONIEC blokuje dalej"); await Task.Delay(1700); Shot("14over2"); cfg.Safe = false; ResetAll();
                home.chip[3].tap(); await Task.Delay(700); Is(duel != null, "pojedynek otwarty"); Shot("20duel"); KeyDn(Key.Space); KeyDn(Key.Return); Is(duel.s[0].st == 1 && duel.s[1].st == 1, "dwa klawisze naraz"); KeyUpp(Key.Space); KeyUpp(Key.Return); await Task.Delay(700); Shot("21run");
                for (int k = 0; k < 5; k++) { if (k > 0) { KeyDn(Key.Space); KeyUpp(Key.Space); KeyDn(Key.Return); KeyUpp(Key.Return); } duel.s[0].t0 = clock.ElapsedMilliseconds - 5120; duel.s[1].t0 = clock.ElapsedMilliseconds - 4500; KeyDn(Key.Space); KeyUpp(Key.Space); if (k == 0) { await Task.Delay(700); Shot("22wait"); Is(!duel.done, "czeka na drugiego"); } duel.s[1].t0 = clock.ElapsedMilliseconds - 4500; KeyDn(Key.Return); KeyUpp(Key.Return); for (int w = 0; w < 80 && !duel.done; w++) await Task.Delay(50); Is(duel.done && duel.s[0].score == k + 1 && duel.s[1].score == 0, "punkt " + (k + 1)); if (k == 0) { await Task.Delay(700); Shot("23point"); await Size(1280, 720); Shot("24wide"); duel.swap.tap(); await Task.Delay(300); Is(!Config.Load().DuelLed && duel.s[0].watch.time == "5.12", "stopery w 1 na 1"); Shot("26watch"); await Size(516, 860); Shot("27watch"); duel.swap.tap(); await Size(516, 860); } if (k == 4) { Is(duel.over, "koniec meczu"); Shot("25win"); } else { await Task.Delay(700); KeyDn(Key.Space); KeyUpp(Key.Space); Is(!duel.done, "kolejna runda"); } }
                SimKey(Key.Escape); await Task.Delay(500); Is(duel == null && homeS.Visibility == Visibility.Visible, "Esc zamyka pojedynek");
                OpenSettings(); await Task.Delay(500); Shot("30set"); set.Scroll(760); await Task.Delay(200); Shot("31set"); set.Scroll(1500); await Task.Delay(200); Shot("32set"); Bind("main"); await Task.Delay(300); set.Scroll(500); await Task.Delay(100); Shot("33bind"); SimKey(Key.F8); Is(nBind == "K:F8", "bind F8"); Bind("reset"); SimKey(Key.F8); Is(nReset == "K:R", "zajety przycisk odrzucony"); Bind("p2"); SimKey(Key.L); Is(nBind2 == "K:L", "klawisz gracza 2"); await Size(1280, 720); set.Scroll(0); Shot("34wide"); set.Scroll(500); Shot("35wide");
                set.target.ed.Text = "abc"; SaveSettings(); await Task.Delay(500); Shot("36err"); set.target.ed.Text = "7,5"; set.look(false, true, 2); Is(SaveSettings() && Config.Load().Target == 7500 && Config.Load().Bind == "K:F8" && Config.Load().Bind2 == "K:L" && !Config.Load().Led && Config.Load().Color == 2 && Config.Load().Best[5000] == 0, "zapis ustawien"); CloseSettings(); await Task.Delay(1200); Is(!open && setS.Visibility != Visibility.Visible, "ustawienia zamkniete"); cfg.Bind = "K:Space"; cfg.Bind2 = "K:Return"; cfg.Target = 5000;
                var m = new[] { new[] { 1, 1, 0 }, new[] { 0, 1, 2 }, new[] { 1, 0, 3 }, new[] { 0, 0, 0 } }; foreach (var z in new[] { new[] { 516, 860 }, new[] { 1280, 720 }, new[] { 380, 560 } }) for (int i = 0; i < 4; i++) { await Size(z[0], z[1]); Look(m[i][0] == 1, m[i][1] == 1, m[i][2]); ResetAll(); await Task.Delay(700); Shot("5" + i + "_" + z[0]); Go(5230); await Task.Delay(900); Shot("5" + i + "s_" + z[0]); }
                await Size(1280, 720); Look(true, true, 0, true); ResetAll(); Go(9980); await Task.Delay(1200); Shot("60rec"); await Size(516, 860); Shot("61rec"); SimKey(Key.Escape); Is(open, "Esc w trybie nagrywania otwiera ustawienia"); CloseSettings(); home.dial.hold(); Is(open, "przytrzymanie otwiera ustawienia"); CloseSettings(); Look(true, true, 0);
                ToggleFullscreen(); await Task.Delay(700); Is(Root.ActualWidth >= SystemParameters.PrimaryScreenWidth, "pelny ekran " + Root.ActualWidth + "x" + Root.ActualHeight); Shot("70full"); var sw = Stopwatch.StartNew(); int fr = 0; EventHandler q = (o, e) => fr++; CompositionTarget.Rendering += q; ResetAll(); Press(); await Task.Delay(3000); CompositionTarget.Rendering -= q; File.AppendAllText("shots/log.txt", "INFO klatki/s: " + fr / sw.Elapsed.TotalSeconds + " slow=" + Ticker.slow + "\n"); ToggleFullscreen(); await Task.Delay(300); Is(WindowStyle == WindowStyle.SingleBorderWindow, "powrot z pelnego ekranu");
                core.Clear(); Is(Config.Load().History == "" && Config.Load().Best.Count == 0, "czyszczenie wynikow"); var pt = Stopwatch.StartNew(); foreach (View v in new View[] { home.led, home.dome, home.card, back, home.gear }) { pt.Restart(); for (int i = 0; i < 60; i++) { var dv = new DrawingVisual(); using (var dc = dv.RenderOpen()) { var c = new Canvas(dc); v.onDraw(c); c.Done(); } } File.AppendAllText("shots/log.txt", "INFO rysowanie " + v.GetType().Name + " ms: " + (pt.Elapsed.TotalMilliseconds / 60).ToString("0.00") + "\n"); } Is(true, "KONIEC TESTU");
            }
            catch (Exception ex) { Is(false, ex.ToString()); }
            Close();
        }
    }
}
#endif
