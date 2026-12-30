#if SHOTS
// Tylko do testów w CI (kompilowane osobno, nie trafia do wydania).
using System;
using System.IO;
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
            var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(Path.Combine("shots", n + ".png"))) e.Save(f);
        }
        static void Is(bool ok, string m) { File.AppendAllText("shots/log.txt", (ok ? "OK   " : "FAIL ") + m + "\n"); }
        void SimKey(Key k) { RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(this), 0, k) { RoutedEvent = PreviewKeyDownEvent }); }
        void Force(long ms) { core.Reset(); core.Press(0); core.Press(ms); ClearFx(); Render(); }
        void Go(long ms) { ResetAll(); Press(); core.GetType().GetField("t0", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(core, clock.ElapsedMilliseconds - ms); Press(); }
        async Task Size(double w, double h) { Width = w + (ActualWidth - Root.ActualWidth); Height = h + (ActualHeight - Root.ActualHeight); await Task.Delay(250); }
        public async void RunShots()
        {
            try
            {
                Directory.CreateDirectory("shots"); Is(Frames.All.Count == 49 && Frames.All.Sum(f => f.Ms) == 14390, "klatki 49 / 14390 ms: " + Frames.All.Count + "/" + Frames.All.Sum(f => f.Ms));
                await Size(480, 800); foreach (var ms in new[] { 0.7, 1.7, 2.4, 2.85, 3.2, 3.9, 4.6, 5.4, 6.3 }) { while (intro.Time < ms) await Task.Delay(15); Shot("intro" + (int)(ms * 100), 144); }
                Is(intro.FilmPlaying, "film gra"); Is(intro.Shown <= 1, "postep " + intro.Shown); await Task.Delay(1500); Is(!splash && !Root.Children.Contains(intro) && Main.Opacity > .99, "ekran ladowania znika");
                Is(hit != null && fail != null, "dzwieki wczytane");
                Shot("idle"); Shot("idle200", 192);
                SimKey(Key.Space); Is(core.State == State.Running && Result.Text == "", "spacja startuje, czas ukryty"); await Task.Delay(300); Shot("run");
                SimKey(Key.Space); Is(core.State == State.Stopped, "spacja zatrzymuje " + core.Elapsed); await Task.Delay(300); Shot("stop");
                SimKey(Key.R); Is(core.State == State.Zero, "R resetuje");
                cfg.Edit = true; Go(1005); Is(core.Hit && Full.Visibility == Visibility.Visible, "trafienie " + core.Elapsed + " -> animacja"); SimKey(Key.Space); Is(fxIndex < 0 && core.State == State.Stopped, "klawisz zamyka animacje"); Shot("hit");
                Go(1300); Is(!core.Hit && Full.Visibility != Visibility.Visible, "pudlo bez animacji"); await Task.Delay(200); Shot("miss");
                cfg.Safe = true; Go(900); Is(Result.Text == "???", "safe: czas ukryty"); await Task.Delay(200); Shot("safe");
                Go(1003); Is(Result.Text == "???" && Full.Visibility != Visibility.Visible, "safe: bez animacji pi przy trafieniu");
                Go(1500); Is(core.Over && Fail.Visibility == Visibility.Visible, "safe: przekroczono"); await Task.Delay(480); Shot("over");
                Press(); Is(core.State == State.Stopped, "KONIEC blokuje dalej"); await Task.Delay(1300); Is(Fail.Visibility == Visibility.Collapsed, "X znika"); Shot("over2"); ResetAll(); await Task.Delay(200); Shot("safeidle");
                cfg.Safe = false; cfg.Full = false; Go(1000); await Task.Delay(200); fxTimer.Stop(); ShowFrame(27); Shot("square", 192); cfg.Full = true;
                ResetAll(); OpenSettings(); await Task.Delay(100); Shot("set", 144); StartBinding("main"); SimKey(Key.F8); Is(newBind == "K:F8", "bind F8"); StartBinding("reset"); SimKey(Key.F8); Is(newReset == "K:R" && Err.Visibility == Visibility.Visible, "zajety przycisk odrzucony"); newBind = "M:XButton1"; SettingsTexts(); await Size(340, 520); Shot("setsmall");
                TbTarget.Text = "7,5"; Is(SaveSettings() && cfg.Target == 7500 && Config.Load().Bind == "M:XButton1" && Config.Load().Target == 7500, "zapis ustawien"); CloseSettings(); cfg.Bind = "K:Space"; cfg.Target = 1000; Render();
                cfg.Safe = true; Force(700); await Task.Delay(100); Shot("small"); cfg.Safe = false;
                await Size(1880, 1000); Force(65432); Shot("wide"); OpenSettings(); Shot("setwide"); CloseSettings();
                cfg.Full = true; Full.Visibility = Visibility.Visible; foreach (int i in new[] { 0, 1, 3, 6, 7, 8, 12, 15, 17, 21, 28, 30, 31, 38, 40 }) { ShowFrame(i); Shot("m" + i.ToString("00")); }
                await Size(480, 800); foreach (int i in new[] { 1, 28, 31, 40 }) { ShowFrame(i); Shot("p" + i.ToString("00")); }
                ClearFx(); ToggleFullscreen(); await Task.Delay(500); Is(Root.ActualWidth >= SystemParameters.PrimaryScreenWidth, "pelny ekran " + Root.ActualWidth + "x" + Root.ActualHeight); ResetAll(); splash = true; Start(); foreach (var ms in new[] { 2.0, 3.0, 5.2 }) { while (intro.Time < ms) await Task.Delay(15); Shot("introw" + (int)(ms * 100)); } SimKey(Key.Space); await Task.Delay(2200); Is(!splash && core.State == State.Zero, "klawisz pomija intro, timer nie rusza"); ToggleFullscreen(); await Task.Delay(300); Is(WindowStyle == WindowStyle.SingleBorderWindow, "powrot z pelnego ekranu");
                Is(true, "KONIEC TESTU");
            }
            catch (Exception ex) { Is(false, ex.ToString()); }
            Close();
        }
    }
}
#endif
