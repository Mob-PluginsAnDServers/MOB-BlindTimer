using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Mob.BlindTimer
{
    public class Config
    {
        public bool Edit, Safe, Anim = true, Full = true;
        public long Target = 1000, Tol = 10;
        public string Bind = "K:Space", Reset = "K:R", Bind2 = "K:Return", Song = "", History = "";
        public bool Led = true, DuelLed = true, Big = true, Rec, Click = true; public int Color; public readonly Dictionary<long, long> Best = new Dictionary<long, long>();
        public double W, H, X = double.NaN, Y = double.NaN; public bool Max;
        public static string Dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MOB-BlindTimer");
        static string FilePath => System.IO.Path.Combine(Dir, "ustawienia.txt");

        public static Config Load()
        {
            var c = new Config();
            try
            {
                foreach (var l in File.ReadAllLines(FilePath))
                {
                    int p = l.IndexOf('='); if (p < 0) continue; string k = l.Substring(0, p), v = l.Substring(p + 1);
                    double D() => double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : double.NaN;
                    switch (k)
                    {
                        case "edit": c.Edit = v == "1"; break; case "safe": c.Safe = v == "1"; break;
                        case "anim": c.Anim = v == "1"; break; case "full": c.Full = v == "1"; break;
                        case "target": if (long.TryParse(v, out var t) && t > 0) c.Target = t; break;
                        case "tol": if (long.TryParse(v, out var o)) c.Tol = Math.Max(0, Math.Min(1000, o)); break;
                        case "bind": c.Bind = v; break; case "reset": c.Reset = v; break; case "song": c.Song = v; break;
                        case "led": c.Led = v == "1"; break; case "duelled": c.DuelLed = v == "1"; break; case "big": c.Big = v == "1"; break; case "rec": c.Rec = v == "1"; break; case "click": c.Click = v == "1"; break; case "bind2": c.Bind2 = v; break;
                        case "color": if (int.TryParse(v, out var q)) c.Color = Math.Max(0, Math.Min(4, q)); break; case "history": c.History = v; break;
                        case "best": var z = v.Split(':'); if (z.Length == 2 && long.TryParse(z[0], out var b1) && long.TryParse(z[1], out var b2)) c.Best[b1] = b2; break;
                        case "w": c.W = D(); break; case "h": c.H = D(); break; case "x": c.X = D(); break; case "y": c.Y = D(); break;
                        case "max": c.Max = v == "1"; break;
                    }
                }
            }
            catch { }
            return c;
        }
        public void Save()
        {
            string B(bool b) => b ? "1" : "0"; string N(double d) => d.ToString("R", CultureInfo.InvariantCulture);
            try
            {
                Directory.CreateDirectory(Dir);
                var all = new List<string> { "edit=" + B(Edit), "safe=" + B(Safe), "anim=" + B(Anim), "full=" + B(Full),
                    "target=" + Target, "tol=" + Tol, "bind=" + Bind, "reset=" + Reset, "song=" + Song, "w=" + N(W), "h=" + N(H), "x=" + N(X), "y=" + N(Y), "max=" + B(Max),
                    "led=" + B(Led), "duelled=" + B(DuelLed), "big=" + B(Big), "rec=" + B(Rec), "click=" + B(Click), "bind2=" + Bind2, "color=" + Color, "history=" + History };
                foreach (var b in Best) all.Add("best=" + b.Key + ":" + b.Value); File.WriteAllLines(FilePath, all);
            }
            catch { }
        }
    }

    public enum State { Zero, Running, Stopped }
    public enum Act { None, Start, Stop, Resume }

    /// <summary>Logika timera, taka sama jak w wersji v8_2 na telefon.</summary>
    public class Core
    {
        readonly Config c; public State State; public long Elapsed; public long t0; public bool Resumed, NewBest;
        public Core(Config cfg) { c = cfg; }
        public static long TruncDiff(long a, long b) => (a / 10 - b / 10) * 10;
        public bool Over => c.Safe && Elapsed / 10 > c.Target / 10;
        public bool Hit => c.Edit && !Over && Math.Abs(TruncDiff(Elapsed, c.Target)) <= c.Tol;
        public Act Press(long now)
        {
            switch (State)
            {
                case State.Zero: Resumed = NewBest = false; t0 = now; State = State.Running; return Act.Start;
                case State.Running: Elapsed = now - t0; State = State.Stopped; Record(); return Act.Stop;
                default: if (Over) return Act.None; Resumed = true; NewBest = false; t0 = now - Elapsed; State = State.Running; return Act.Resume;
            }
        }
        public string[] History => c.History.Length == 0 ? new string[0] : c.History.Split(';');
        public long? Best(long t) => c.Best.TryGetValue(t, out var b) ? b : (long?)null;
        /// <summary>Zapis próby. W safe mode nic, bo lista zdradzałaby ukryty czas. Po DALEJ też nie, bo to już nie jest czysta próba.</summary>
        void Record()
        {
            NewBest = false; if (c.Safe || Resumed) return; long t = c.Edit ? c.Target : 0; var l = new List<string>(History); l.Insert(0, t + ":" + Elapsed / 10 * 10); if (l.Count > 10) l.RemoveRange(10, l.Count - 10); c.History = string.Join(";", l);
            if (c.Edit) { long d = TruncDiff(Elapsed, t); var was = Best(t); if (Math.Abs(d) <= 1000 && (was == null || Math.Abs(d) < Math.Abs(was.Value))) { c.Best[t] = d; NewBest = was != null; } }
        }
        public void Clear() { c.History = ""; c.Best.Clear(); c.Save(); }
        public void Reset() { State = State.Zero; Elapsed = 0; }
        public static string Format(long ms)
        {
            long cs = ms / 10, s = cs / 100, m = s / 60; cs %= 100;
            return m > 0 ? $"{m}:{s % 60:00}.{cs:00}" : $"{s}.{cs:00} s";
        }
        /// <summary>Czas jak na wyświetlaczu LED: minuty, sekundy, setne.</summary>
        public static string Led(long ms) { long cs = ms / 10, s = cs / 100; return $"{s / 60 % 100:00}:{s % 60:00}:{cs % 100:00}"; }
        public static string Clock(long ms) => Format(ms).Replace(" s", "");
        public static string Signed(long d) => (d > 0 ? "+" : d < 0 ? "−" : "") + Math.Abs(d) + " ms";
        public static string Sec(long ms) => $"{ms / 1000}.{ms % 1000 / 10:00} s";
    }

    public class Frame { public string Tex, Bg, Fg; public double Size; public int Ms; public bool Glitch; }
    public static class Frames
    {
        public static readonly List<Frame> All = Build();
        static List<Frame> Build()
        {
            var l = new List<Frame>();
            void F(string t, string bg, string fg, double z, int ms, int n = 1, bool g = false) { for (int i = 0; i < n; i++) l.Add(new Frame { Tex = t, Bg = bg, Fg = fg, Size = z, Ms = ms, Glitch = g }); }
            const string W = "#FAFAFA", D = "#111111", K = "#000000", L = "#FFFFFF", P = "#FFB3C1", Y = "#F4D35E", R = "#FF6B6B";
            const string euler = "\\text{Euler's formula}\n \ne^{j\\theta} = \\cos \\theta + j \\, \\sin \\theta";
            const string taylor = "\\text{Taylor Series for sin(x)}\n \n\\sin(x) = \\sum_{n=0}^{\\infty} \\frac{(-1)^n x^{2n+1}}{(2n+1)!}";
            const string t3 = "\\sin(x) \\approx x - \\frac{x^3}{3!}", t5 = t3 + " + \\frac{x^5}{5!}", re = "\\Re(e^{j\\theta}) = \\cos \\theta";
            F("\\text{sech} \\, x \\, d x = \\pi", W, D, 30, 360); F("\\int \\frac{d x}{\\sqrt{1-x^2}} = \\pi", W, D, 30, 360); F("A = \\pi r^2", W, D, 34, 320);
            F("\\Pi", K, L, 110, 220); F("\\pi", K, L, 110, 220); F("\\Pi", K, L, 110, 220);
            F("\\int_0^{\\pi/2} \\cos^n \\, x \\, d x", W, D, 28, 400); F("\\int_0^{\\infty} x^2 e^{-a x^2} \\, d x", W, D, 28, 360);
            F("\\int", K, L, 120, 240, 3);
            F("\\delta(x) = \\dots", W, D, 34, 330); F("\\int \\delta(x) \\, d x = 1", W, D, 32, 360);
            F("\\partial", K, L, 110, 240); F("\\delta", K, L, 110, 240);
            F("\\sin^2 \\, \\theta + \\cos^2 \\, \\theta = 1", W, D, 30, 400); F("x_i = \\tan \\theta_i", W, D, 32, 360); F("\\sum \\theta_i \\text{ converges}", W, D, 28, 330);
            F("\\theta", K, L, 110, 240, 2); F("\\vartheta", K, L, 110, 240);
            F(euler, K, L, 24, 250, 4); F(euler, K, P, 24, 190, 3, true);
            F(taylor, K, L, 22, 760); F(taylor, K, P, 22, 210, 1, true);
            F(t3, K, Y, 30, 670); F(t5, K, Y, 28, 620); F(t5, K, P, 28, 220, 6, true);
            F("E = m c^2", K, L, 48, 290); F("F = m a", K, L, 48, 430);
            F(re, K, R, 34, 290, 3); F(re, K, P, 34, 210, 3, true); F(re, K, R, 34, 290, 2); F(re, K, R, 34, 280);
            return l;
        }
    }
}
