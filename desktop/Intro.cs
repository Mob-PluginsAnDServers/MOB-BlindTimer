using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Mob.BlindTimer
{
    /// <summary>Filmowy ekran ładowania: scena 3D (wideo) i interfejs rysowany na żywo. Postęp wynika z prawdziwych zadań.</summary>
    public class Intro : Grid
    {
        const double UiIn = 3.35, BarA = 3.75, BarB = 6.15, Limit = 15;
        public event Action Finished;
        readonly MediaElement film = new MediaElement { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Close, Stretch = Stretch.UniformToFill, IsMuted = true, ScrubbingEnabled = false };
        readonly Overlay ui; readonly List<Action> jobs; readonly int total; int done; bool filmOk = true, opened, playing, leaving, skip; double shown;
        readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch(), life = System.Diagnostics.Stopwatch.StartNew(); double offset;
        readonly ScaleTransform zoom = new ScaleTransform(1, 1); readonly bool wide;
        public double Time => offset + clock.Elapsed.TotalSeconds;
        public bool FilmPlaying => playing && filmOk; public double Shown => shown;

        public Intro(IEnumerable<Action> work, bool wide)
        {
            this.wide = wide; jobs = new List<Action>(work); total = jobs.Count + 1; Background = new SolidColorBrush(Color.FromRgb(1, 2, 6)); ClipToBounds = true; Cursor = System.Windows.Input.Cursors.Hand;
            RenderTransform = zoom; RenderTransformOrigin = new Point(.5, .5); film.Opacity = 0; Children.Add(film); ui = new Overlay(this); Children.Add(ui);
            film.MediaOpened += (o, e) => { if (!opened) { opened = true; done++; } playing = true; film.Opacity = 1; offset = 0; clock.Restart(); };
            film.MediaFailed += (o, e) => NoFilm();
            Loaded += (o, e) =>
            {
                try
                {
                    string p = Extract(wide ? "intro_poziom.mp4" : "intro_pion.mp4"); film.Source = new Uri(p); film.Play();
                }
                catch { NoFilm(); }
                CompositionTarget.Rendering += Tick;
            };
        }
        static string Extract(string name)
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "MOB-BlindTimer"), p = System.IO.Path.Combine(dir, "v2_" + name); Directory.CreateDirectory(dir);
            using (var r = Application.GetResourceStream(new Uri("assets/" + name, UriKind.Relative)).Stream)
            {
                if (File.Exists(p) && new FileInfo(p).Length == r.Length) return p;
                using (var f = File.Create(p)) r.CopyTo(f);
            }
            return p;
        }
        /// <summary>Jedno zadanie co kilka klatek, między klatkami animacji, więc rysowanie nigdy nie zagłodzi ładowania.</summary>
        void NextJob()
        {
            if (jobs.Count == 0 || ++frames % 3 != 0) return; var j = jobs[0]; jobs.RemoveAt(0); try { j(); } catch { } done++;
        }
        int frames;
        void NoFilm() { if (!filmOk) return; filmOk = false; if (!opened) { opened = true; done++; } film.Visibility = Visibility.Collapsed; offset = UiIn; clock.Restart(); }
        public void Skip() { if (Time > .4) skip = true; }
        void Tick(object s, EventArgs e)
        {
            NextJob();
            if (!clock.IsRunning) { if (life.Elapsed.TotalSeconds > 4) NoFilm(); return; }
            double t = Time; bool ready = done >= total;
            double goal = Math.Min(SS(BarA, BarB, t) * .45 + Cl((t - BarA) / (BarB - BarA)) * .55, (double)done / total); if (!ready) goal = Math.Min(goal, .99);
            shown = Math.Max(shown, goal); ui.InvalidateVisual();
            if (!leaving && ((ready && (t > BarB + .38 || skip)) || t > Limit)) Leave();
        }
        void Leave()
        {
            leaving = true; IsHitTestVisible = false; var ez = new CubicEase { EasingMode = EasingMode.EaseInOut };
            DoubleAnimation A(double to, int ms) => new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ez };
            ui.BeginAnimation(OpacityProperty, A(0, 260)); zoom.BeginAnimation(ScaleTransform.ScaleXProperty, A(1.16, 520)); zoom.BeginAnimation(ScaleTransform.ScaleYProperty, A(1.16, 520));
            var a = A(0, 520); a.Completed += (o, e) => { CompositionTarget.Rendering -= Tick; film.Close(); (Parent as Panel)?.Children.Remove(this); }; BeginAnimation(OpacityProperty, a);
            Finished?.Invoke();
        }

        static double Cl(double x) => x < 0 ? 0 : x > 1 ? 1 : x;
        static double SS(double a, double b, double x) { x = Cl((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static double Out(double x) { x = Cl(x); return x >= 1 ? 1 : 1 - Math.Pow(2, -10 * x); }
        static Color Mix(Color a, Color b, double k) => Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k));
        static Color Al(Color c, double a) => Color.FromArgb((byte)(255 * Cl(a)), c.R, c.G, c.B);
        static SolidColorBrush Br(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

        class Overlay : FrameworkElement
        {
            static readonly Color Green = Color.FromRgb(0, 255, 163), Cyan = Color.FromRgb(0, 194, 255), White = Colors.White, Soft = Color.FromRgb(213, 222, 255);
            static readonly System.Windows.Media.Typeface head = new System.Windows.Media.Typeface(new FontFamily(new Uri("pack://application:,,,/assets/fonts/"), "./#MOB Display"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal); ImageSource logo;
            const int Seg = 24; readonly Intro I; readonly string[] msg = { "Inicjalizacja systemów…", "Przygotowywanie środowiska…", "Ładowanie zasobów…", "Synchronizacja danych…", "Już prawie gotowe…", "Gotowe" };
            int cur = -1, prev = -1; double curT, last; readonly Random rnd = new Random(5); readonly double[][] sp = new double[26][];
            public Overlay(Intro i) { I = i; for (int k = 0; k < sp.Length; k++) sp[k] = new double[6]; }
            FormattedText T(string s, double z, FontWeight w, Color c)
            {
                var f = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, w == FontWeights.Bold ? head : new System.Windows.Media.Typeface(new FontFamily("Segoe UI Variable Display, Segoe UI"), FontStyles.Normal, w, FontStretches.Normal), z, Br(c), VisualTreeHelper.GetDpi(this).PixelsPerDip);
                return f;
            }
            /// <summary>Poświata prostokąta złożona z gradientów, więc ostra i szybka w każdej skali.</summary>
            static void Glow(DrawingContext dc, Rect r, Color a, Color b, double size, double op)
            {
                for (int i = 1; i <= 9; i++)
                {
                    double g = size * i / 9.0; var br = new LinearGradientBrush(Al(a, op * .075), Al(b, op * .075), 0); br.Freeze();
                    dc.DrawRoundedRectangle(br, null, new Rect(r.X - g, r.Y - g, r.Width + 2 * g, r.Height + 2 * g), g + 2, g + 2);
                }
            }
            protected override void OnRender(DrawingContext dc)
            {
                double w = ActualWidth, h = ActualHeight, t = I.Time; if (w < 10 || !I.clock.IsRunning) return; double dt = Math.Min(.05, t - last); last = t;
                bool land = w > h * 1.15; double s = land ? Math.Min(w / 1100, h / 620) : Math.Min(w / 400, h / 760);
                if (t <= UiIn)
                {
                    double a = .45 * SS(1.1, 1.8, t) * (1 - SS(2.3, 2.6, t)); if (a <= 0) return; var f = T("Kliknij, aby pominąć", 12.5 * s, FontWeights.Normal, Al(White, a)); dc.DrawText(f, new Point((w - f.Width) / 2, h - 44 * s)); return;
                }
                double pw = land ? Math.Min(w - 80 * s, 640 * s) : Math.Min(w - 40 * s, 420 * s), ph = 100 * s, bot = h - (land ? 28 : 40) * s; var rc = new Rect((w - pw) / 2, bot - ph, pw, ph);
                var bar = new Rect(rc.X + 22 * s, rc.Y + 63 * s, pw - 44 * s, 12 * s); double breathe = .5 + .5 * Math.Sin(t * 2.6);
                if (!I.filmOk)
                {
                    // bez filmu: logo wjeżdża w świetle, więc ekran nigdy nie jest pusty
                    if (logo == null) logo = Brand.Img("logo.png", 640); double k0 = Out((t - UiIn) / .9), area = rc.Y - (land ? 100 : 120) * s, z0 = Math.Min(area * .74, w * .56), cx = w / 2, cy = area * .54, zz = (.82 + .18 * k0 + .008 * breathe);
                    var gl = new RadialGradientBrush(new GradientStopCollection { new GradientStop(Al(Mix(Green, Cyan, .6), .42 * k0), 0), new GradientStop(Al(Mix(Green, Cyan, .6), .14 * k0), .55), new GradientStop(Al(Cyan, 0), 1) }); gl.Freeze(); dc.DrawEllipse(gl, null, new Point(cx, cy), z0 * 1.15, z0 * 1.15);
                    dc.PushOpacity(k0); dc.PushTransform(new ScaleTransform(zz, zz, cx, cy)); dc.PushClip(new RectangleGeometry(new Rect(cx - z0 / 2, cy - z0 / 2, z0, z0), z0 * .2, z0 * .2)); dc.DrawImage(logo, new Rect(cx - z0 / 2, cy - z0 / 2, z0, z0)); dc.Pop(); dc.Pop(); dc.Pop();
                }
                // tytuł
                const string N = "BLIND TIMER"; double z = 40 * s, tr = z * .2, tw = -tr; foreach (char ch in N) tw += T(ch.ToString(), z, FontWeights.Bold, White).WidthIncludingTrailingWhitespace + tr;
                if (tw > w * .88) { double k = w * .88 / tw; z *= k; tr *= k; tw *= k; }
                double x0 = (w - tw) / 2, x = x0, top = rc.Y - (land ? 92 : 112) * s, sheen = -tw * .4 + tw * 1.8 * SS(3.9, 5.1, t), inn = Out((t - UiIn) / .8);
                var rg = new RadialGradientBrush(Al(Mix(Green, Cyan, .5), .26 * inn * (.7 + .3 * breathe)), Al(Cyan, 0)); rg.Freeze(); dc.DrawEllipse(rg, null, new Point(w / 2, top + z * .68), tw * .72, z * 1.5);
                for (int i = 0; i < N.Length; i++)
                {
                    double k = Out((t - UiIn - i * .035) / .7), d = Math.Abs(x - x0 - sheen) / (tw * .16); var c = Al(Mix(White, Mix(Green, Cyan, i / 10.0), .22 + .6 * Cl(1 - d)), k);
                    var f = T(N[i].ToString(), z, FontWeights.Bold, c); double cw = f.WidthIncludingTrailingWhitespace;
                    dc.PushTransform(new TranslateTransform(x + cw / 2, top + (1 - k) * 34 * s)); dc.PushTransform(new ScaleTransform(1.5 - .5 * k, 1.5 - .5 * k)); dc.DrawText(f, new Point(-cw / 2, 0)); dc.Pop(); dc.Pop(); x += cw + tr;
                }
                var by = T("by BenioYouTube", 13.5 * s, FontWeights.Bold, Al(Color.FromRgb(142, 154, 255), Out((t - UiIn - .35) / .7))); dc.DrawText(by, new Point((w - by.Width) / 2, top + z * 1.36));
                // szklany panel
                double pk = Out((t - UiIn - .15) / .8), r = 22 * s; dc.PushTransform(new TranslateTransform(0, (1 - pk) * 46 * s)); dc.PushOpacity(pk);
                dc.DrawRoundedRectangle(new LinearGradientBrush(Color.FromArgb(158, 27, 42, 82), Color.FromArgb(184, 10, 16, 34), 90), null, rc, r, r);
                dc.DrawRoundedRectangle(new LinearGradientBrush(new GradientStopCollection { new GradientStop(Al(White, .13), 0), new GradientStop(Al(White, .02), .45), new GradientStop(Al(White, 0), .6) }, 35), null, rc, r, r);
                dc.DrawRoundedRectangle(null, new Pen(new LinearGradientBrush(new GradientStopCollection { new GradientStop(Al(White, .4), 0), new GradientStop(Al(Green, .2 + .3 * breathe), .3), new GradientStop(Al(Cyan, .5), .75), new GradientStop(Al(White, .1), 1) }, 20), 1.2 * s), rc, r, r);
                // komunikat i procenty
                double shown = I.shown; int m = shown >= 1 ? 5 : Math.Min(4, (int)(shown * 5)); if (m != cur) { prev = cur; cur = m; curT = t; }
                double q = Out((t - curT) / .5), ty = rc.Y + 24 * s; dc.PushClip(new RectangleGeometry(new Rect(rc.X, rc.Y + 16 * s, rc.Width, 40 * s)));
                if (prev >= 0 && q < 1) dc.DrawText(T(msg[prev], 15.5 * s, FontWeights.Medium, Al(Soft, 1 - q)), new Point(bar.X, ty - q * 24 * s));
                dc.DrawText(T(msg[cur], 15.5 * s, FontWeights.Medium, Al(cur == 5 ? Green : Soft, q)), new Point(bar.X, ty + (1 - q) * 24 * s)); dc.Pop();
                var pc = T((int)(shown * 100 + 1e-6) + "%", 27 * s, FontWeights.Bold, White); dc.DrawText(pc, new Point(bar.Right - pc.Width, rc.Y + 13 * s));
                // pasek z bloków
                double gap = 2.6 * s, sw = (bar.Width - gap * (Seg - 1)) / Seg, head = bar.X + bar.Width * shown, fl = shown >= 1 ? 1 - SS(BarB, BarB + .5, t) : 0;
                if (shown > .004) Glow(dc, new Rect(bar.X, bar.Y, Math.Max(1, head - bar.X), bar.Height), Green, Mix(Green, Cyan, shown), 15 * s, .75 + .25 * breathe + .5 * fl);
                for (int i = 0; i < Seg; i++)
                {
                    double l = bar.X + i * (sw + gap), k = Cl(shown * Seg - i); dc.DrawRoundedRectangle(Br(Color.FromArgb(34, 159, 182, 255)), null, new Rect(l, bar.Y, sw, bar.Height), 2 * s, 2 * s); if (k <= 0) continue;
                    double sh = Cl(1 - Math.Abs(((t * .9) % 1.5) * Seg - i) / 3), gy = .35 * (1 - k) * bar.Height * .5; var c = Mix(Mix(Green, Cyan, i / (Seg - 1.0)), White, Math.Max(.55 * sh, Math.Max(fl, .5 * (1 - k))));
                    dc.DrawRoundedRectangle(Br(c), null, new Rect(l, bar.Y - gy, sw * k, bar.Height + 2 * gy), 2 * s, 2 * s); if (sw * k > 3 * s) dc.DrawRectangle(Br(Al(White, .3)), null, new Rect(l + 1.5 * s, bar.Y - gy + 1.5 * s, sw * k - 3 * s, 1.9 * s));
                }
                if (shown > .01 && shown < 1) { var hb = new RadialGradientBrush(Al(White, .95), Al(Cyan, 0)); hb.Freeze(); dc.DrawEllipse(hb, null, new Point(head, bar.Y + bar.Height / 2), 17 * s, 17 * s); }
                foreach (var a in sp)
                {
                    if (a[5] <= 0) { if (shown > .01 && shown < 1 && rnd.NextDouble() < .3) { a[0] = head; a[1] = bar.Y + bar.Height / 2; a[2] = (-10 - 60 * rnd.NextDouble()) * s; a[3] = (rnd.NextDouble() - .5) * 80 * s; a[4] = (1 + 1.6 * rnd.NextDouble()) * s; a[5] = .3 + .5 * rnd.NextDouble(); } continue; }
                    a[5] -= dt; a[0] += a[2] * dt; a[1] += a[3] * dt; dc.DrawRectangle(Br(Al(Mix(Green, White, .4), a[5] * 1.8)), null, new Rect(a[0] - a[4], a[1] - a[4], a[4] * 2, a[4] * 2));
                }
                dc.Pop(); dc.Pop();
            }
        }
    }
}
