using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Mob.BlindTimer
{
    /// <summary>Tekst z odstępami między literami (WPF nie ma letter-spacing).</summary>
    public class TrackedText : FrameworkElement
    {
        static DependencyProperty P<T>(string n, T d) => DependencyProperty.Register(n, typeof(T), typeof(TrackedText),
            new FrameworkPropertyMetadata(d, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty TextProperty = P("Text", ""), SizeProperty = P("Size", 16.0),
            TrackingProperty = P("Tracking", 0.0), ColorProperty = P("Color", Colors.White);
        public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
        public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
        public double Tracking { get => (double)GetValue(TrackingProperty); set => SetValue(TrackingProperty, value); }
        public Color Color { get => (Color)GetValue(ColorProperty); set => SetValue(ColorProperty, value); }

        IEnumerable<FormattedText> Glyphs() => Text.Select(c => new FormattedText(c.ToString(), CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface((FontFamily)GetValue(System.Windows.Documents.TextElement.FontFamilyProperty), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
            Size, new SolidColorBrush(Color), VisualTreeHelper.GetDpi(this).PixelsPerDip));
        protected override Size MeasureOverride(Size a)
        {
            double w = 0, h = 0;
            foreach (var g in Glyphs()) { w += g.WidthIncludingTrailingWhitespace + Tracking; h = Math.Max(h, g.Height); }
            return new Size(Math.Max(0, w - Tracking), h);
        }
        protected override void OnRender(DrawingContext dc)
        {
            double x = 0;
            foreach (var g in Glyphs()) { dc.DrawText(g, new Point(x, 0)); x += g.WidthIncludingTrailingWhitespace + Tracking; }
        }
    }

    /// <summary>Rysuje wzór matematyczny jako wektor (składnia podobna do TeX-a), idealnie ostry w każdym rozmiarze.</summary>
    public class MathView : FrameworkElement
    {
        Box box; Brush brush = Brushes.White;
        public double Em = 30;          // rozmiar docelowy; zmniejszany, gdy wzór się nie mieści
        public double Shift;            // przesunięcie "glitch", ułamek szerokości

        public void Show(string tex, Color c, double em, double shift)
        {
            box = new Tex(tex).Parse(); brush = new SolidColorBrush(c); brush.Freeze(); Em = em; Shift = shift;
            InvalidateVisual();
        }
        protected override Size MeasureOverride(Size a) => new Size(0, 0);
        protected override void OnRender(DrawingContext dc)
        {
            if (box == null || ActualWidth < 1) return;
            var g = new GeometryGroup { FillRule = FillRule.Nonzero };
            foreach (var x in box.Parts) g.Children.Add(x);
            var b = g.Bounds; if (b.IsEmpty) return;
            double k = Math.Min(Em, Math.Min(ActualWidth * 0.88 / b.Width, ActualHeight * 0.8 / b.Height));
            var m = Matrix.Identity;
            m.Translate(-(b.X + b.Width / 2), -(b.Y + b.Height / 2)); m.Scale(k, k);
            m.Translate(ActualWidth * (0.5 + Shift), ActualHeight / 2);
            dc.PushTransform(new MatrixTransform(m)); dc.DrawGeometry(brush, null, g); dc.Pop();
        }

        class Box
        {
            public double W, A, D; public List<Geometry> Parts = new List<Geometry>();
            public void Add(Box o, double x, double y, double s = 1)
            {
                foreach (var g in o.Parts)
                {
                    var c = g.CloneCurrentValue(); var m = c.Transform.Value;
                    m.Scale(s, s); m.Translate(x, y); c.Transform = new MatrixTransform(m); Parts.Add(c);
                }
                W = Math.Max(W, x + o.W * s); A = Math.Max(A, o.A * s - y); D = Math.Max(D, o.D * s + y);
            }
            public void Next(Box o) => Add(o, W, 0);
            public void Rule(double x, double y, double w, double h) => Parts.Add(new RectangleGeometry(new Rect(x, y, w, h)));
        }

        class Tex
        {
            static readonly Uri Pack = new Uri("pack://application:,,,/");
            static Typeface F(string n, bool it = false) => new Typeface(new FontFamily(Pack, "./assets/fonts/#" + n), it ? FontStyles.Italic : FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
            static readonly Typeface Main = F("KaTeX_Main"), Ital = F("KaTeX_Math", true), Big = F("KaTeX_Size2");
            static readonly Dictionary<string, (string t, Typeface f)> Sym = new Dictionary<string, (string, Typeface)>
            {
                ["pi"] = ("π", Ital), ["theta"] = ("θ", Ital), ["vartheta"] = ("ϑ", Ital), ["delta"] = ("δ", Ital), ["partial"] = ("∂", Main),
                ["Pi"] = ("Π", Main), ["Sigma"] = ("Σ", Main), ["infty"] = ("∞", Main), ["dots"] = ("…", Main), ["approx"] = ("≈", Main),
            };
            readonly string s; int i;
            public Tex(string src) { s = src; }

            static Box Glyph(string t, Typeface f, double size = 1)
            {
                var ft = new FormattedText(t, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, f, 100, Brushes.White, 1);
                var g = ft.BuildGeometry(new Point(0, -ft.Baseline)); var ink = g.Bounds;
                var b = new Box { W = ft.WidthIncludingTrailingWhitespace / 100 * size };
                if (!ink.IsEmpty)
                {
                    b.A = -ink.Top / 100 * size; b.D = ink.Bottom / 100 * size;
                    g = g.Clone(); g.Transform = new ScaleTransform(size / 100, size / 100); b.Parts.Add(g);
                }
                return b;
            }
            static Box Gap(double w) => new Box { W = w };

            public Box Parse()
            {
                var lines = s.Split('\n'); if (lines.Length == 1) return Row(false);
                var bs = lines.Select(l => new Tex(l).Row(false)).ToList(); double w = bs.Max(b => b.W), y = 0; var r = new Box();
                foreach (var b in bs) { y += b.A; r.Add(b, (w - b.W) / 2, y); y += b.D + 0.75; }
                return r;
            }
            string Word() { int a = i; while (i < s.Length && char.IsLetter(s[i])) i++; return s.Substring(a, i - a); }
            string Raw() { int a = ++i; while (s[i] != '}') i++; return s.Substring(a, i++ - a); }
            Box Arg() { if (s[i] == '{') { i++; return Row(true); } return Atom(out _); }

            Box Row(bool grp)
            {
                var r = new Box();
                while (i < s.Length)
                {
                    if (grp && s[i] == '}') { i++; break; }
                    if (s[i] == ' ') { i++; continue; }
                    var a = Atom(out bool limits); Box up = null, dn = null;
                    while (i < s.Length && (s[i] == '^' || s[i] == '_')) { bool u = s[i++] == '^'; if (u) up = Arg(); else dn = Arg(); }
                    const double k = 0.7;
                    if (limits)
                    {
                        double w = Math.Max(a.W, Math.Max(up?.W ?? 0, dn?.W ?? 0) * k); var b = new Box();
                        b.Add(a, (w - a.W) / 2, 0);
                        if (up != null) b.Add(up, (w - up.W * k) / 2, -a.A - 0.12 - up.D * k, k);
                        if (dn != null) b.Add(dn, (w - dn.W * k) / 2, a.D + 0.12 + dn.A * k, k);
                        b.W += 0.17; r.Next(b); continue;
                    }
                    double x = r.W + a.W; r.Next(a); double end = r.W;
                    bool integral = a.A > 1.2;
                    if (dn != null) { r.Add(dn, integral ? x - 0.42 : x, integral ? a.D - 0.05 : Math.Max(0.17, a.D > 0.5 ? a.D - 0.1 : 0.17), k); end = r.W; }
                    if (up != null) r.Add(up, x + 0.03, integral ? -a.A + up.A * k * 0.75 : -Math.Max(0.41, a.A - 0.32), k);
                    if (up != null || dn != null) r.W += integral ? 0.17 : 0.05;
                }
                return r;
            }
            static Box Op(Box g) { var b = new Box { W = 0.25 }; b.Next(g); b.W += 0.25; return b; }

            Box Atom(out bool limits)
            {
                limits = false; char c = s[i];
                if (c == '\\')
                {
                    i++;
                    if (!char.IsLetter(s[i])) { i++; return Gap(0.2); }
                    string w = Word();
                    switch (w)
                    {
                        case "text": return Glyph(Raw(), Main);
                        case "sin": case "cos": case "tan": case "Re":
                            { var b = Glyph(w, Main); if (i < s.Length && s[i] == ' ') { int j = i; while (j < s.Length && s[j] == ' ') j++; if (j < s.Length && s[j] != '(') b.W += 0.17; } return b; }
                        case "int": { var g = Glyph("∫", Big); return Center(g); }
                        case "sum": { limits = true; return Center(Glyph("∑", Big)); }
                        case "frac":
                            {
                                var n = Arg(); var d = Arg(); double fw = Math.Max(n.W, d.W) + 0.12; var b = new Box();
                                b.Add(n, 0.06 + (fw - n.W) / 2, -0.25 - 0.16 - n.D); b.Add(d, 0.06 + (fw - d.W) / 2, -0.25 + 0.2 + d.A);
                                b.Rule(0.06, -0.27, fw, 0.045); b.W = fw + 0.12; return b;
                            }
                        case "sqrt":
                            {
                                var a = Arg(); var g = Glyph("√", Main); double h = a.A + a.D + 0.2, k = Math.Max(1, h / (g.A + g.D)); var b = new Box();
                                double y = a.D + 0.06 - g.D * k; b.Add(g, 0, y, k); double top = y - g.A * k;
                                b.Rule(g.W * k - 0.03, top, a.W + 0.1, 0.045); b.Add(a, g.W * k + 0.03, 0); return b;
                            }
                        default: { var y = Sym[w]; var g = Glyph(y.t, y.f); return w == "approx" ? Op(g) : g; }
                    }
                }
                if (c == '{') { i++; return Row(true); }
                i++;
                if (c == '-') { bool unary = Unary(); var g = Glyph("−", Main); return unary ? g : Op(g); }
                if (c == '+') return Op(Glyph("+", Main));
                if (c == '=') { var g = Glyph("=", Main); var b = new Box { W = 0.28 }; b.Next(g); b.W += 0.28; return b; }
                return Glyph(c.ToString(), char.IsLetter(c) ? Ital : Main);
            }
            bool Unary() { int j = i - 2; while (j >= 0 && s[j] == ' ') j--; return j < 0 || s[j] == '{' || s[j] == '(' || s[j] == '='; }
            static Box Center(Box g) { double y = -0.25 - (g.D - g.A) / 2; var b = new Box(); b.Add(g, 0, y); return b; }
        }
    }
}
