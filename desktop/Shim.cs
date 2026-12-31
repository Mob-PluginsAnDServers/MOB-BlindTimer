using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using WM = System.Windows.Media;

// Cienka warstwa rysowania o nazwach takich jak w wersji na telefon. Pod spodem jest silnik wektorowy WPF, więc obraz jest ostry w każdej skali.
namespace Mob.BlindTimer
{
    public static class SystemClock { static readonly System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); public static long uptimeMillis() => w.ElapsedMilliseconds + 20000; }

    public class PathInterpolator
    {
        readonly double a, b, c, d; public PathInterpolator(float x1, float y1, float x2, float y2) { a = x1; b = y1; c = x2; d = y2; }
        static double Bz(double p, double q, double t) => 3 * p * t * (1 - t) * (1 - t) + 3 * q * t * t * (1 - t) + t * t * t;
        public float getInterpolation(float x) { if (x <= 0) return 0; if (x >= 1) return 1; double l = 0, h = 1; for (int i = 0; i < 22; i++) { double m = (l + h) / 2; if (Bz(a, c, m) < x) l = m; else h = m; } return (float)Bz(b, d, (l + h) / 2); }
    }

    public class RectF
    {
        public float left, top, right, bottom;
        public RectF() { } public RectF(float l, float t, float r, float b) { set(l, t, r, b); }
        public void set(float l, float t, float r, float b) { left = l; top = t; right = r; bottom = b; }
        public float width() => right - left; public float height() => bottom - top; public float centerX() => (left + right) / 2; public float centerY() => (top + bottom) / 2;
        public Rect R => new Rect(left, top, Math.Max(0, right - left), Math.Max(0, bottom - top));
    }

    public class Typeface
    {
        public readonly WM.GlyphTypeface g; readonly Dictionary<char, ushort> cache = new Dictionary<char, ushort>();
        public Typeface(string n) { g = new WM.GlyphTypeface(new Uri("pack://application:,,,/assets/fonts/" + n + ".ttf")); }
        public ushort G(char c) { if (!cache.TryGetValue(c, out var i)) { if (!g.CharacterToGlyphMap.TryGetValue(c, out i)) g.CharacterToGlyphMap.TryGetValue('?', out i); cache[c] = i; } return i; }
        public double W(char c) => g.AdvanceWidths[G(c)];
    }

    public abstract class Shader
    {
        public enum TileMode { CLAMP }
        public abstract WM.Brush Make(double a);
        protected static WM.GradientStopCollection Stops(int[] c, float[] p) { var s = new WM.GradientStopCollection(c.Length); for (int i = 0; i < c.Length; i++) s.Add(new WM.GradientStop(Ui.wc(c[i]), p == null ? i / (double)(c.Length - 1) : p[i])); return s; }
    }
    public class LinearGradient : Shader
    {
        readonly double x0, y0, x1, y1; readonly int[] c; readonly float[] p;
        public LinearGradient(float a, float b, float d, float e, int c0, int c1, TileMode m) : this(a, b, d, e, new[] { c0, c1 }, null, m) { }
        public LinearGradient(float a, float b, float d, float e, int[] col, float[] pos, TileMode m) { x0 = a; y0 = b; x1 = d; y1 = e; c = col; p = pos; }
        public override WM.Brush Make(double a) { var b = new WM.LinearGradientBrush(Stops(c, p), new Point(x0, y0), new Point(x1, y1)) { MappingMode = WM.BrushMappingMode.Absolute, Opacity = a }; b.Freeze(); return b; }
    }
    public class RadialGradient : Shader
    {
        readonly double x, y, r; readonly int[] c; readonly float[] p;
        public RadialGradient(float a, float b, float rr, int c0, int c1, TileMode m) : this(a, b, rr, new[] { c0, c1 }, null, m) { }
        public RadialGradient(float a, float b, float rr, int[] col, float[] pos, TileMode m) { x = a; y = b; r = Math.Max(.01, rr); c = col; p = pos; }
        public override WM.Brush Make(double a) { var b = new WM.RadialGradientBrush(Stops(c, p)) { MappingMode = WM.BrushMappingMode.Absolute, Center = new Point(x, y), GradientOrigin = new Point(x, y), RadiusX = r, RadiusY = r, Opacity = a }; b.Freeze(); return b; }
    }

    public class Paint
    {
        public enum Style { FILL, STROKE, FILL_AND_STROKE } public enum Align { LEFT, CENTER, RIGHT } public enum Cap { BUTT, ROUND }
        public int color = -16777216; public Shader sh; public Style st; public Cap cap; public float sw = 1, size = 12, ls; public Align al; public Typeface tf;
        public void setColor(int c) => color = c; public void setShader(Shader s) => sh = s; public void setStyle(Style s) => st = s; public void setStrokeWidth(float w) => sw = w; public void setStrokeCap(Cap c) => cap = c;
        public void setAlpha(int a) => color = (color & 0xFFFFFF) | (Math.Max(0, Math.Min(255, a)) << 24); public void setTextSize(float s) => size = s; public float getTextSize() => size; public void setTextAlign(Align a) => al = a; public void setLetterSpacing(float v) => ls = v; public void setTypeface(Typeface t) => tf = t;
        public float measureText(string s) { double w = 0; foreach (char c in s) w += tf.W(c) + ls; return (float)(w * size); }
        static readonly Dictionary<int, WM.SolidColorBrush> solid = new Dictionary<int, WM.SolidColorBrush>();
        public static WM.Brush Solid(int c) { if (solid.TryGetValue(c, out var b)) return b; if (solid.Count > 4000) solid.Clear(); b = new WM.SolidColorBrush(Ui.wc(c)); b.Freeze(); return solid[c] = b; }
        public WM.Brush B() => sh != null ? sh.Make((uint)color >> 24 == 255 ? 1 : ((uint)color >> 24) / 255.0) : Solid(color);
        public WM.Pen P() { var k = cap == Cap.ROUND ? WM.PenLineCap.Round : WM.PenLineCap.Flat; var p = new WM.Pen(B(), sw) { StartLineCap = k, EndLineCap = k, LineJoin = WM.PenLineJoin.Round }; p.Freeze(); return p; }
        public WM.Brush F => st == Style.STROKE ? null : B(); public WM.Pen S => st == Style.FILL ? null : P();
    }

    public class Path
    {
        public enum Direction { CW }
        struct Op { public byte k; public bool cw; public Point a, b, c; public Size z; }
        readonly List<Op> f = new List<Op>(); Point first, last; bool open; WM.Geometry geo;
        public void reset() { f.Clear(); open = false; geo = null; }
        public void moveTo(float x, float y) { geo = null; first = last = new Point(x, y); open = true; f.Add(new Op { k = 0, a = last }); }
        void Need() { geo = null; if (!open) moveTo((float)last.X, (float)last.Y); }
        public void lineTo(float x, float y) { Need(); last = new Point(x, y); f.Add(new Op { k = 1, a = last }); }
        public void cubicTo(float a, float b, float c, float d, float x, float y) { Need(); last = new Point(x, y); f.Add(new Op { k = 2, a = new Point(a, b), b = new Point(c, d), c = last }); }
        void Arc(double x, double y, double rx, double ry, bool cw = true) { Need(); last = new Point(x, y); f.Add(new Op { k = 3, a = last, z = new Size(Math.Max(0, rx), Math.Max(0, ry)), cw = cw }); }
        public void close() { if (open) { f.Add(new Op { k = 4 }); last = first; open = false; } geo = null; }
        public void addRect(float l, float t, float r, float b, Direction d) { moveTo(l, t); lineTo(r, t); lineTo(r, b); lineTo(l, b); close(); }
        public void addCircle(float x, float y, float r, Direction d) { moveTo(x + r, y); Arc(x - r, y, r, r); Arc(x + r, y, r, r); close(); }
        public void addOval(float l, float t, float r, float b, Direction d) { float y = (t + b) / 2; double rx = (r - l) / 2, ry = (b - t) / 2; moveTo(r, y); Arc(l, y, rx, ry); Arc(r, y, rx, ry); close(); }
        public void addRoundRect(RectF q, float a, float b, Direction d) => addRoundRect(q.left, q.top, q.right, q.bottom, a, b, d);
        public void addRoundRect(float l, float t, float r, float b, float rx, float ry, Direction d) { rx = Math.Min(rx, (r - l) / 2); ry = Math.Min(ry, (b - t) / 2); moveTo(l + rx, t); lineTo(r - rx, t); Arc(r, t + ry, rx, ry); lineTo(r, b - ry); Arc(r - rx, b, rx, ry); lineTo(l + rx, b); Arc(l, b - ry, rx, ry); lineTo(l, t + ry); Arc(l + rx, t, rx, ry); close(); }
        public void addArc(float l, float t, float r, float b, float a0, float sweep) { double cx = (l + r) / 2, cy = (t + b) / 2, rx = (r - l) / 2, ry = (b - t) / 2; Point P(double a) => new Point(cx + rx * Math.Cos(a * Math.PI / 180), cy + ry * Math.Sin(a * Math.PI / 180)); var p = P(a0); moveTo((float)p.X, (float)p.Y); int n = Math.Max(1, (int)Math.Ceiling(Math.Abs(sweep) / 90)); for (int i = 1; i <= n; i++) { p = P(a0 + sweep * i / n); Arc(p.X, p.Y, rx, ry, sweep > 0); } }
        public WM.Geometry G()
        {
            if (geo != null) return geo; var g = new WM.StreamGeometry { FillRule = WM.FillRule.Nonzero };
            using (var c = g.Open()) for (int i = 0; i < f.Count; i++) { var o = f[i]; switch (o.k) { case 0: bool cl = false; for (int j = i + 1; j < f.Count && f[j].k != 0; j++) if (f[j].k == 4) { cl = true; break; } c.BeginFigure(o.a, true, cl); break; case 1: c.LineTo(o.a, true, false); break; case 2: c.BezierTo(o.a, o.b, o.c, true, false); break; case 3: c.ArcTo(o.a, o.z, 0, false, o.cw ? WM.SweepDirection.Clockwise : WM.SweepDirection.Counterclockwise, true, false); break; } }
            g.Freeze(); return geo = g;
        }
    }

    public class Canvas
    {
        public readonly WM.DrawingContext dc; readonly Stack<int> marks = new Stack<int>(); int n; public static double ppd = 1;
        public Canvas(WM.DrawingContext d) { dc = d; }
        public void save() => marks.Push(n);
        public void restore() { int m = marks.Pop(); while (n > m) { dc.Pop(); n--; } }
        public void Done() { while (n > 0) { dc.Pop(); n--; } }
        void T(WM.Transform t) { t.Freeze(); dc.PushTransform(t); n++; }
        public void translate(float x, float y) { if (x != 0 || y != 0) T(new WM.TranslateTransform(x, y)); }
        public void scale(float x, float y) { if (x != 1 || y != 1) T(new WM.ScaleTransform(x, y)); }
        public void scale(float x, float y, float cx, float cy) { if (x != 1 || y != 1) T(new WM.ScaleTransform(x, y, cx, cy)); }
        public void rotate(float a) { if (a != 0) T(new WM.RotateTransform(a)); }
        public void rotate(float a, float cx, float cy) { if (a != 0) T(new WM.RotateTransform(a, cx, cy)); }
        public void skew(float x, float y) => T(new WM.MatrixTransform(1, y, x, 1, 0, 0));
        public void alpha(float a) { dc.PushOpacity(a); n++; }
        public void mask(Shader s) { dc.PushOpacityMask(s.Make(1)); n++; }
        public void clipPath(Path p) { dc.PushClip(p.G()); n++; }
        public void clipRect(RectF r) { var g = new WM.RectangleGeometry(r.R); g.Freeze(); dc.PushClip(g); n++; }
        public void drawRoundRect(RectF r, float a, float b, Paint p) => dc.DrawRoundedRectangle(p.F, p.S, r.R, a, b);
        public void drawRoundRect(float l, float t, float r, float b, float x, float y, Paint p) => dc.DrawRoundedRectangle(p.F, p.S, new Rect(l, t, Math.Max(0, r - l), Math.Max(0, b - t)), x, y);
        public void drawRect(RectF r, Paint p) => dc.DrawRectangle(p.F, p.S, r.R);
        public void drawRect(float l, float t, float r, float b, Paint p) => dc.DrawRectangle(p.F, p.S, new Rect(l, t, Math.Max(0, r - l), Math.Max(0, b - t)));
        public void drawCircle(float x, float y, float r, Paint p) { if (r > 0) dc.DrawEllipse(p.F, p.S, new Point(x, y), r, r); }
        public void drawLine(float a, float b, float c, float d, Paint p) => dc.DrawLine(p.P(), new Point(a, b), new Point(c, d));
        public void drawPath(Path q, Paint p) => dc.DrawGeometry(p.F, p.S, q.G());
        public void drawArc(RectF r, float a, float sweep, bool center, Paint p) { var q = new Path(); q.addArc(r.left, r.top, r.right, r.bottom, a, sweep); dc.DrawGeometry(null, p.P(), q.G()); }
        public void drawText(string s, float x, float y, Paint p)
        {
            if (s.Length == 0) return; if (p.al != Paint.Align.LEFT) { float w = p.measureText(s) - p.ls * p.size; x -= p.al == Paint.Align.CENTER ? w / 2 : w; }
            var gi = new ushort[s.Length]; var ad = new double[s.Length]; for (int i = 0; i < s.Length; i++) { gi[i] = p.tf.G(s[i]); ad[i] = (p.tf.W(s[i]) + p.ls) * p.size; }
            dc.DrawGlyphRun(p.B(), new WM.GlyphRun(p.tf.g, 0, false, p.size, (float)ppd, gi, new Point(x, y), ad, null, null, null, null, null, null));
        }
    }

    /// <summary>Podstawa widoków: rysowanie, animacja klatka po klatce i kliknięcia.</summary>
    public abstract class View : FrameworkElement
    {
        public float fw, fh, L, T; public Action tap;
        public float getWidth() => fw > 0 ? fw : (float)ActualWidth; public float getHeight() => fh > 0 ? fh : (float)ActualHeight;
        public abstract void onDraw(Canvas c);
        protected override void OnRender(WM.DrawingContext dc) { if (ActualWidth < 1 || ActualHeight < 1) return; var c = new Canvas(dc); onDraw(c); c.Done(); }
        public void invalidate() { if (fw == 0) InvalidateVisual(); }
        public void postInvalidateOnAnimation() { if (fw == 0) Ticker.Next(this, 0); }
        public void postInvalidateDelayed(int ms) { if (fw == 0 && !Ticker.slow) Ticker.Next(this, ms); }
        /// <summary>Gotowy obraz w pamięci karty: ruch tła nie wymusza ponownego rysowania kształtów.</summary>
        public void Cached(double k) { if (Ticker.soft) return; if (CacheMode is WM.BitmapCache b) { if (Math.Abs(b.RenderAtScale - k) > .001) b.RenderAtScale = k; } else CacheMode = new WM.BitmapCache(k); }
        protected virtual bool Inside(Point p) => p.X >= 0 && p.Y >= 0 && p.X <= ActualWidth && p.Y <= ActualHeight;
        protected override WM.HitTestResult HitTestCore(WM.PointHitTestParameters p) => Inside(p.HitPoint) ? new WM.PointHitTestResult(this, p.HitPoint) : null;
        protected virtual void Down(Point p) { } protected virtual void Up(bool inside) { }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { if (!IsEnabled) return; e.Handled = true; CaptureMouse(); Down(e.GetPosition(this)); }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (!IsMouseCaptured) return; e.Handled = true; bool i = Inside(e.GetPosition(this)); held = false; ReleaseMouseCapture(); Up(i); }
        bool held; protected override void OnLostMouseCapture(MouseEventArgs e) { if (e.LeftButton == MouseButtonState.Pressed && !held) Up(false); }
        public float hov; public bool over; protected override void OnMouseEnter(MouseEventArgs e) { over = true; invalidate(); } protected override void OnMouseLeave(MouseEventArgs e) { over = false; invalidate(); }
    }

    /// <summary>Jeden zegar dla wszystkich animacji. Gdy nic się nie rusza, nie zużywa procesora.</summary>
    public static class Ticker
    {
        static readonly Dictionary<View, long> q = new Dictionary<View, long>(); static bool on; public static readonly bool soft = WM.RenderCapability.Tier >> 16 == 0; public static bool slow = soft; static long prev; static double avg = 16; static int cnt; static readonly List<View> due = new List<View>();
        public static void Next(View v, int ms) { q[v] = SystemClock.uptimeMillis() + ms; if (!on) { on = true; prev = 0; WM.CompositionTarget.Rendering += Tick; } }
        static void Tick(object s, EventArgs e)
        {
            long now = SystemClock.uptimeMillis(); if (prev > 0) { avg += (Math.Min(400, now - prev) - avg) * .06; if (!slow && ++cnt > 150 && avg > 60) slow = true; } prev = now; due.Clear(); foreach (var k in q) if (k.Value <= now + 4) due.Add(k.Key);
            foreach (var v in due) { q.Remove(v); if (v.IsVisible) v.InvalidateVisual(); } if (q.Count == 0) { on = false; WM.CompositionTarget.Rendering -= Tick; }
        }
    }

    /// <summary>Panel z ręcznym układem, tak jak na telefonie.</summary>
    public abstract class Group : System.Windows.Controls.Panel
    {
        protected abstract void onLayout(int W, int H);
        protected override Size MeasureOverride(Size a) { foreach (UIElement c in InternalChildren) c.Measure(a); return new Size(double.IsInfinity(a.Width) ? 0 : a.Width, double.IsInfinity(a.Height) ? 0 : a.Height); }
        protected override Size ArrangeOverride(Size s) { if (s.Width > 1 && s.Height > 1) onLayout((int)Math.Round(s.Width), (int)Math.Round(s.Height)); return s; }
        public static void put(UIElement v, float l, float t, float w, float h) { w = Math.Max(0, w); h = Math.Max(0, h); if (v is View q) { q.L = l; q.T = t; } if (v is Group g) { g.L = l; g.T = t; } if (v is FrameworkElement f) { f.Measure(new Size(w, h)); } v.Arrange(new Rect(l, t, w, h)); }
        public float L, T;
    }

    /// <summary>Powiększa zawartość do okna bez utraty ostrości.</summary>
    public class Scaler : System.Windows.Controls.Decorator
    {
        public Func<Size, double> rule; public Action<double> scaled; public double K = 1; readonly WM.ScaleTransform t = new WM.ScaleTransform(1, 1);
        public Scaler(UIElement child, Func<Size, double> r) { rule = r; Child = child; child.RenderTransform = t; }
        protected override Size MeasureOverride(Size a) { K = Math.Max(.2, rule(a)); t.ScaleX = t.ScaleY = K; scaled?.Invoke(K); Child.Measure(new Size(a.Width / K, a.Height / K)); return a; }
        protected override Size ArrangeOverride(Size s) { Child.Arrange(new Rect(0, 0, s.Width / K, s.Height / K)); return s; }
    }
}
