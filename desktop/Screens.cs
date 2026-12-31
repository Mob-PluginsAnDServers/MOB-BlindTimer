using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using WM = System.Windows.Media;

namespace Mob.BlindTimer
{
    /// <summary>Tło: dwa miękkie światła, snopy i pył. Kolor idzie za stanem timera.</summary>
    public sealed class Backdrop : View
    {
        readonly float[][] m = new float[26][]; int from = unchecked((int)0xFF16C95A), acc = unchecked((int)0xFF16C95A); float mixT = 1; public float energy; public bool live = true; long last; readonly Dictionary<int, WM.ImageSource> beams = new Dictionary<int, WM.ImageSource>(); readonly WM.Brush grain; readonly byte[] shape = new byte[64 * 128];
        public Backdrop()
        {
            IsHitTestVisible = false; var r = new Random(11); for (int i = 0; i < m.Length; i++) m[i] = new[] { (float)r.NextDouble(), (float)r.NextDouble(), .5f + (float)r.NextDouble(), (float)r.NextDouble() * 9, (float)r.NextDouble() };
            for (int y = 0; y < 128; y++) for (int x = 0; x < 64; x++) { float u = Math.Abs(x - 31.5f) / 31.5f, v = y / 127f; shape[y * 64 + x] = (byte)(255 * Ui.cl((float)Math.Pow(1 - u * u, 2.4) * (1 - v) * (1 - v * .4f) * Ui.ss(0, .06f, v))); }
            var px = new byte[128 * 128 * 4]; for (int i = 0; i < px.Length; i += 4) { int a = r.Next(7), v = r.Next(2) * a; px[i] = px[i + 1] = px[i + 2] = (byte)v; px[i + 3] = (byte)a; } var g = BitmapSource.Create(128, 128, 96, 96, WM.PixelFormats.Pbgra32, null, px, 512); g.Freeze();
            var b = new WM.ImageBrush(g) { TileMode = WM.TileMode.Tile, ViewportUnits = WM.BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 128, 128) }; b.Freeze(); grain = b;
        }
        WM.ImageSource Beam(int c) { c = unchecked((int)0xFF000000) | (c & 0xF0F0F0); if (beams.TryGetValue(c, out var s)) return s; if (beams.Count > 80) beams.Clear(); var p = new byte[64 * 128 * 4]; for (int i = 0; i < shape.Length; i++) { int a = shape[i]; p[i * 4] = (byte)((c & 255) * a / 255); p[i * 4 + 1] = (byte)((c >> 8 & 255) * a / 255); p[i * 4 + 2] = (byte)((c >> 16 & 255) * a / 255); p[i * 4 + 3] = (byte)a; } var b = BitmapSource.Create(64, 128, 96, 96, WM.PixelFormats.Pbgra32, null, p, 256); b.Freeze(); return beams[c] = b; }
        public void accent(int c) { if (c == acc) return; from = Ui.mix(from, acc, mixT); acc = c; mixT = 0; invalidate(); }
        void light(Canvas c, float x, float y, float r, int col, float a) { var p = new Paint(); p.setShader(new RadialGradient(x, y, r, new[] { Ui.al(col, a), Ui.al(col, a * .34f), Ui.al(col, 0) }, new[] { 0, .45f, 1 }, Shader.TileMode.CLAMP)); c.drawRect(0, 0, getWidth(), getHeight(), p); }
        public override void onDraw(Canvas c)
        {
            long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.Min(.05f, (now - last) / 1000f); last = now; float w = getWidth(), h = getHeight(), t = now / 1000f, u = Math.Max(w * .75f, h * .55f); mixT = Math.Min(1, mixT + dt / .7f); energy = Math.Max(0, energy - dt * .9f); int a = Ui.mix(from, acc, mixT); var p = new Paint(); p.setColor(Ui.INK); c.drawRect(0, 0, w, h, p);
            light(c, w * .5f, h * .33f, u * 1.2f, a, .20f + energy * .18f); light(c, w * .02f, h * .98f, u, unchecked((int)0xFF2348B8), .15f); light(c, w * 1.02f, h * .02f, u * .8f, unchecked((int)0xFF17307A), .16f);
            for (int i = 0; i < 3; i++) { float sw = (float)Math.Sin(t * (.11f + .04f * i) + i * 2) * 2.5f, bw = u * (.62f - .1f * i), bh = h * (.86f - .08f * i); c.save(); c.translate(w * (i == 0 ? .10f : i == 1 ? .92f : .52f), -h * .05f); c.rotate((i == 0 ? -17 : i == 1 ? 19 : 1) + sw); c.alpha(Ui.cl((i == 2 ? .10f : .17f) + energy * .12f)); c.dc.DrawImage(Beam(Ui.mix(i == 1 ? unchecked((int)0xFF2F74FF) : a, unchecked((int)0xFF3F7DFF), i == 0 ? .35f : 0)), new Rect(-bw / 2, 0, bw, bh)); c.restore(); }
            foreach (var q in m) { float y = ((q[1] - t * .008f * q[2]) % 1f + 1f) % 1f, x = q[0] + .02f * (float)Math.Sin(t * .3f + q[3]), al = Ui.cl((.10f + .26f * Ui.noise(t * .5f, q[3])) * Ui.ss(0, .1f, y) * Ui.ss(1, .85f, y) * (1 + energy)), r = .7f + 1.1f * q[4]; for (int i = 2; i > 0; i--) { p.setColor(Ui.al(-1, al * (i == 2 ? .3f : .9f))); c.drawCircle(x * w, y * h, r * i, p); } }
            c.dc.DrawRectangle(grain, null, new Rect(0, 0, w, h)); if (!live) last = 0; else if (energy > 0 || mixT < 1) postInvalidateOnAnimation(); else postInvalidateDelayed(50);
        }
    }

    public sealed class Brand : View
    {
        static WM.ImageSource logo; public static WM.ImageSource Img(string n, int px) { var b = new BitmapImage(); b.BeginInit(); b.UriSource = new Uri("pack://application:,,,/assets/" + n); b.DecodePixelWidth = px; b.CacheOption = BitmapCacheOption.OnLoad; b.EndInit(); b.Freeze(); return b; }
        public Brand() { WM.RenderOptions.SetBitmapScalingMode(this, WM.BitmapScalingMode.HighQuality); IsHitTestVisible = false; }
        public override void onDraw(Canvas c) { float y = getHeight() / 2; if (logo == null) logo = Img("logo.png", 160); c.dc.DrawImage(logo, new Rect(0, y - 21, 42, 42)); var a = Ui.text(Ui.bold, 16, Ui.TXT, Paint.Align.LEFT); a.setLetterSpacing(.14f); c.drawText("BLIND TIMER", 53, Ui.cap(a, y - 9), a); var b = Ui.text(Ui.medium, 12.5f, Ui.INDIGO, Paint.Align.LEFT); b.setLetterSpacing(.03f); c.drawText("by BenioYouTube", 52, Ui.cap(b, y + 12), b); }
    }

    /// <summary>Ekran główny: dowolne połączenie LED albo stopera z wielkim albo klasycznym przyciskiem.</summary>
    public sealed class Home : Group
    {
        public static readonly int[] QUICK = { 5, 7, 10 }; const int it = 4, ib = 0, il = 0, ir = 0;
        public readonly Brand brand = new Brand(); public readonly DeckButton gear = new DeckButton(DeckButton.ICON, "tune", "Ustawienia"), reset = new DeckButton(DeckButton.GLASS, "reset", "RESET"), deck = new DeckButton(DeckButton.PRIMARY, "play", "START"); public readonly DomeView dome = new DomeView(); public readonly DialView led = new DialView(); public readonly WatchView watch = new WatchView(); public readonly InfoCard card = new InfoCard(); public readonly DeckButton[] chip = new DeckButton[4]; public DialView dial; public bool big = true, rec, zero = true;
        public Home()
        {
            dial = led; deck.onDown = true; card.IsHitTestVisible = false; foreach (UIElement e in new UIElement[] { dome, card, led, watch, deck, brand, gear, reset }) Children.Add(e);
            for (int i = 0; i < 4; i++) Children.Add(chip[i] = new DeckButton(DeckButton.SOFT, "", i < 3 ? QUICK[i] + " s" : "1 na 1")); foreach (var v in new View[] { gear, reset, deck, dome, chip[0], chip[1], chip[2], chip[3] }) v.Cursor = System.Windows.Input.Cursors.Hand;
        }
        public void Cache(double k) { foreach (UIElement e in Children) if (e is View v) v.Cached(k); }
        static Visibility V(bool b) => b ? Visibility.Visible : Visibility.Collapsed;
        public void style(bool ledOn, bool bigOn, int theme) { dial = ledOn ? led : watch; big = bigOn; led.Visibility = V(ledOn); watch.Visibility = V(!ledOn); dome.Visibility = V(big); deck.Visibility = V(!big); watch.mono = big; led.theme(theme); watch.theme(theme); dome.th = Ui.THEMES[theme]; dome.invalidate(); InvalidateArrange(); }
        public void main(string icon, string text, int c1, int c2, bool dead) { deck.set(icon, text, c1, c2, dead); dome.set(text, dead); }
        public void strike() { if (big) dome.strike(); else deck.strike(); } public void release() { if (big) dome.release(); else deck.release(); }
        public float fxX => big ? dome.L + dome.getWidth() / 2 : dial.L + dial.getWidth() / 2; public float fxY => big ? dome.T + dome.cy() : dial.T + dial.cy(); public float fxR => big ? dome.radius() : dial.radius();
        public void setRec(bool on) { rec = on; brand.Visibility = gear.Visibility = card.Visibility = V(!on); setZero(zero); InvalidateArrange(); }
        public void setZero(bool z) { zero = z; foreach (var c in chip) c.Visibility = V(z && !rec); }
        void putCard(int l, int t, int w, int h) { if (rec) return; put(card, l, t, w, h); bool tight = h < 120; float ch = tight ? 36 : 38, x = l + 22, y = t + h - 16 - (tight ? 8 : 11) - ch, u = (w - 44 - 24) / 4.35f; for (int i = 0; i < 4; i++) { float cw = i < 3 ? u : u * 1.35f; put(chip[i], x, y, cw, ch); x += cw + 8; } }
        protected override void onLayout(int W0, int H0) {
            if (W0 > H0) { land(W0, H0); return; }
            int W = W0, H = H0, w = Math.Min(W, Ui.px(560)), x = (W - w) / 2, g = Ui.px(Ui.GUTTER), avail = H - it - ib; float k = Ui.cl((avail - 500) / 240);
            int top = rec ? Ui.px(8) : Ui.px(Ui.lerp(48, 62, k)), gs = Ui.px(48), ty = it + Ui.px(4); put(brand, x + g - Ui.px(4), ty, w - 2 * g - gs - Ui.px(8), top); put(gear, x + w - g - gs, ty + (top - gs) / 2, gs, gs);
            bool isLed = dial == led; int ledH = Math.Min(Ui.px(30) + Ui.rnd(w * .43f / 1.62f), Ui.rnd(avail * .24f));
            int m = rec ? 0 : 1; if (!big) {
                // klasyczny przycisk: RESET i START obok siebie na dole
                int cdk = m * Ui.px(Ui.lerp(118, 146, k)), bh = Ui.px(Ui.lerp(66, 84, k)); if (isLed) bh += Math.Min(Ui.px(110), Math.Max(0, Ui.rnd((avail - top - ledH - cdk - bh - Ui.px(40)) * .42f))); int gap = Ui.px(Ui.lerp(4, 12, k)), dy = H - ib - Ui.px(Ui.lerp(8, 18, k)) - bh , rs = Math.Min(bh, Ui.px(96)) + Ui.px(4); put(reset, x + g, dy, rs, bh); put(deck, x + g + rs + Ui.px(8), dy - Ui.px(4), w - 2 * g - rs - Ui.px(4), bh + Ui.px(8));
                int cy = dy - gap - cdk, d0 = ty + top, roomK = Math.Max(Ui.px(120), cy - gap / 2 - d0); putCard(x + g - Ui.px(8), cy, w - 2 * g + Ui.px(16), cdk); if (isLed) put(dial, 0, d0 + (roomK - ledH) / 2, W, ledH); else put(dial, 0, d0, W, roomK); return;
            }
            // wielki przycisk dostaje całe pozostałe miejsce, do szerokości ekranu; gdy jest ciasno, RESET idzie w róg obok kopuły
            int rh = Ui.px(Ui.lerp(44, 56, k)), rw = Ui.px(Ui.lerp(150, 190, k)), cd = m * Ui.px(Ui.lerp(114, 124, k)), dh = isLed ? ledH : Ui.rnd(avail * Ui.lerp(.27f, .30f, k)), used = Ui.px(4) + top + dh + cd + Ui.px(Ui.lerp(6, 16, k)); bool corner = avail - used - rh < w * .86f; if (corner) rw = rh = Ui.px(58); else used += rh;
            int size = Math.Min(Ui.rnd(w * 1.02f), avail - used - Ui.px(6)), free = Math.Max(0, avail - used - size), y = ty + top + Ui.rnd(free * (rec ? .34f : .16f)); put(dial, 0, y, W, dh); y += dh + Ui.rnd(free * .10f); putCard(x + g - Ui.px(8), y, w - 2 * g + Ui.px(16), cd); y += cd;
            int by = H - ib - Ui.px(Ui.lerp(6, 16, k)) - rh; put(reset, corner ? x + Ui.px(10) : (W - rw) / 2, by, rw, rh); int room = (corner ? by + rh : by) - y; put(dome, (W - Math.Min(W, size + Ui.px(8))) / 2, y + Math.Max(0, (room - size) / 2), Math.Min(W, size + Ui.px(8)), Math.Min(room, size));
        }
        // Telefon bokiem: wyświetlacz po lewej, przycisk po prawej.
        void land(int W, int H) {
            int X = il + Ui.px(8), R = W - ir - Ui.px(8), half = (R - X) / 2, avail = H - it - ib, y0 = it + Ui.px(4), y1 = H - ib - Ui.px(8), gs = Ui.px(48), top = rec ? 0 : Ui.px(50), g = Ui.px(10), mid = X + half; bool isLed = dial == led; put(brand, X + g, y0, half - gs - 3 * g, top); put(gear, big ? mid - gs - g : R - gs - g, y0 + Ui.px(1), gs, gs);
            if (big) { int rhL = Ui.px(46), rwL = Ui.px(150), cdL = rec ? 0 : Ui.px(112); put(reset, X + (half - rwL) / 2, y1 - rhL, rwL, rhL); int cy = y1 - rhL - Ui.px(4) - cdL; putCard(X, cy, half, cdL); int a1 = y0 + top, room = Math.Max(Ui.px(60), cy - a1 - Ui.px(2)), dhL = isLed ? Math.Min(room, Ui.px(30) + Ui.rnd(half * .43f / 1.62f)) : room; put(dial, X, a1 + (room - dhL) / 2, half, dhL); int z = Math.Min(half, y1 - y0); put(dome, mid + (half - z) / 2, y0 + (y1 - y0 - z) / 2, z, z); return; }
            int bh = Ui.px(rec ? 150 : 84), cd = rec ? 0 : Ui.px(124), rs = Ui.px(88), a = y0 + top, y = a + Math.Max(0, (y1 - a - bh - cd - Ui.px(8)) / 2); int da = rec ? y0 : a, dr = y1 - da, dh = isLed ? Math.Min(dr, Ui.px(30) + Ui.rnd(half * .43f / 1.62f)) : dr; put(dial, X, da + (dr - dh) / 2, half, dh); putCard(mid, y, half, cd); y += cd + Ui.px(8); put(reset, mid + g, y, rs, bh); put(deck, mid + g + rs + Ui.px(8), y - Ui.px(4), half - 2 * g - rs - Ui.px(4), bh + Ui.px(8));
        }

        public void Enter(bool anim)
        {
            View[] a = { dome, led, watch }; UIElement[] s = { brand, gear, reset, deck, chip[0], chip[1], chip[2], chip[3] }; void E(float t) { led.entry = watch.entry = Ui.cl(t); card.entry = Ui.cl((t - .18f) / .8f); dome.entry = Ui.cl((t - .26f) / .85f); foreach (var v in a) v.invalidate(); card.invalidate(); for (int i = 0; i < s.Length; i++) { float k = Ui.ENTER.getInterpolation(Ui.cl((t - (i < 2 ? .12f : .26f + .04f * i)) / .7f)); s[i].Opacity = Ui.cl(k * 1.3f); s[i].RenderTransform = k >= 1 ? null : new WM.TranslateTransform(0, (1 - k) * (i < 2 ? -30 : 50)); } }
            if (!anim) { E(2); return; } Anim.Run(1300, k => E(k * 1.25f), () => E(2));
        }
    }

    /// <summary>Krótka animacja z zegarem okna.</summary>
    public static class Anim
    {
        public static void Run(int ms, Action<float> f, Action done = null) { long t0 = SystemClock.uptimeMillis(); f(0); EventHandler h = null; h = (o, e) => { float k = (SystemClock.uptimeMillis() - t0) / (float)ms; if (k >= 1) { WM.CompositionTarget.Rendering -= h; f(1); done?.Invoke(); } else f(k); }; WM.CompositionTarget.Rendering += h; }
    }

    /// <summary>1 na 1 na jednym komputerze: każdy gracz ma swój klawisz. Czasy odsłaniają się razem.</summary>
    public sealed class Duel : Group
    {
        public const int WIN = 5; const long PAUSE = 900; public readonly Side[] s = new Side[2]; public readonly DeckButton exit = new DeckButton(DeckButton.ICON, "close", ""), again = new DeckButton(DeckButton.ICON, "reset", ""), swap = new DeckButton(DeckButton.ICON, "clock", ""); readonly Pill pill = new Pill(); public readonly long target; public long doneAt; public bool done, over; readonly Func<long> clock; public Action<Side> win; readonly System.Windows.Threading.DispatcherTimer rev = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(650) };
        public Duel(long target, int color, string[] keys, bool anim, Action<DomeView> sound, Func<long> clock)
        {
            this.target = target; this.clock = clock; pill.text = "Cel " + Core.Sec(target) + "  •  do " + WIN + " pkt"; Children.Add(pill); for (int i = 0; i < 2; i++) { int n = i; s[i] = new Side((color + i * 3) % Ui.THEMES.Length, keys[i], anim); sound(s[i].dome); s[i].dome.tap = () => press(n); Children.Add(s[i]); } Children.Add(exit); Children.Add(again); Children.Add(swap); swap.Cursor = System.Windows.Input.Cursors.Hand; swap.ToolTip = "LED albo stoper"; exit.Cursor = again.Cursor = System.Windows.Input.Cursors.Hand; again.tap = restart; rev.Tick += (o, e) => reveal(); restart();
        }
        /// <summary>LED albo stoper, u obu graczy naraz.</summary>
        public void style(bool led) { swap.icon = led ? "clock" : "led"; swap.invalidate(); foreach (var q in s) q.style(led); }
        public void stop() => rev.Stop(); public void Cache(double k) { foreach (var q in s) { q.led.Cached(k); q.watch.Cached(k); q.dome.Cached(k); q.info.Cached(k); } pill.Cached(k); }
        public void restart() { foreach (var q in s) q.score = 0; over = false; round(); }
        void round() { rev.Stop(); done = false; foreach (var q in s) { q.st = 0; q.diff = null; q.show(DialView.IDLE, "GOTOWY", 0, false); q.dome.set("START", false); q.info.invalidate(); } }
        public void press(int i)
        {
            long now = clock(); if (done) { if (now - doneAt < PAUSE) return; if (over) restart(); else round(); return; } var q = s[i];
            if (q.st == 0) { q.st = 1; q.t0 = now; q.show(DialView.RUN, "LICZYSZ…", 0, true); q.dome.set("STOP", false); }
            else if (q.st == 1) { q.ms = now - q.t0; q.st = 2; q.show(DialView.SAFE, s[1 - i].st == 2 ? "SPRAWDZAM" : "CZEKASZ", 0, true); q.dome.set("CZEKAJ", false); if (s[1 - i].st == 2) rev.Start(); }
        }
        public void reveal()
        {
            rev.Stop(); done = true; doneAt = clock(); long a = Core.TruncDiff(s[0].ms, target), b = Core.TruncDiff(s[1].ms, target); int w = Math.Abs(a) < Math.Abs(b) ? 0 : Math.Abs(b) < Math.Abs(a) ? 1 : -1; if (w >= 0 && ++s[w].score >= WIN) over = true;
            for (int i = 0; i < 2; i++) { var q = s[i]; q.diff = Core.Signed(i == 0 ? a : b); q.show(i == w ? DialView.HIT : DialView.STOP, w < 0 ? "REMIS" : i == w ? over ? "WYGRYWASZ!" : "PUNKT!" : over ? "KONIEC MECZU" : "PUDŁO", q.ms, false); q.dome.set(over ? "REWANŻ" : "DALEJ", false); if (i == w) q.pop = 1; q.info.invalidate(); } if (w >= 0) win?.Invoke(s[w]);
        }
        protected override void onLayout(int W, int H)
        {
            const int bar = 56, z = 44, g = 12; put(exit, g, (bar - z) / 2, z, z); put(again, W - g - z, (bar - z) / 2, z, z); put(swap, g + z + 6, (bar - z) / 2, z, z); float pw = Math.Min(260, W - 2 * (2 * z + 6 + 2 * g)); put(pill, (W - pw) / 2, 8, pw, bar - 16);
            if (W > H) { put(s[0], 0, bar, W / 2, H - bar - 4); put(s[1], W / 2, bar, W - W / 2, H - bar - 4); } else { int hh = (H - bar - 4) / 2; put(s[0], 0, bar, W, hh); put(s[1], 0, bar + hh, W, hh); }
        }
        sealed class Pill : View { public string text = ""; public Pill() { IsHitTestVisible = false; } public override void onDraw(Canvas c) { var r = new RectF(0, 0, getWidth(), getHeight()); Ui.card(c, r, r.height() / 2, 1, 0, 0); var q = Ui.text(Ui.bold, 16, Ui.TXT, Paint.Align.CENTER); Ui.fit(q, text, r.width() - 24); c.drawText(text, r.centerX(), Ui.cap(q, r.centerY()), q); } }
        public sealed class Side : Group
        {
            public readonly DialView led = new DialView(); public readonly WatchView watch = new WatchView(); public DialView dial; public readonly DomeView dome = new DomeView(); public readonly Info info; public readonly int[] th; public readonly string key; public int st, score; public long t0, ms; public string diff; public float pop;
            public Side(int theme, string key, bool anim) { th = Ui.THEMES[theme]; this.key = key; info = new Info(this); Children.Add(dome); Children.Add(led); Children.Add(watch); Children.Add(info); watch.mono = true; dial = led; foreach (var d in new[] { led, watch }) { d.theme(theme); d.IsHitTestVisible = false; d.animated = anim; } dome.th = th; dome.ambient = anim; dome.Cursor = System.Windows.Input.Cursors.Hand; }
            public void style(bool l) { dial = l ? led : watch; led.Visibility = l ? Visibility.Visible : Visibility.Collapsed; watch.Visibility = l ? Visibility.Collapsed : Visibility.Visible; InvalidateArrange(); info.invalidate(); }
            public void show(int st, string lb, long ms, bool hide) { foreach (var d in new[] { led, watch }) d.show(st, lb, d.fmt(ms), hide); }
            protected override void onLayout(int W, int H) { int w = Math.Min(W, 620), dw = Ui.rnd(w * .62f), dh = dial == led ? Math.Min(30 + Ui.rnd(dw * .43f / 1.62f) + 4, Ui.rnd(H * .34f)) : Math.Min(Ui.rnd(H * .44f), Ui.rnd(w * .62f)), z = Math.Min(w, H - dh - 8); put(dial, (W - dw) / 2, 0, dw, dh); put(dome, (W - z) / 2, dh + Math.Max(0, (H - dh - z) / 2), z, z); put(info, 0, 0, W, dh); }
        }
        public sealed class Info : View
        {
            readonly Side s; long last; public Info(Side q) { s = q; IsHitTestVisible = false; }
            public override void onDraw(Canvas c)
            {
                long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.Min(.05f, (now - last) / 1000f); last = now; s.pop = Math.Max(0, s.pop - dt * 1.6f); float y = s.dial.cy(), L = s.dial.L + s.dial.getWidth() / 2f - s.dial.radius(), R = getWidth() - L, side = Math.Min(L, 110);
                var q = Ui.text(Ui.display, 40, Ui.mix(s.th[0], -1, .25f + .6f * s.pop), Paint.Align.CENTER); Ui.fit(q, "5", side * .6f); q.setTextSize(q.getTextSize() * (1 + .35f * s.pop)); c.drawText(s.score.ToString(), L - side / 2, Ui.cap(q, y - 5), q); float gap = Math.Min(9, side / 6.5f); var p = new Paint(); for (int i = 0; i < WIN; i++) { p.setColor(i < s.score ? s.th[0] : 0x33FFFFFF); c.drawCircle(L - side / 2 + (i - 2) * gap, y + 24, gap * .33f, p); }
                string a = s.diff == null ? "klawisz" : "różnica", b = s.diff ?? s.key; var t = Ui.text(Ui.medium, 11, Ui.TXT3, Paint.Align.CENTER); Ui.fit(t, a, side - 12); c.drawText(a, R + side / 2, Ui.cap(t, y - 13), t); var u = Ui.text(Ui.display, 17, Ui.TXT, Paint.Align.CENTER); Ui.fit(u, b, side - 12); c.drawText(b, R + side / 2, Ui.cap(u, y + 6), u); if (s.pop > 0) postInvalidateOnAnimation(); else last = 0;
            }
        }
    }
}
