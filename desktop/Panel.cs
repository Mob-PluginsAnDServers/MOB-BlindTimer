using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WM = System.Windows.Media;

namespace Mob.BlindTimer
{
    /// <summary>Tekst zawijany do szerokości karty.</summary>
    public sealed class Label : View
    {
        string s = ""; readonly Paint p; readonly float gap; List<string> l = new List<string>();
        public Label(Typeface f, float z, int col, string t = "", float gap = 3) { p = Ui.text(f, z, col, Paint.Align.LEFT); this.gap = gap; s = t; IsHitTestVisible = false; }
        public string Text { get => s; set { s = value; InvalidateMeasure(); InvalidateVisual(); } } public int Color { set { p.setColor(value); InvalidateVisual(); } }
        public static List<string> Wrap(string s, Paint p, float w) { var o = new List<string>(); foreach (var par in s.Split('\n')) { string cur = ""; foreach (var x in par.Split(' ')) { string n = cur == "" ? x : cur + " " + x; if (cur != "" && p.measureText(n) > w) { o.Add(cur); cur = x; } else cur = n; } o.Add(cur); } return o; }
        float LH => p.size * 1.22f + gap;
        protected override Size MeasureOverride(Size a) { l = Wrap(s, p, (float)Math.Min(a.Width, 4000)); return new Size(0, l.Count * LH - gap); }
        public override void onDraw(Canvas c) { for (int i = 0; i < l.Count; i++) c.drawText(l[i], 0, Ui.cap(p, i * LH + p.size * .62f), p); }
    }
    public sealed class CardBox : Decorator
    {
        public readonly StackPanel body = new StackPanel(); public CardBox(string title) { Child = body; body.Margin = new Thickness(20, 18, 20, 18); Margin = new Thickness(4, 2, 4, 14); body.Children.Add(new Label(Ui.bold, 14, Ui.TXT3, title) { Margin = new Thickness(0, 0, 0, 12) }); }
        protected override void OnRender(WM.DrawingContext dc) { Ui.card(new Canvas(dc), new RectF(0, 0, (float)ActualWidth, (float)ActualHeight), Ui.R_CARD, 1, 0, 0); }
    }
    public sealed class SwitchRow : View
    {
        readonly string ic, title, desc; readonly int col; public bool on; List<string> sl = new List<string>(); long last; readonly Ui.Spring k = new Ui.Spring(0, 420, .72f), pr = new Ui.Spring(0, 700, .7f), en = new Ui.Spring(1, 140, 1); public Action changed;
        public SwitchRow(string ic, string title, string desc, int col) { this.ic = ic; this.title = title; this.desc = desc; this.col = col; Cursor = Cursors.Hand; }
        public void init(bool b) { on = b; k.set(b ? 1 : 0); invalidate(); } public void setEnabled(bool e) { IsEnabled = e; en.to = e ? 1 : 0; invalidate(); }
        static Paint DP() => Ui.text(Ui.regular, 14, Ui.TXT2, Paint.Align.LEFT);
        protected override Size MeasureOverride(Size a) { sl = Label.Wrap(desc, DP(), Math.Max(60, (float)a.Width - 126)); return new Size(0, Math.Max(60, sl.Count * 19 + 40)); }
        protected override void Down(Point p) { pr.to = 1; invalidate(); } protected override void Up(bool i) { pr.to = 0; if (i) { on = !on; k.to = on ? 1 : 0; changed?.Invoke(); } invalidate(); }
        public override void onDraw(Canvas c)
        {
            long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.Min(.05f, (now - last) / 1000f); last = now; bool m = k.step(dt) | pr.step(dt) | en.step(dt); float w = getWidth(), h = getHeight(), v = Ui.cl(k.v); var p = new Paint(); var r = new RectF(); c.save(); if (en.v < .999f) c.alpha(Ui.lerp(.35f, 1, Ui.cl(en.v)));
            float hv = Math.Max(pr.v, over && IsEnabled ? .5f : 0); if (hv > .01f) { p.setColor(Ui.al(-1, .05f * hv)); c.drawRoundRect(-8, 0, w + 8, h, 16, 16, p); }
            float y = h / 2; r.set(0, y - 21, 42, y + 21); p.setColor(-1); p.setShader(new LinearGradient(r.left, r.top, r.right, r.bottom, Ui.mix(unchecked((int)0xFF232D42), Ui.mix(col, unchecked((int)0xFF101624), .68f), v), unchecked((int)0xFF121826), Shader.TileMode.CLAMP)); c.drawRoundRect(r, 13, 13, p); Ui.edge(c, r, 13, 1, col, v); Ui.icon(c, ic, r.centerX(), y, 22, Ui.mix(Ui.TXT2, Ui.mix(col, -1, .2f), v));
            var t = Ui.text(Ui.bold, 17, Ui.TXT, Paint.Align.LEFT); float bh = sl.Count * 19 + 24, ty = y - bh / 2; c.drawText(title, 56, Ui.cap(t, ty + 9), t); var q = DP(); for (int i = 0; i < sl.Count; i++) c.drawText(sl[i], 56, Ui.cap(q, ty + 34 + i * 19), q);
            const float tw = 54, th = 32; float x = w - tw; r.set(x, y - th / 2, x + tw, y + th / 2); if (v > .02f) Ui.glow(c, r, th / 2, col, 11, .55f * v); p.setShader(new LinearGradient(x, 0, x + tw, 0, Ui.mix(unchecked((int)0xFF0A0E17), col, v), Ui.mix(unchecked((int)0xFF0A0E17), Ui.mix(col, Ui.CYAN, .55f), v), Shader.TileMode.CLAMP)); c.drawRoundRect(r, th / 2, th / 2, p); Ui.edge(c, r, th / 2, 1, col, v * .5f);
            float kr = 11.5f, st = 5 * pr.v, kx = Ui.lerp(x + th / 2, x + tw - th / 2, k.v); p.setShader(null); p.setColor(0x40000000); c.drawRoundRect(kx - kr - st * v, y - kr + 2, kx + kr + st * (1 - v), y + kr + 2, kr, kr, p); p.setColor(Ui.mix(unchecked((int)0xFF8593AD), -1, v)); c.drawRoundRect(kx - kr - st * v, y - kr, kx + kr + st * (1 - v), y + kr, kr, kr, p); if (v > .3f) Ui.icon(c, "check", kx, y, 14, Ui.al(unchecked((int)0xFF0B3B33), (v - .3f) / .7f));
            c.restore(); if (m) postInvalidateOnAnimation(); else last = 0;
        }
    }
    public sealed class Field : Grid
    {
        public readonly TextBox ed = new TextBox(); readonly bool dec; public bool bad; readonly string ic, name, un; public Action changed; public readonly DeckButton minus = new DeckButton(DeckButton.SOFT, "minus", ""), plus = new DeckButton(DeckButton.SOFT, "plus", "");
        public Field(string ic, string name, string un, bool dec)
        {
            this.ic = ic; this.name = name; this.un = un; this.dec = dec; Height = 82; Background = WM.Brushes.Transparent; Cursor = Cursors.IBeam; ed.Background = null; ed.BorderThickness = new Thickness(0); ed.FontFamily = new WM.FontFamily(new Uri("pack://application:,,,/assets/fonts/"), "./#MOB Display"); ed.FontSize = 28; ed.Foreground = Paint.Solid(Ui.TXT); ed.CaretBrush = Paint.Solid(Ui.GREEN); ed.SelectionBrush = Paint.Solid(Ui.GREEN); ed.MaxLength = 7; ed.Height = 46; ed.Padding = new Thickness(0); ed.VerticalContentAlignment = VerticalAlignment.Center; ed.VerticalAlignment = VerticalAlignment.Bottom; ed.Margin = new Thickness(14, 0, 124, 5); Children.Add(ed);
            foreach (var b in new[] { minus, plus }) { b.Width = b.Height = 46; b.HorizontalAlignment = HorizontalAlignment.Right; b.Cursor = Cursors.Hand; Children.Add(b); } minus.Margin = new Thickness(0, 0, 64, 0); plus.Margin = new Thickness(0, 0, 12, 0); minus.tap = () => step(-1); plus.tap = () => step(1);
            ed.TextChanged += (o, e) => { changed?.Invoke(); InvalidateVisual(); }; ed.GotKeyboardFocus += (o, e) => { InvalidateVisual(); ed.Dispatcher.BeginInvoke(new Action(ed.SelectAll)); }; ed.LostKeyboardFocus += (o, e) => InvalidateVisual(); MouseLeftButtonDown += (o, e) => { ed.Focus(); e.Handled = true; }; ed.PreviewMouseWheel += (o, e) => { if (ed.IsKeyboardFocused) { step(e.Delta > 0 ? 1 : -1); e.Handled = true; } };
        }
        void step(int s) { var I = CultureInfo.InvariantCulture; if (dec) ed.Text = double.TryParse(ed.Text.Replace(',', '.'), NumberStyles.Float, I, out var d) ? Math.Max(.01, Math.Round((d + s * .1) * 100) / 100).ToString("0.00", I) : "1.00"; else ed.Text = long.TryParse(ed.Text, out var n) ? Math.Max(0, Math.Min(1000, n + s * 10)).ToString() : "10"; }
        protected override void OnRender(WM.DrawingContext dc)
        {
            base.OnRender(dc); var c = new Canvas(dc); var r = new RectF(0, 0, (float)ActualWidth, (float)ActualHeight); var q = new Paint(); q.setShader(new LinearGradient(0, 0, 0, r.bottom, unchecked((int)0xFF070A11), unchecked((int)0xFF0C111B), Shader.TileMode.CLAMP)); c.drawRoundRect(r, 18, 18, q); int col = bad ? Ui.CORAL : Ui.GREEN; bool hi = bad || ed.IsKeyboardFocused;
            if (hi) { q = new Paint(); q.setStyle(Paint.Style.STROKE); for (int i = 3; i >= 0; i--) { q.setStrokeWidth(1.5f + i * 1.6f); q.setColor(Ui.al(col, i == 0 ? 1 : .10f)); c.drawRoundRect(1, 1, r.right - 1, r.bottom - 1, 17, 17, q); } } else Ui.edge(c, r, 18, .8f, 0, 0);
            var t = Ui.text(Ui.medium, 13, Ui.TXT3, Paint.Align.LEFT); Ui.icon(c, ic, 24, 20, 16, hi ? col : Ui.TXT3); c.drawText(name, 38, Ui.cap(t, 20), t); var v = Ui.text(Ui.display, 28, 0, Paint.Align.LEFT); var u = Ui.text(Ui.medium, 16, Ui.TXT3, Paint.Align.LEFT); c.drawText(un, 18 + v.measureText(ed.Text) + 9, 63, u);
        }
    }
    public abstract class Pick : View
    {
        public bool on; long last; readonly Ui.Spring k = new Ui.Spring(0, 320, .8f), pr = new Ui.Spring(0, 700, .7f); protected Pick() { Cursor = Cursors.Hand; }
        public void state(bool b) { on = b; k.to = b ? 1 : 0; invalidate(); } protected override void Down(Point p) { pr.to = 1; invalidate(); } protected override void Up(bool i) { pr.to = 0; invalidate(); if (i) tap?.Invoke(); }
        public override void onDraw(Canvas c) { long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.Min(.05f, (now - last) / 1000f); last = now; bool m = k.step(dt) | pr.step(dt); float z = 1 - .04f * pr.v; c.save(); c.scale(z, z, getWidth() / 2, getHeight() / 2); paint(c, Math.Max(Ui.cl(k.v), 0)); c.restore(); if (m) postInvalidateOnAnimation(); else last = 0; }
        protected abstract void paint(Canvas c, float v);
    }
    public sealed class Tile : Pick
    {
        readonly int kind; readonly string name; readonly View demo;
        public Tile(int kind, string name) { this.kind = kind; this.name = name; Height = 128; ClipToBounds = false; if (kind == 2) demo = new DomeView { ambient = false }; else if (kind == 3) demo = new DeckButton(DeckButton.PRIMARY, "play", "START") { ambient = false }; else { var d = kind == 0 ? new DialView() : new WatchView(); d.animated = false; d.time = kind == 0 ? "00:10:00" : "10.00"; d.stateAt = -9999; if (kind == 0) d.label = ""; demo = d; } }
        public void state(bool b, bool big, int col) { if (demo is WatchView w) w.mono = big; if (demo is DialView d) d.theme(col); if (demo is DomeView o) o.th = Ui.THEMES[col]; if (demo is DeckButton k) { k.c1 = k.f1 = Ui.THEMES[col][1]; k.c2 = k.f2 = Ui.THEMES[col][2]; } state(b); }
        protected override void paint(Canvas c, float v)
        {
            float w = getWidth(), h = getHeight(), ph = h - 38; int acc = Ui.GREEN; var r = new RectF(1.2f, 1.2f, w - 1.2f, h - 1.2f); if (v > .02f) Ui.glow(c, r, 18, acc, 9, .35f * v); var p = new Paint(); p.setShader(new LinearGradient(0, 0, 0, h, unchecked((int)0xFF070A11), unchecked((int)0xFF0E1420), Shader.TileMode.CLAMP)); c.drawRoundRect(r, 18, 18, p);
            float f = kind == 0 ? 2.5f : kind == 1 ? 2.3f : kind == 2 ? 3f : 1.9f, dw = w * f, dh = kind == 3 ? 84 : ph * f, vw = kind == 3 ? dw - 44 : dw; demo.fw = vw; demo.fh = dh; c.save(); var cl = new Path(); cl.addRoundRect(r, 18, 18, Path.Direction.CW); c.clipPath(cl); c.alpha(Ui.lerp(over ? .8f : .62f, 1, v)); c.translate(0, 5); c.scale(1 / f, 1 / f); c.translate((dw - vw) / 2, (ph * f - dh) / 2 - (kind == 0 ? 8 : 0)); demo.onDraw(c); c.restore();
            Ui.edge(c, r, 18, 1, acc, 0); if (v > .01f) { p = new Paint(); p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(2); p.setColor(Ui.al(acc, v)); c.drawRoundRect(r, 18, 18, p); }
            var t = Ui.text(Ui.bold, 15, Ui.mix(Ui.TXT2, Ui.TXT, v), Paint.Align.LEFT); float ty = h - 19, tw = t.measureText(name), s = 22 * v, x = (w - tw - s) / 2; if (v > .05f) Ui.icon(c, "check", x + 8, ty, 17 * v, Ui.al(acc, v)); c.drawText(name, x + s, Ui.cap(t, ty), t);
        }
    }
    public sealed class Swatch : Pick
    {
        readonly int[] th; public Swatch(int i) { th = Ui.THEMES[i]; Height = 56; ToolTip = Ui.THEME_NAMES[i]; }
        protected override void paint(Canvas c, float v) { float x = getWidth() / 2, y = getHeight() / 2, q = Ui.lerp(over ? 17.5f : 16, 18, v); var p = new Paint(); p.setShader(new RadialGradient(x, y - q * .3f, q * 1.35f, new[] { Ui.mix(th[0], -1, .35f), th[0], Ui.mix(th[0], unchecked((int)0xFF000000), .4f) }, new[] { 0, .5f, 1 }, Shader.TileMode.CLAMP)); c.drawCircle(x, y, q, p); if (v > .01f) { p = new Paint(); p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(2); p.setColor(Ui.al(-1, v)); c.drawCircle(x, y, q + 4.5f, p); Ui.icon(c, "check", x, y, 20 * v, Ui.al(unchecked((int)0xFF05080E), v)); } }
    }
    /// <summary>Wiersz z nazwą i przypisanym klawiszem.</summary>
    public sealed class KeyRow : Grid
    {
        public readonly DeckButton b = new DeckButton(DeckButton.SOFT, "", ""); public KeyRow(string name) { Height = 60; ColumnDefinitions.Add(new ColumnDefinition()); ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) }); Children.Add(new Label(Ui.medium, 15, Ui.TXT, name) { VerticalAlignment = VerticalAlignment.Center }); b.Height = 48; b.Cursor = Cursors.Hand; SetColumn(b, 1); Children.Add(b); }
        public void show(string t, bool wait) { b.text = wait ? "Naciśnij klawisz…" : t; b.setHot(wait); b.invalidate(); }
    }

    public sealed class Settings : Grid
    {
        readonly StackPanel left = new StackPanel(), right = new StackPanel(); readonly Grid cols = new Grid(); readonly ScrollViewer scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Focusable = false, PanningMode = PanningMode.VerticalOnly }; public readonly DeckButton save = new DeckButton(DeckButton.PRIMARY, "check", "Zapisz i zamknij"), close = new DeckButton(DeckButton.ICON, "close", ""), pick = new DeckButton(DeckButton.SOFT, "folder", "Zmień piosenkę"), test = new DeckButton(DeckButton.SOFT, "play", "Odtwórz test"), wipe = new DeckButton(DeckButton.SOFT, "trash", "Wyczyść wyniki");
        public readonly SwitchRow edit = new SwitchRow("target", "Edit mode", "Trafisz w docelowy czas z tolerancją: zagra piosenka.", Ui.GREEN), safe = new SwitchRow("shield", "Safe mode", "Nie przekraczaj docelowego czasu. Czas zobaczysz dopiero po przekroczeniu.", Ui.INDIGO), rec = new SwitchRow("cam", "Tryb do nagrywania", "Zostaje tylko wyświetlacz, przycisk i RESET. Do ustawień wrócisz klawiszem Esc albo przytrzymując wyświetlacz.", Ui.CORAL), click = new SwitchRow("sound", "Dźwięk przycisku", "Kliknięcie przy każdym uderzeniu.", Ui.GREEN), anim = new SwitchRow("spark", "Animacje", "Ekran ładowania, wzory po trafieniu i ruch w tle.", Ui.CYAN), full = new SwitchRow("expand", "Na cały ekran", "Wyłączone: wzory w kwadracie nad czasem.", Ui.CYAN);
        public readonly Field target = new Field("clock", "Docelowy czas / limit", "s", true), tol = new Field("range", "Tolerancja", "ms", false); public readonly Label preview = new Label(Ui.regular, 14, Ui.TXT2), song = new Label(Ui.medium, 16, Ui.TXT), res = new Label(Ui.regular, 15, Ui.TXT2, "", 6), colName = new Label(Ui.medium, 15, Ui.TXT); public readonly Tile[] tiles = { new Tile(0, "LED"), new Tile(1, "Stoper"), new Tile(2, "Wielki"), new Tile(3, "Klasyczny") }; public readonly Swatch[] sw = new Swatch[Ui.THEMES.Length]; public readonly KeyRow k1 = new KeyRow("START / STOP"), k2 = new KeyRow("RESET"), k3 = new KeyRow("1 na 1: gracz 2");
        public bool uiLed, uiBig; public int uiColor; bool? wide; readonly Border fade, head;
        public Settings()
        {
            Background = new WM.SolidColorBrush(Ui.wc(Ui.al(Ui.INK, .90f))); var c = card(left, "Tryb gry"); c.Add(edit); c.Add(line()); c.Add(safe); c = card(left, "Cel"); c.Add(target); c.Add(sp(10)); c.Add(tol); preview.Margin = new Thickness(0, 12, 0, 0); c.Add(preview);
            c = card(left, "Sterowanie"); c.Add(k1); c.Add(k2); c.Add(k3); c.Add(new Label(Ui.regular, 14, Ui.TXT2, "Kliknij pole i naciśnij klawisz albo przycisk myszy. Lewy przycisk myszy działa zawsze, a F11 włącza pełny ekran.") { Margin = new Thickness(0, 8, 0, 0) });
            c = card(left, "Piosenka po trafieniu"); c.Add(song); c.Add(sp(12)); c.Add(pair(pick, test, 52));
            c = card(right, "Wygląd"); c.Add(sub("Wyświetlacz")); c.Add(pair(tiles[0], tiles[1], 128)); c.Add(sp(18)); c.Add(sub("Przycisk")); c.Add(pair(tiles[2], tiles[3], 128)); c.Add(sp(18)); c.Add(colName); var g = new Grid(); for (int i = 0; i < sw.Length; i++) { int n = i; g.ColumnDefinitions.Add(new ColumnDefinition()); sw[i] = new Swatch(i) { tap = () => look(uiLed, uiBig, n) }; SetColumn(sw[i], i); g.Children.Add(sw[i]); } c.Add(g); for (int i = 0; i < 4; i++) { int n = i; tiles[i].tap = () => look(n < 2 ? n == 0 : uiLed, n < 2 ? uiBig : n == 2, uiColor); }
            c = card(right, "Nagrywanie i dźwięk"); c.Add(rec); c.Add(line()); c.Add(click); c = card(right, "Wyniki"); c.Add(res); c.Add(sp(14)); wipe.Height = 52; wipe.Cursor = Cursors.Hand; c.Add(wipe); c = card(right, "Animacje"); c.Add(anim); c.Add(line()); c.Add(full);
            cols.Children.Add(left); cols.Children.Add(right); scroll.Content = cols; Children.Add(scroll);
            fade = new Border { Height = 118, VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false, Background = new WM.LinearGradientBrush(Ui.wc(0x0004060B), Ui.wc(unchecked((int)0xFF04060B)), 90) }; Children.Add(fade); head = new Border { Height = 84, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Background = new WM.LinearGradientBrush(new WM.GradientStopCollection { new WM.GradientStop(Ui.wc(unchecked((int)0xFF04060B)), .55), new WM.GradientStop(Ui.wc(0x0004060B), 1) }, 90) }; Children.Add(head);
            title = new Label(Ui.display, 30, Ui.TXT, "Ustawienia") { VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Stretch }; Children.Add(title); close.Width = close.Height = 48; close.VerticalAlignment = VerticalAlignment.Top; close.HorizontalAlignment = HorizontalAlignment.Right; close.Cursor = save.Cursor = Cursors.Hand; Children.Add(close); save.Height = 68; save.VerticalAlignment = VerticalAlignment.Bottom; Children.Add(save); foreach (var q in new[] { pick, test }) q.Cursor = Cursors.Hand;
            anim.changed = () => full.setEnabled(anim.on); edit.changed = safe.changed = Preview; target.changed = tol.changed = Preview;
        }
        readonly Label title;
        protected override Size MeasureOverride(Size a)
        {
            bool w = a.Width >= 860; if (wide != w) { wide = w; cols.ColumnDefinitions.Clear(); cols.RowDefinitions.Clear(); if (w) { cols.ColumnDefinitions.Add(new ColumnDefinition()); cols.ColumnDefinitions.Add(new ColumnDefinition()); SetColumn(right, 1); SetRow(right, 0); left.Margin = new Thickness(0, 0, 6, 0); right.Margin = new Thickness(6, 0, 0, 0); } else { cols.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); cols.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); SetColumn(right, 0); SetRow(right, 1); left.Margin = right.Margin = new Thickness(0); } }
            double side = Math.Max(12, (a.Width - (w ? 1040 : 520)) / 2); cols.Margin = new Thickness(side, 78, side, 104); title.Margin = new Thickness(side + 12, 24, side + 60, 0); close.Margin = new Thickness(0, 14, side + 6, 0); double bs = Math.Max(side + 4, (a.Width - 520) / 2); save.Margin = new Thickness(bs, 0, bs, 14); return base.MeasureOverride(a);
        }
        static UIElementCollection card(StackPanel p, string t) { var k = new CardBox(t); p.Children.Add(k); return k.body.Children; }
        static UIElement sp(double h) => new Border { Height = h }; static UIElement line() => new Border { Height = 1, Background = Paint.Solid(0x14FFFFFF), Margin = new Thickness(56, 4, 0, 4) }; static UIElement sub(string s) => new Label(Ui.medium, 15, Ui.TXT, s) { Margin = new Thickness(0, 0, 0, 8) };
        static UIElement pair(FrameworkElement a, FrameworkElement b, double h) { var g = new Grid { Height = h }; g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition()); a.Margin = new Thickness(0, 0, 5, 0); b.Margin = new Thickness(5, 0, 0, 0); SetColumn(b, 1); g.Children.Add(a); g.Children.Add(b); return g; }
        public void look(bool led, bool big, int col) { uiLed = led; uiBig = big; uiColor = col; colName.Text = "Kolor: " + Ui.THEME_NAMES[col].ToLower(new CultureInfo("pl-PL")); bool[] on = { led, !led, big, !big }; for (int i = 0; i < 4; i++) tiles[i].state(on[i], big, col); for (int i = 0; i < sw.Length; i++) sw[i].state(i == col); }
        public void Top() => scroll.ScrollToTop(); public void Scroll(double y) => scroll.ScrollToVerticalOffset(y);
        public bool Parse(out long t, out long o) { o = 0; t = 0; if (!double.TryParse(target.ed.Text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var d) || d < .01 || d > 36000) return false; t = (long)Math.Round(d * 1000); if (!long.TryParse(tol.ed.Text.Trim(), out o)) o = 10; o = Math.Max(0, Math.Min(1000, o)); return true; }
        public void Preview()
        {
            bool ok = Parse(out var t, out var o); target.bad = !ok; target.InvalidateVisual(); preview.Color = ok ? Ui.TXT2 : Ui.CORAL; if (!ok) { preview.Text = "Wpisz poprawny czas, np. 1.00"; return; } t = t / 10 * 10; long k = o / 10 * 10; string hit = k == 0 ? "Trafienie: dokładnie " + Core.Sec(t) : "Trafienie: od " + Core.Sec(Math.Max(0, t - k)) + " do " + Core.Sec(t + k), lim = "Limit safe mode: " + Core.Sec(t); preview.Text = edit.on && safe.on ? hit + "\n" + lim : safe.on ? lim : edit.on ? hit : hit + "\nDziała po włączeniu Edit mode lub Safe mode.";
        }
    }
}
