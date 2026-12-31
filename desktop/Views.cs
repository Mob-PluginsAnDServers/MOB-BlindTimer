using System;
using System.Collections.Generic;

namespace Mob.BlindTimer
{
    /* System wizualny MOB BlindTimer: kolory, typografia, krzywe ruchu i wspólne sposoby rysowania. */
    public static class Ui {
        /* Kolory do wyboru: światło LED i kopuły, a potem gradient stopera i klasycznego przycisku. */
        public static int[][] THEMES = new int[][]{new int[]{unchecked((int)0xFF35FF4A), unchecked((int)0xFF00FFA3), unchecked((int)0xFF00C2FF)}, new int[]{unchecked((int)0xFF22B4FF), unchecked((int)0xFF2FC0FF), unchecked((int)0xFF5B7BFF)}, new int[]{unchecked((int)0xFFA768FF), unchecked((int)0xFFB583FF), unchecked((int)0xFF6E7BFF)}, new int[]{unchecked((int)0xFFFF4DBE), unchecked((int)0xFFFF6CC9), unchecked((int)0xFFB46CFF)}, new int[]{unchecked((int)0xFFFF9420), unchecked((int)0xFFFFBE4D), unchecked((int)0xFFFF7A3D)}};
        public static string[] THEME_NAMES = {"Zielony", "Niebieski", "Fioletowy", "Różowy", "Pomarańczowy"};

        // głębia
        public const int INK = unchecked((int)0xFF04060B), GRAPHITE = unchecked((int)0xFF0D121C), PANEL = unchecked((int)0xFF141B29), PANEL_HI = unchecked((int)0xFF1C2536), LINE = unchecked((int)0xFF2A3548);
        // tekst
        public const int TXT = unchecked((int)0xFFF1F6FF), TXT2 = unchecked((int)0xFFA3B0C8), TXT3 = unchecked((int)0xFF7484A0);
        // marka (te same co na ekranie ładowania)
        public const int GREEN = unchecked((int)0xFF00FFA3), CYAN = unchecked((int)0xFF00C2FF), INDIGO = unchecked((int)0xFF8E9AFF);
        public const int CORAL = unchecked((int)0xFFFF4D6D), CORAL2 = unchecked((int)0xFFFF8A5C), AMBER = unchecked((int)0xFFFFC24D), AMBER2 = unchecked((int)0xFFFF9442);
        public const int ON_ACCENT = unchecked((int)0xFF04110E);
        // odstępy i promienie (dp)
        public const int GUTTER = 20, R_CARD = 24, R_CTRL = 26;

        public static Typeface display, bold, medium, regular;
        public const float d = 1;
        public static void init() { if (display != null) return; display = new Typeface("display"); bold = new Typeface("bold"); medium = new Typeface("medium"); regular = new Typeface("regular"); }
        public static System.Windows.Media.Color wc(int c) => System.Windows.Media.Color.FromArgb((byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c);
        public static int rnd(float v) => (int)Math.Floor(v + .5f); public static double rad(double a) => a * Math.PI / 180;
        public static float dp(float v) { return v * d; }
        public static int px(float v) { return Ui.rnd(v * d); }

        // ruch: jedno wejście, jedno wyjście, jedno podkreślenie
        public static readonly PathInterpolator ENTER = new PathInterpolator(.16f, 1f, .3f, 1f), EXIT = new PathInterpolator(.7f, 0f, .84f, 0f), MOVE = new PathInterpolator(.65f, 0f, .2f, 1f);
        public static float cl(float x) { return x < 0 ? 0 : x > 1 ? 1 : x; }
        public static float ss(float a, float b, float x) { x = cl((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        public static float outE(float x) { x = cl(x); return x >= 1 ? 1 : 1 - (float) Math.Pow(2, -10 * x); }
        public static float in3(float x) { x = cl(x); return x * x * x; }
        public static float lerp(float a, float b, float k) { return a + (b - a) * k; }
        public static int al(int c, float a) { return (c & 0xFFFFFF) | (Ui.rnd(255 * cl(a)) << 24); }
        public static int mix(int a, int b, float k) { k = cl(k); int m(int s) => (int)lerp((a >> s) & 255, (b >> s) & 255, k); return (m(24) << 24) | (m(16) << 16) | (m(8) << 8) | m(0); }
        /* Gładki szum 0..1, nieokresowy: nie da się z niego odliczać czasu. */
        public static float noise(float t, float seed) {
            int i = (int) Math.Floor(t); float f = t - i; f = f * f * (3 - 2 * f); return lerp(hs(i, seed), hs(i + 1, seed), f);
        }
        static float hs(int i, float s) { double v = Math.Sin(i * 127.1 + s * 311.7) * 43758.5453; return (float) (v - Math.Floor(v)); }

        /* Sprężyna używana do naciśnięć, kolorów i wskaźników. */
        public class Spring {
            public float v, to, vel; readonly float k, c;
            public Spring(float start, float stiffness, float damping) { v = to = start; k = stiffness; c = 2 * damping * (float) Math.Sqrt(stiffness); }
            public bool step(float dt) {
                int n = Math.Max(1, (int) Math.Ceiling(dt / .008f)); float h = dt / n; for (int i = 0; i < n; i++) { vel += ((to - v) * k - vel * c) * h; v += vel * h; }
                if (Math.Abs(to - v) < .0005f && Math.Abs(vel) < .005f) { v = to; vel = 0; return false; } return true;
            }
            public void set(float x) { v = to = x; vel = 0; }
        }

        // ---------- wspólne powierzchnie ----------
        static Paint P = new Paint();
        static Paint fill(Shader s) { P = new Paint(); P.setColor(-1); P.setShader(s); return P; }
        /* Karta: cień, szklane wypełnienie, światło z góry i cienka krawędź. */
        public static void card(Canvas c, RectF r, float rad, float a, int tint, float tintA) {
            for (int i = 4; i > 0; i--) { P = new Paint(); P.setColor(al(unchecked((int)0xFF000000), .10f * a)); float g = dp(3f * i); c.drawRoundRect(r.left - g * .4f, r.top + dp(4), r.right + g * .4f, r.bottom + g + dp(2), rad + g * .6f, rad + g * .6f, P); }
            c.drawRoundRect(r, rad, rad, fill(new LinearGradient(0, r.top, 0, r.bottom, al(unchecked((int)0xFF182133), .94f * a), al(unchecked((int)0xFF0B101A), .96f * a), Shader.TileMode.CLAMP)));
            if (tintA > 0) c.drawRoundRect(r, rad, rad, fill(new RadialGradient(r.left + r.width() * .12f, r.top, r.width() * .8f, al(tint, tintA * a), al(tint, 0), Shader.TileMode.CLAMP)));
            edge(c, r, rad, a, tint, tintA > 0 ? .5f : 0);
        }
        public static void edge(Canvas c, RectF r, float rad, float a, int tint, float tintA) {
            Paint p = fill(new LinearGradient(r.left, r.top, r.left + r.width() * .5f, r.bottom, new int[]{al(mix(unchecked((int)0xFFFFFFFF), tint, tintA), .26f * a), al(unchecked((int)0xFFFFFFFF), .07f * a), al(unchecked((int)0xFFFFFFFF), .04f * a)}, new float[]{0, .5f, 1}, Shader.TileMode.CLAMP));
            p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(dp(1)); float h = dp(.5f); c.drawRoundRect(r.left + h, r.top + h, r.right - h, r.bottom - h, rad - h, rad - h, p);
        }
        /* Poświata z kilku przezroczystych warstw: szybka na telefonie, bez rozmywania. */
        public static void glow(Canvas c, RectF r, float rad, int col, float size, float a) {
            P = new Paint(); int n = 18; for (int i = n; i > 0; i--) { float k = i / (float) n, g = size * k; P.setColor(al(col, a * (.095f * (1 - k) * (1 - k) + .006f))); c.drawRoundRect(r.left - g, r.top - g, r.right + g, r.bottom + g, rad + g, rad + g, P); }
        }
        public static Paint text(Typeface f, float z, int col, Paint.Align al) { Paint p = new Paint(); p.setTypeface(f); p.setTextSize(z); p.setColor(col); p.setTextAlign(al); return p; }
            /* Tekst na środku y według wysokości wielkich liter. */
        public static float cap(Paint p, float cy) { return cy + p.getTextSize() * .352f; }
        public static float fit(Paint p, string s, float max) { float z = p.getTextSize(), w = p.measureText(s); if (w > max) p.setTextSize(z * max / w); return z; }

        // ---------- jeden zestaw ikon: siatka 24, linia 2, zaokrąglone końce ----------
        public static void icon(Canvas c, string n, float cx, float cy, float size, int col) {
            P = new Paint(); P.setColor(col); P.setStrokeWidth(2f); P.setStrokeCap(Paint.Cap.ROUND); P.setStyle(Paint.Style.STROKE);
            c.save(); c.translate(cx - size / 2, cy - size / 2); c.scale(size / 24, size / 24); Path q = new Path();
            switch (n) {
                case "play": P.setStyle(Paint.Style.FILL_AND_STROKE); q.moveTo(8, 5.5f); q.lineTo(18.5f, 12); q.lineTo(8, 18.5f); q.close(); break;
                case "stop": P.setStyle(Paint.Style.FILL_AND_STROKE); q.addRoundRect(6.5f, 6.5f, 17.5f, 17.5f, 1.5f, 1.5f, Path.Direction.CW); break;
                case "resume": P.setStyle(Paint.Style.FILL_AND_STROKE); q.moveTo(11, 6); q.lineTo(19.5f, 12); q.lineTo(11, 18); q.close(); q.addRoundRect(4.3f, 6, 5.7f, 18, .7f, .7f, Path.Direction.CW); break;
                case "end": q.addCircle(12, 12, 8.5f, Path.Direction.CW); q.moveTo(6.2f, 6.2f); q.lineTo(17.8f, 17.8f); break;
                case "reset": q.addArc(4, 4.5f, 20, 20.5f, -60, -285); q.moveTo(16.6f, 1.9f); q.lineTo(16f, 5.6f); q.lineTo(12.3f, 5f); break;
                case "tune": q.moveTo(3.5f, 8); q.lineTo(11, 8); q.moveTo(17, 8); q.lineTo(20.5f, 8); q.addCircle(14, 8, 2.6f, Path.Direction.CW); q.moveTo(3.5f, 16); q.lineTo(7, 16); q.moveTo(13, 16); q.lineTo(20.5f, 16); q.addCircle(10, 16, 2.6f, Path.Direction.CW); break;
                case "close": q.moveTo(6, 6); q.lineTo(18, 18); q.moveTo(18, 6); q.lineTo(6, 18); break;
                case "target": q.addCircle(12, 12, 8.8f, Path.Direction.CW); q.addCircle(12, 12, 4.2f, Path.Direction.CW); q.moveTo(12, 12); q.lineTo(12.01f, 12); break;
                case "shield": q.moveTo(12, 3); q.lineTo(19.5f, 6); q.lineTo(19.5f, 11.5f); q.cubicTo(19.5f, 16.5f, 16, 19.7f, 12, 21.2f); q.cubicTo(8, 19.7f, 4.5f, 16.5f, 4.5f, 11.5f); q.lineTo(4.5f, 6); q.close(); q.moveTo(8.7f, 12); q.lineTo(11.2f, 14.4f); q.lineTo(15.5f, 9.6f); break;
                case "spark": q.moveTo(12, 3); q.cubicTo(12.7f, 8.5f, 15.5f, 11.3f, 21, 12); q.cubicTo(15.5f, 12.7f, 12.7f, 15.5f, 12, 21); q.cubicTo(11.3f, 15.5f, 8.5f, 12.7f, 3, 12); q.cubicTo(8.5f, 11.3f, 11.3f, 8.5f, 12, 3); q.close(); break;
                case "expand": q.moveTo(9, 4); q.lineTo(4, 4); q.lineTo(4, 9); q.moveTo(15, 4); q.lineTo(20, 4); q.lineTo(20, 9); q.moveTo(20, 15); q.lineTo(20, 20); q.lineTo(15, 20); q.moveTo(9, 20); q.lineTo(4, 20); q.lineTo(4, 15); break;
                case "music": q.moveTo(9, 17.5f); q.lineTo(9, 5.5f); q.lineTo(19.5f, 3.5f); q.lineTo(19.5f, 15.5f); q.addCircle(6.5f, 17.5f, 2.5f, Path.Direction.CW); q.addCircle(17, 15.5f, 2.5f, Path.Direction.CW); break;
                case "clock": q.addCircle(12, 13.5f, 7.5f, Path.Direction.CW); q.moveTo(12, 9.5f); q.lineTo(12, 13.5f); q.lineTo(14.6f, 15); q.moveTo(9.5f, 2.8f); q.lineTo(14.5f, 2.8f); break;
                case "range": q.moveTo(4, 5); q.lineTo(4, 19); q.moveTo(20, 5); q.lineTo(20, 19); q.moveTo(8, 12); q.lineTo(16, 12); q.moveTo(10, 9.8f); q.lineTo(7.8f, 12); q.lineTo(10, 14.2f); q.moveTo(14, 9.8f); q.lineTo(16.2f, 12); q.lineTo(14, 14.2f); break;
                case "folder": q.moveTo(3.5f, 18.5f); q.lineTo(3.5f, 5.5f); q.lineTo(9.5f, 5.5f); q.lineTo(11.5f, 8); q.lineTo(20.5f, 8); q.lineTo(20.5f, 18.5f); q.close(); break;
                case "eyeoff": q.moveTo(3.5f, 10); q.cubicTo(8, 16.2f, 16, 16.2f, 20.5f, 10); q.moveTo(7, 13.2f); q.lineTo(5.4f, 15.8f); q.moveTo(12, 14.7f); q.lineTo(12, 17.8f); q.moveTo(17, 13.2f); q.lineTo(18.6f, 15.8f); break;
                case "check": q.moveTo(5, 12.5f); q.lineTo(10, 17.2f); q.lineTo(19, 7.2f); break;
                case "led": q.addRoundRect(2.5f, 6.5f, 21.5f, 17.5f, 2.5f, 2.5f, Path.Direction.CW); q.moveTo(7, 10); q.lineTo(7, 14); q.moveTo(12, 10.4f); q.lineTo(12.01f, 10.4f); q.moveTo(12, 13.6f); q.lineTo(12.01f, 13.6f); q.moveTo(17, 10); q.lineTo(17, 14); break;
                case "cam": q.addRoundRect(3, 6.5f, 15, 17.5f, 2.5f, 2.5f, Path.Direction.CW); q.moveTo(15, 10.8f); q.lineTo(20.8f, 7.6f); q.lineTo(20.8f, 16.4f); q.lineTo(15, 13.2f); break;
                case "sound": q.moveTo(4, 9.5f); q.lineTo(7.5f, 9.5f); q.lineTo(12, 5.5f); q.lineTo(12, 18.5f); q.lineTo(7.5f, 14.5f); q.lineTo(4, 14.5f); q.close(); q.addArc(10.5f, 8, 17, 16, -50, 100); q.addArc(9, 5, 21, 19, -48, 96); break;
                case "trash": q.moveTo(4.5f, 7); q.lineTo(19.5f, 7); q.moveTo(9.5f, 7); q.lineTo(9.5f, 4); q.lineTo(14.5f, 4); q.lineTo(14.5f, 7); q.moveTo(6.5f, 7); q.lineTo(7.5f, 20); q.lineTo(16.5f, 20); q.lineTo(17.5f, 7); break;
                case "minus": q.moveTo(6, 12); q.lineTo(18, 12); break;
                case "plus": q.moveTo(6, 12); q.lineTo(18, 12); q.moveTo(12, 6); q.lineTo(12, 18); break;
                case "alert": q.addCircle(12, 12, 8.8f, Path.Direction.CW); q.moveTo(12, 7.6f); q.lineTo(12, 12.8f); q.moveTo(12, 16.3f); q.lineTo(12.01f, 16.3f); break;
            }
            c.drawPath(q, P); c.restore();
        }
    }
    /*
     * Wyświetlacz LED jak w timerach z TikToka: 00:00:00 (minuty, sekundy, setne) z segmentów w czarnej obudowie.
     * Podczas liczenia zakrywa go opaska z ikony aplikacji. Jej ruch jest nieregularny, żeby nie dało się z niego odliczać sekund.
     */
    public class DialView : View {
        public const int IDLE = 0, RUN = 1, STOP = 2, HIT = 3, SAFE = 4, OVER = 5;
        public int state = IDLE; public string label = "GOTOWY", time = "00:00:00"; public bool animated = true, hidden;
        public int[] th = Ui.THEMES[0]; public int a1 = Ui.THEMES[0][0], a2 = Ui.THEMES[0][0], f1 = Ui.THEMES[0][0], f2 = Ui.THEMES[0][0]; public float colT = 1, entry = 1; public long last, stateAt, revealAt = -9999, bandAt = -9999, labelAt; public string prevLabel = "";
        public Ui.Spring kick = new Ui.Spring(0, 300, .32f); public float flash, band, bandFrom, shake; public float seed = 3; public Random rnd = new Random();
        public float tiltX, tiltY, sx, sy;
        public Paint p = new Paint(), dig = Ui.text(Ui.display, 60, Ui.TXT, Paint.Align.LEFT);
        public Path path = new Path(); public RectF rf = new RectF();
        public DialView() { }

        /* Połowa szerokości obudowy podzielona tak, by opaska obejmowała cały wyświetlacz. */
        public virtual float radius() { return Math.Min(getWidth() * .43f, (getHeight() - lab()) * 1.62f); }
        public float lab() { return Ui.dp(30); }
        public float half() { return radius() * .285f; }
        public virtual float cy() { return lab() + (getHeight() - lab()) / 2f; }
        public virtual float topEdge() { return cy() - half(); }

        public virtual string fmt(long ms) { return Core.Led(ms); }
        public virtual void colors(int st) { a1 = a2 = st == OVER ? unchecked((int)0xFFFF2B3F) : th[0]; }
        public void theme(int i) { th = Ui.THEMES[i]; colors(state); f1 = a1; f2 = a2; invalidate(); }
        public virtual void show(int st, string lb, string tm, bool hide) {
            long now = SystemClock.uptimeMillis(); f1 = Ui.mix(f1, a1, colT); f2 = Ui.mix(f2, a2, colT);
            colors(st);
            colT = 0; if (lb != label) { prevLabel = label; label = lb; labelAt = now; }
            bool cover = st == RUN || hide; if (cover != hidden) { hidden = cover; bandAt = now; bandFrom = band; if (!cover) { revealAt = now + 120; flash = 1; } else seed = (float)rnd.NextDouble() * 900; } else if (tm != time) revealAt = now;
            time = tm; state = st; stateAt = now; invalidate();
        }
        public void nudge() { shake = 1; invalidate(); }
        public Paint fill(Shader s) { p.setShader(s); p.setStyle(Paint.Style.FILL); p.setColor(-1); p.setStrokeCap(Paint.Cap.BUTT); return p; }
        public Paint stroke(Shader s, float w) { fill(s); p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(w); return p; }

        public override void onDraw(Canvas c) {
            long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.Min(.05f, (now - last) / 1000f); last = now; float t = now / 1000f, since = (now - stateAt) / 1000f;
            colT = Math.Min(1, colT + dt / .45f); kick.step(dt); flash = Math.Max(0, flash - dt * 1.7f); shake = Math.Max(0, shake - dt * 2.2f); sx += (tiltX - sx) * Math.Min(1, dt * 5); sy += (tiltY - sy) * Math.Min(1, dt * 5);
            float bt = Ui.cl((now - bandAt) / (hidden ? 520f : 430f)); band = hidden ? Ui.lerp(bandFrom, 1, Ui.ENTER.getInterpolation(bt)) : Ui.lerp(bandFrom, 0, bt);
            int c1 = Ui.mix(f1, a1, colT), c2 = Ui.mix(f2, a2, colT); float R = this.radius(), cx = getWidth() / 2f, cy = this.cy(), e = Ui.ENTER.getInterpolation(Ui.cl(entry)); 
            c.save(); c.translate((float) Math.Sin(shake * 34) * shake * Ui.dp(9), (1 - e) * -Ui.dp(26)); float z = 1 + .012f * kick.v, A = Ui.cl(entry * 1.6f); c.scale(z, z, cx, cy); float hw = R * 1.0f, hh = half(), rd = R * .055f, br = animated ? .5f + .5f * (float) Math.Sin(t * 1.3f) : .5f, lit = Ui.cl(1 - band * 1.6f);
            status(c, now, cx, lab() * .42f, c1, A);
            // światło cyfr na ścianie za wyświetlaczem
            rf.set(cx - hw, cy - hh, cx + hw, cy + hh); c.save(); c.translate(cx, cy); c.scale(1, .42f); float go = hw * 1.32f, ga = A * (.13f + .20f * lit + .03f * br + .34f * flash); fill(new RadialGradient(0, 0, go, new int[]{Ui.al(c1, ga), Ui.al(c1, ga * .8f), Ui.al(c1, ga * .25f), Ui.al(c1, 0)}, new float[]{0, .55f, .80f, 1}, Shader.TileMode.CLAMP)); c.drawCircle(0, 0, go, p); c.restore();
            // obudowa: czarny plastik, boczne zaślepki, uchwyt
            for (int i = 4; i > 0; i--) { fill(null); p.setColor(Ui.al(unchecked((int)0xFF000000), .16f * A)); float g0 = Ui.dp(3) * i; c.drawRoundRect(rf.left - g0 * .3f, rf.top + g0 * .6f, rf.right + g0 * .3f, rf.bottom + g0 * 1.5f, rd + g0, rd + g0, p); }
            fill(new LinearGradient(0, rf.top - R * .05f, 0, rf.top, unchecked((int)0xFF3B434D), unchecked((int)0xFF15191E), Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * A)); c.drawRoundRect(cx - R * .13f, rf.top - R * .038f, cx + R * .13f, rf.top + R * .05f, R * .02f, R * .02f, p);
            fill(new LinearGradient(0, rf.top, 0, rf.bottom, new int[]{unchecked((int)0xFF3C444F), unchecked((int)0xFF1D2228), unchecked((int)0xFF111418), unchecked((int)0xFF090B0E)}, new float[]{0, .12f, .6f, 1}, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * A)); c.drawRoundRect(rf, rd, rd, p);
            for (int i = -1; i < 2; i += 2) { float ex = cx + i * hw, ew = R * .062f; fill(new LinearGradient(ex, 0, ex - i * ew, 0, unchecked((int)0xFF0C0F13), unchecked((int)0xFF2A3038), Shader.TileMode.CLAMP)); p.setAlpha((int) (200 * A)); c.save(); path.reset(); path.addRoundRect(rf, rd, rd, Path.Direction.CW); c.clipPath(path); c.drawRect(Math.Min(ex, ex - i * ew), rf.top, Math.Max(ex, ex - i * ew), rf.bottom, p); fill(null); p.setColor(Ui.al(unchecked((int)0xFF000000), .75f * A)); c.drawRect(ex - i * ew - Ui.dp(.7f), rf.top, ex - i * ew + Ui.dp(.7f), rf.bottom, p); c.restore(); }
            stroke(new LinearGradient(0, rf.top, 0, rf.bottom, new int[]{Ui.al(-1, .55f * A), Ui.al(-1, .05f * A), Ui.al(c1, .28f * A)}, null, Shader.TileMode.CLAMP), Ui.dp(1.1f)); c.drawRoundRect(rf, rd, rd, p);
            // szyba i cyfry
            float gx = hw - R * .085f, gy = hh - R * .042f; RectF g = new RectF(cx - gx, cy - gy, cx + gx, cy + gy); fill(new LinearGradient(0, g.top, 0, g.bottom, Ui.mix(unchecked((int)0xFF000000), c1, .045f + .05f * lit), unchecked((int)0xFF010302), Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * A)); c.drawRoundRect(g, R * .02f, R * .02f, p); c.save(); path.reset(); path.addRoundRect(g, R * .02f, R * .02f, Path.Direction.CW); c.clipPath(path);
            if (flash > 0) { fill(new RadialGradient(cx, cy, gx, Ui.al(c1, .30f * flash * flash), Ui.al(c1, 0), Shader.TileMode.CLAMP)); c.drawRect(g, p); } leds(c, now, cx, cy, gx * 2, gy * 2, c1, A, lit);
            path.reset(); path.moveTo(g.left, g.top); path.lineTo(g.right, g.top); path.lineTo(g.right, g.top + gy * .42f); path.lineTo(g.left, g.top + gy * .95f); path.close(); fill(new LinearGradient(0, g.top, 0, g.top + gy, Ui.al(-1, .10f * A), Ui.al(-1, .015f * A), Shader.TileMode.CLAMP)); c.drawPath(path, p); c.restore();
            if (band > .001f && bt < 1 || band > .5f) blindfold(c, t, cx, cy, R, bt, c1, A);
            c.restore(); if (entry < 1 || since < 1.2f || shake > 0 || colT < 1 || bt < 1 || flash > 0) postInvalidateOnAnimation(); else if (animated) postInvalidateDelayed(state == RUN ? 16 : 66); else last = 0;
        }
        public static int[] SEG = {0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F};
        /* Cyfry siedmiosegmentowe z widocznymi zgaszonymi segmentami. Przy odsłonięciu szybko przeskakują i zatrzymują się po kolei. */
        public void leds(Canvas c, long now, float cx, float cy, float w, float h, int col, float A, float lit) {
            string s = time; float H = Math.Min(h * .80f, w * .186f), W = H * .56f, th = H * .158f, gap = H * .175f, cw = H * .24f, total = 6 * W + 3 * gap + 2 * (cw + gap * 2), x = cx - total / 2, age = (now - revealAt) / 1000f, y = cy - H / 2, b = th / 2, o = th * .12f, on = lit * (age < 0 ? 0 : 1); int di = 0;
            Path dark = new Path(), hot = new Path(), line = new Path(), core = new Path(); c.save(); c.translate(cx, cy); c.skew(-.09f, 0); c.translate(-cx, -cy);
            for (int i = 0; i < 8; i++) {
                if (i == 2 || i == 5) { x += gap * .10f; for (int j = -1; j < 2; j += 2) { RectF q = new RectF(x + cw / 2 - th * .62f, cy + j * H * .21f - th * .62f, x + cw / 2 + th * .62f, cy + j * H * .21f + th * .62f); if (lit > 0) for (int k = 8; k > 0; k--) { float g = th * .17f * k; fill(null); p.setColor(Ui.al(col, .032f * lit * A)); c.drawRoundRect(q.left - g, q.top - g, q.right + g, q.bottom + g, g, g, p); } fill(null); p.setColor(Ui.mix(Ui.al(col, .07f * A), Ui.al(Ui.mix(col, -1, .5f), A), lit)); c.drawRoundRect(q, th * .2f, th * .2f, p); } x += cw + gap * .9f; continue; }
                bool roll = age >= 0 && age < .22f + di * .075f; int v = roll ? (int) (Ui.noise(now / 26f, di * 5 + 1) * 9.99f) : (i < s.Length ? s[i] : '0') - '0', mask = on > 0 ? SEG[Math.Max(0, Math.Min(9, v))] : 0; float l = x + b, r = x + W - b, t = y + b, m = y + H / 2, d = y + H - b;
                for (int k = 0; k < 7; k++) { bool ho = k == 0 || k == 3 || k == 6, up = (mask >> k & 1) == 1; float x0 = k == 1 || k == 2 ? r : l, y0 = k == 0 || k == 1 || k == 5 ? t : k == 3 ? d : m, x1 = ho ? r : x0, y1 = ho ? y0 : k == 1 || k == 5 ? m : d; if (ho) { x0 += o; x1 -= o; } else { y0 += o; y1 -= o; }
                    Path q = up ? hot : dark; if (ho) { q.moveTo(x0, y0); q.lineTo(x0 + b, y0 - b); q.lineTo(x1 - b, y0 - b); q.lineTo(x1, y0); q.lineTo(x1 - b, y0 + b); q.lineTo(x0 + b, y0 + b); } else { q.moveTo(x0, y0); q.lineTo(x0 + b, y0 + b); q.lineTo(x0 + b, y1 - b); q.lineTo(x0, y1); q.lineTo(x0 - b, y1 - b); q.lineTo(x0 - b, y0 + b); } q.close();
                    if (up) { line.moveTo(x0, y0); line.lineTo(x1, y1); float z = b * .9f; if (ho) { core.moveTo(x0 + z, y0); core.lineTo(x1 - z, y1); } else { core.moveTo(x0, y0 + z); core.lineTo(x1, y1 - z); } } }
                x += W + gap; di++;
            }
            fill(null); p.setColor(Ui.al(col, .065f * A)); c.drawPath(dark, p);
            if (on > 0) { p.setStyle(Paint.Style.STROKE); p.setStrokeCap(Paint.Cap.ROUND); for (int k = 9; k > 0; k--) { p.setStrokeWidth(th * (.8f + .30f * k)); p.setColor(Ui.al(col, .040f * on * A * (1.25f - k / 12f))); c.drawPath(line, p); } fill(null); p.setColor(Ui.al(Ui.mix(col, -1, .16f), on * A)); c.drawPath(hot, p); p.setStyle(Paint.Style.STROKE); p.setStrokeCap(Paint.Cap.ROUND); p.setStrokeWidth(th * .34f); p.setColor(Ui.al(Ui.mix(col, -1, .72f), on * A * .9f)); c.drawPath(core, p); p.setStrokeCap(Paint.Cap.BUTT); }
            c.restore();
        }
        public void status(Canvas c, long now, float cx, float y, int col, float A) {
            float k = Ui.outE((now - labelAt) / 420f); bool hot = state != IDLE && state != STOP; for (int i = 0; i < 2; i++) { string s = i == 0 ? prevLabel : label; float a = (i == 0 ? 1 - Ui.cl(k * 1.6f) : k) * A; if (a <= 0 || s.Length == 0) continue; Paint q = Ui.text(Ui.bold, 15, 0, Paint.Align.LEFT); q.setLetterSpacing(.18f); float w = q.measureText(s), yy = y + (i == 0 ? -k : 1 - k) * Ui.dp(12), x = cx - w / 2 + Ui.dp(9); q.setColor(Ui.al(hot ? Ui.mix(col, -1, .25f) : Ui.TXT, a)); c.drawText(s, x, Ui.cap(q, yy), q); fill(null); float dx = x - Ui.dp(14); int dc = state == RUN ? Ui.CORAL : col; for (int j = 3; j > 0; j--) { p.setColor(Ui.al(dc, .13f * a)); c.drawCircle(dx, yy, Ui.dp(3.5f + 2.6f * j), p); } p.setColor(Ui.al(Ui.mix(dc, -1, .3f), a)); c.drawCircle(dx, yy, Ui.dp(3.5f), p); }
        }
        /* Opaska jak na ikonie: materiał z fałdami, niebieskim światłem na krawędzi, węzłem i końcami poruszanymi wiatrem. */
        public void blindfold(Canvas c, float t, float cx, float cy, float R, float bt, int col, float A) {
            float ox, rot, a = A; if (hidden) { float k = Ui.ENTER.getInterpolation(bt); ox = (1 - Math.Max(bandFrom, k)) * R * 2.7f; rot = (1 - k) * 9; } else { float k = Ui.in3(bt) * .55f + bt * bt * .45f; ox = -k * R * 3.1f; rot = -k * 16; a *= 1 - Ui.ss(.75f, 1, bt); }
            float w1 = animated ? Ui.noise(t * .8f, seed + 40) - .5f : 0, w2 = animated ? Ui.noise(t * 1.1f, seed + 60) - .5f : 0; float mo = Math.Abs(1 - 2 * Ui.cl(bt)) < 1 && bt < 1 ? (1 - bt) : 0;
            c.save(); c.translate(cx + ox + sx * R * .02f, cy + R * .02f + (hidden ? 0 : -bt * R * .25f)); c.rotate(rot - 3f + w1 * 1.4f); float L = -R * 1.035f, Q = R * .955f;
            // końce opaski: dwie wstążki z wcięciem, poruszane niezależnie
            for (int i = 1; i >= 0; i--) { float s = (i == 0 ? w1 : w2) * R, ex = R * (i == 0 ? 1.17f : 1.10f), ey = i == 0 ? -R * .31f + s * .14f : R * .50f + s * .16f, wd = R * (i == 0 ? .105f : .12f), nx = i == 0 ? .75f : .95f, ny = i == 0 ? .66f : -.25f; path.reset(); path.moveTo(Q, i == 0 ? -R * .05f : R * .0f); path.cubicTo(Q + R * .06f, ey * .35f - R * .02f, ex - nx * wd - R * .03f, ey * .75f, ex - nx * wd, ey - ny * wd); path.lineTo(ex - R * .035f, ey + (i == 0 ? R * .055f : -R * .045f)); path.lineTo(ex + nx * wd * .55f, ey + ny * wd * 1.1f); path.cubicTo(ex + nx * wd * .5f, ey * .7f, Q + R * .17f, ey * .30f + R * .06f, Q, R * (i == 0 ? .05f : .10f)); path.close();
                fill(new LinearGradient(Q - R * .02f, 0, ex, ey, new int[]{unchecked((int)0xFF0A0E1A), unchecked((int)0xFF36436A), unchecked((int)0xFF161D33)}, null, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * a)); c.drawPath(path, p); stroke(new LinearGradient(Q, 0, ex, ey, Ui.al(Ui.CYAN, .15f * a), Ui.al(Ui.mix(Ui.CYAN, col, .2f), .75f * a), Shader.TileMode.CLAMP), Ui.dp(1)); c.drawPath(path, p); }
            c.save(); path.reset(); path.addCircle(-ox, -R * .02f, R, Path.Direction.CW); c.clipPath(path);
            for (int i = 4; i > 0; i--) { cloth(L, Q, R, R * .020f * i); fill(null); p.setColor(Ui.al(unchecked((int)0xFF000000), .13f * a)); c.save(); c.translate(0, R * .022f * i); c.drawPath(path, p); c.restore(); }
            c.restore();
            cloth(L, Q, R, 0); fill(new LinearGradient(0, -R * .28f, R * .06f, R * .28f, new int[]{unchecked((int)0xFF414F78), unchecked((int)0xFF2B3556), unchecked((int)0xFF1B2238), unchecked((int)0xFF0C1020)}, new float[]{0, .28f, .62f, 1}, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * a)); c.drawPath(path, p);
            c.save(); c.clipPath(path);
            // fałdy rozchodzą się wachlarzem od węzła: cień i światło po przeciwnych stronach
            float[][] f = new float[][]{new float[]{-.10f, -.245f, -.05f, .050f, 1.0f}, new float[]{-.055f, -.115f, .05f, .070f, .92f}, new float[]{-.01f, .015f, -.055f, .055f, .66f}, new float[]{.03f, .115f, .06f, .075f, 1.0f}, new float[]{.075f, .235f, .02f, .050f, .80f}};
            foreach (float[] q in f) { float x1 = Ui.lerp(Q, L, q[4]), y0 = q[0] * R, y1 = q[1] * R + w1 * R * .015f, be = q[2] * R, th = q[3] * R; for (int j = 0; j < 2; j++) { float o = j == 0 ? 0 : -th * .42f, t2 = j == 0 ? th : th * .40f; Path v = new Path(); v.moveTo(Q, y0 + o * .4f); v.cubicTo(Ui.lerp(Q, x1, .33f), y0 + be + o, Ui.lerp(Q, x1, .68f), y1 - be * .7f + o, x1, y1 + o * .5f); v.cubicTo(Ui.lerp(Q, x1, .64f), y1 - be * .7f + o + t2, Ui.lerp(Q, x1, .30f), y0 + be + o + t2, Q, y0 + o * .4f); v.close(); fill(new LinearGradient(Q, 0, x1, 0, new int[]{j == 0 ? Ui.al(unchecked((int)0xFF02040A), .80f * a) : Ui.al(unchecked((int)0xFFB9CBFF), .34f * a), j == 0 ? Ui.al(unchecked((int)0xFF02040A), .52f * a) : Ui.al(unchecked((int)0xFFB9CBFF), .17f * a), j == 0 ? Ui.al(unchecked((int)0xFF02040A), .10f * a) : Ui.al(unchecked((int)0xFFB9CBFF), .02f * a)}, new float[]{0, .5f, 1}, Shader.TileMode.CLAMP)); c.drawPath(v, p); } }
            fill(new LinearGradient(L, 0, Q, 0, new int[]{Ui.al(unchecked((int)0xFF03050B), .70f * a), Ui.al(unchecked((int)0xFF03050B), .08f * a), 0, Ui.al(unchecked((int)0xFF03050B), .10f * a), Ui.al(unchecked((int)0xFF03050B), .62f * a)}, new float[]{0, .16f, .45f, .80f, 1}, Shader.TileMode.CLAMP)); c.drawRect(L - R * .1f, -R * .5f, Q + R * .1f, R * .5f, p); c.restore();
            // światło na górnej i dolnej krawędzi, jak na ikonie
            for (int j = 0; j < 2; j++) { path.reset(); float g = j == 0 ? -1 : 1; if (j == 0) top(L, Q, R, 0, true); else bottom(L, Q, R, 0); int ec = j == 0 ? Ui.CYAN : Ui.mix(unchecked((int)0xFF3D6BFF), col, .4f); for (int i = 3; i >= 0; i--) { float ea = (i == 0 ? .95f : .11f) * a * (j == 0 ? 1 : .6f); stroke(new LinearGradient(L, 0, Q, 0, new int[]{Ui.al(ec, .15f * ea), Ui.al(ec, ea), Ui.al(ec, .35f * ea)}, new float[]{0, .5f, 1}, Shader.TileMode.CLAMP), Ui.dp(1.2f) + i * i * Ui.dp(1.2f)); c.drawPath(path, p); } }
            // węzeł
            path.reset(); path.moveTo(Q - R * .065f, -R * .115f); path.cubicTo(Q - R * .02f, -R * .165f, Q + R * .065f, -R * .14f, Q + R * .075f, -R * .06f); path.cubicTo(Q + R * .095f, R * .02f, Q + R * .075f, R * .12f, Q + R * .015f, R * .145f); path.cubicTo(Q - R * .05f, R * .16f, Q - R * .085f, R * .11f, Q - R * .080f, R * .03f); path.cubicTo(Q - R * .075f, -R * .03f, Q - R * .09f, -R * .08f, Q - R * .065f, -R * .115f); path.close(); fill(new LinearGradient(Q - R * .08f, -R * .14f, Q + R * .08f, R * .15f, new int[]{unchecked((int)0xFF53628F), unchecked((int)0xFF252E4C), unchecked((int)0xFF0B0F1D)}, null, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * a)); c.drawPath(path, p); stroke(new LinearGradient(0, -R * .15f, 0, R * .15f, Ui.al(Ui.CYAN, .9f * a), Ui.al(Ui.CYAN, .12f * a), Shader.TileMode.CLAMP), Ui.dp(1.1f)); c.drawPath(path, p); path.reset(); path.moveTo(Q - R * .045f, -R * .07f); path.cubicTo(Q, -R * .02f, Q + R * .01f, R * .05f, Q - R * .02f, R * .11f); path.moveTo(Q + R * .01f, -R * .09f); path.cubicTo(Q + R * .045f, -R * .03f, Q + R * .045f, R * .04f, Q + R * .02f, R * .09f); stroke(null, R * .013f); p.setStrokeCap(Paint.Cap.ROUND); p.setColor(Ui.al(unchecked((int)0xFF02040A), .55f * a)); c.drawPath(path, p);
            if (state == SAFE) { dig.setTextSize(R * .27f); dig.setLetterSpacing(.12f); dig.setTextAlign(Paint.Align.CENTER); dig.setColor(Ui.al(unchecked((int)0xFF04060D), .8f * a)); c.drawText("???", R * .012f, Ui.cap(dig, -R * .01f) + R * .014f, dig); dig.setColor(Ui.al(Ui.mix(col, -1, .35f), .95f * a)); c.drawText("???", 0, Ui.cap(dig, -R * .01f), dig); dig.setTextAlign(Paint.Align.LEFT); dig.setLetterSpacing(0); }
            c.restore();
        }
        public void top(float L, float Q, float R, float g, bool move) { if (move) path.moveTo(L, -R * .235f - g); path.cubicTo(L * .70f, -R * .315f - g, L * .25f, -R * .245f - g, R * .12f, -R * .262f - g); path.cubicTo(Q * .45f, -R * .272f - g, Q * .80f, -R * .20f - g, Q, -R * .125f - g * .5f); }
        public void bottom(float L, float Q, float R, float g) { path.moveTo(Q, R * .125f + g * .5f); path.cubicTo(Q * .82f, R * .20f + g, Q * .50f, R * .235f + g, R * .15f, R * .245f + g); path.cubicTo(L * .20f, R * .262f + g, L * .62f, R * .305f + g, L * .985f, R * .235f + g); }
        /* Kształt opaski: szeroka po lewej, zebrana przy węźle, z lekko falującą krawędzią. */
        public void cloth(float L, float Q, float R, float g) { path.reset(); top(L, Q, R, g, true); path.lineTo(Q, R * .125f + g * .5f); path.cubicTo(Q * .82f, R * .20f + g, Q * .50f, R * .235f + g, R * .15f, R * .245f + g); path.cubicTo(L * .20f, R * .262f + g, L * .62f, R * .305f + g, L * .985f, R * .235f + g); path.cubicTo(L * 1.03f, R * .08f, L * 1.035f, -R * .10f, L, -R * .235f - g); path.close(); }
        public Action hold; System.Windows.Threading.DispatcherTimer timer;
        protected override void Down(System.Windows.Point q) { if (hold == null) return; if (timer == null) { timer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(550) }; timer.Tick += (a, b) => { timer.Stop(); if (IsMouseCaptured) { ReleaseMouseCapture(); if (hold != null) hold(); } }; } timer.Start(); }
        protected override void Up(bool inside) { if (timer != null) timer.Stop(); }
    }
    /* Tarcza stopera z wersji 9. Opaskę i logikę odsłaniania dzieli z wyświetlaczem LED. Ruch podczas liczenia jest celowo nieregularny. */
    public class WatchView : DialView {
        public Ui.Spring press = new Ui.Spring(0, 620, .62f), run = new Ui.Spring(0, 60, 1f); public float[] ang = new float[3]; public bool mono; public Paint lab = Ui.text(Ui.bold, 12, Ui.TXT2, Paint.Align.LEFT), unit = Ui.text(Ui.medium, 13, Ui.TXT3, Paint.Align.CENTER);
        public WatchView() { time = "0.00"; colors(IDLE); f1 = a1; f2 = a2; }
        public override float radius() { return Math.Min(getWidth() / 2.36f, getHeight() / 2.42f); }
        public override float cy() { return getHeight() / 2f + radius() * .09f; }
        public override float topEdge() { return cy() - radius() * .52f; }
        public override string fmt(long ms) { return Core.Clock(ms); }
        /* Z dużym przyciskiem trzyma jeden kolor, z klasycznym zmienia go razem ze stanem. */
        public override void colors(int st) { if (st == OVER) { a1 = Ui.CORAL; a2 = unchecked((int)0xFFFF1F5A); } else if (mono) { a1 = th[0]; a2 = Ui.mix(th[0], th[2], .35f); } else if (st == RUN) { a1 = Ui.CORAL; a2 = Ui.CORAL2; } else if (st == STOP) { a1 = Ui.AMBER; a2 = Ui.AMBER2; } else { a1 = th[1]; a2 = th[2]; } }
        public override void show(int st, string lb, string tm, bool hide) { base.show(st, lb, tm, hide); run.to = st == RUN ? 1 : 0; }

        public override void onDraw(Canvas c) {
            long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.Min(.05f, (now - last) / 1000f); last = now; float t = now / 1000f, since = (now - stateAt) / 1000f;
            colT = Math.Min(1, colT + dt / .45f); press.step(dt); run.step(dt); kick.step(dt); flash = Math.Max(0, flash - dt * 1.7f); shake = Math.Max(0, shake - dt * 2.2f); sx += (tiltX - sx) * Math.Min(1, dt * 5); sy += (tiltY - sy) * Math.Min(1, dt * 5);
            float bt = Ui.cl((now - bandAt) / (hidden ? 520f : 430f)); band = hidden ? Ui.lerp(bandFrom, 1, Ui.ENTER.getInterpolation(bt)) : Ui.lerp(bandFrom, 0, bt);
            int c1 = Ui.mix(f1, a1, colT), c2 = Ui.mix(f2, a2, colT); float R = this.radius(), cx = getWidth() / 2f, cy = this.cy(), e = Ui.ENTER.getInterpolation(Ui.cl(entry)); float rv = run.v;
            c.save(); c.translate((float) Math.Sin(shake * 34) * shake * Ui.dp(9), 0); float z = (1 - .018f * press.v + .02f * kick.v) * Ui.lerp(1.22f, 1, e); c.scale(z, z, cx, cy); float A = Ui.cl(entry * 1.6f);
            float breathe = animated ? .5f + .5f * (float) Math.Sin(t * 1.3f) : .5f; if (rv > .01f) breathe = Ui.lerp(breathe, animated ? Ui.noise(t * 1.4f, seed) : .5f, Ui.cl(rv));

            // poświata pierścienia
            float rr = R * .925f, go = R * 1.36f, ga = A * (.40f + .16f * breathe + .44f * flash) * Ui.lerp(1, .62f, Ui.cl(rv)); c.save(); c.mask(new RadialGradient(cx, cy, go, new int[]{0, 0, Ui.al(-1, ga), Ui.al(-1, ga * .42f), Ui.al(-1, ga * .12f), 0}, new float[]{0, .60f, .70f, .78f, .88f, 1}, Shader.TileMode.CLAMP)); fill(new LinearGradient(0, cy - R, 0, cy + R, c1, c2, Shader.TileMode.CLAMP)); c.drawCircle(cx, cy, go, p); c.restore();
            crown(c, cx, cy, R, c1, c2, A);
            // cień i koperta
            fill(new RadialGradient(cx, cy + R * .16f, R * 1.16f, new int[]{Ui.al(unchecked((int)0xFF000000), .75f * A), Ui.al(unchecked((int)0xFF000000), .6f * A), 0}, new float[]{0, .82f, 1}, Shader.TileMode.CLAMP)); c.drawCircle(cx, cy + R * .16f, R * 1.16f, p);
            fill(new LinearGradient(cx - R * .4f, cy - R, cx + R * .4f, cy + R, new int[]{Ui.mix(unchecked((int)0xFF2B374D), c1, .05f), unchecked((int)0xFF141B29), unchecked((int)0xFF070A11)}, null, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * A)); c.drawCircle(cx, cy, R, p);
            stroke(new LinearGradient(cx - R * .5f, cy - R, cx + R * .5f, cy + R, new int[]{Ui.al(-1, .5f * A), Ui.al(-1, .06f * A), Ui.al(c2, .30f * A)}, null, Shader.TileMode.CLAMP), Ui.dp(1.2f)); c.drawCircle(cx, cy, R - Ui.dp(.6f), p);
            // kanał pierścienia i światło
            stroke(null, R * .066f); p.setColor(Ui.al(unchecked((int)0xFF04060A), A)); c.drawCircle(cx, cy, rr, p); rf.set(cx - rr, cy - rr, cx + rr, cy + rr);
            float full = 1 - .93f * Ui.cl(rv), ring = Ui.ss(.1f, 1, entry); stroke(new LinearGradient(0, cy - rr, 0, cy + rr, Ui.al(c1, A * full), Ui.al(c2, A * full), Shader.TileMode.CLAMP), R * .030f); p.setStrokeCap(Paint.Cap.ROUND); if (ring >= 1) c.drawCircle(cx, cy, rr, p); else c.drawArc(rf, -90, 359.9f * ring, false, p);
            if (rv > .02f) for (int i = 0; i < 3; i++) {
                if (animated) ang[i] += dt * (30 + 300 * (float) Math.Pow(Ui.noise(t * (.55f + .13f * i), seed + i * 17), 2)) * (i == 1 ? -1 : 1); float len = 26 + 70 * Ui.noise(t * .6f, seed + i * 7 + 3), ar = Ui.cl(rv) * A;
                int ac = i == 1 ? c2 : c1; float q0 = (float) Ui.rad(ang[i]), q1 = (float) Ui.rad(ang[i] + len); LinearGradient sg = new LinearGradient(cx + (float) Math.Cos(q0) * rr, cy + (float) Math.Sin(q0) * rr, cx + (float) Math.Cos(q1) * rr, cy + (float) Math.Sin(q1) * rr, Ui.al(ac, i == 1 ? .9f * ar : 0), Ui.al(ac, i == 1 ? 0 : .9f * ar), Shader.TileMode.CLAMP); stroke(sg, R * .030f); c.drawArc(rf, ang[i] + .2f, len - .4f, false, p);
                float hd = (float) Ui.rad(ang[i] + (i == 1 ? 0 : len)); fill(null); p.setColor(Ui.al(Ui.mix(i == 1 ? c2 : c1, -1, .55f), ar)); c.drawCircle(cx + (float) Math.Cos(hd) * rr, cy + (float) Math.Sin(hd) * rr, R * .021f, p);
            }
            // podziałka: spokojna fala w spoczynku, nieregularne iskrzenie podczas liczenia
            for (int i = 0; i < 60; i++) {
                bool big = i % 5 == 0; float inn = Ui.cl(entry * 2.4f - i * .02f), wave = animated ? (float) Math.Pow(Math.Max(0, Math.Cos((i / 60f - t * .07f) * 2 * Math.PI)), 14) : 0, spark = Ui.noise(t * 2.6f, seed + i * 3.7f); spark = spark * spark * spark; float b = Ui.lerp((big ? .55f : .22f) + .55f * wave, (big ? .30f : .12f) + 1.1f * spark, Ui.cl(rv)) + flash * .5f;
                double g = i / 60.0 * 2 * Math.PI; float s = (float) Math.Sin(g), q = -(float) Math.Cos(g), r0 = R * .83f, r1 = r0 - R * (big ? .075f : .038f) * inn; stroke(null, Ui.dp(big ? 2.2f : 1.3f)); p.setStrokeCap(Paint.Cap.ROUND); p.setColor(Ui.al(Ui.mix(unchecked((int)0xFFDCE8FF), Ui.mix(c1, c2, (1 + s) / 2), Ui.cl(.35f + wave + spark * rv)), b * inn * A)); c.drawLine(cx + s * r0, cy + q * r0, cx + s * r1, cy + q * r1, p);
            }
            // szkło tarczy z paralaksą
            float ri = R * .715f; fill(new RadialGradient(cx - R * .1f + sx * R * .05f, cy - ri * .75f + sy * R * .05f, ri * 1.9f, new int[]{Ui.mix(unchecked((int)0xFF1A2438), c1, .07f + .12f * flash), unchecked((int)0xFF0B1019), unchecked((int)0xFF05070C)}, new float[]{0, .55f, 1}, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * A)); c.drawCircle(cx, cy, ri, p);
            stroke(new LinearGradient(cx, cy - ri, cx, cy + ri, new int[]{Ui.al(unchecked((int)0xFF000000), .85f * A), Ui.al(-1, .02f * A), Ui.al(-1, .20f * A)}, null, Shader.TileMode.CLAMP), Ui.dp(1.5f)); c.drawCircle(cx, cy, ri, p);
            if (flash > 0) { fill(new RadialGradient(cx, cy, ri, Ui.al(c1, .34f * flash * flash), Ui.al(c1, 0), Shader.TileMode.CLAMP)); c.drawCircle(cx, cy, ri, p); }
            drawLabel(c, now, cx, cy - R * .40f, R, c1, A); digits(c, now, cx, cy, R, c1, A);
            // odbicie światła
            c.save(); path.reset(); path.addCircle(cx, cy, ri - Ui.dp(2), Path.Direction.CW); c.clipPath(path); path.reset(); path.addCircle(cx + sx * R * .06f, cy - ri * 1.34f + sy * R * .05f, ri * 1.25f, Path.Direction.CW); fill(new LinearGradient(0, cy - ri, 0, cy - ri * .1f, Ui.al(-1, .085f * A), Ui.al(-1, .008f * A), Shader.TileMode.CLAMP)); c.drawPath(path, p); c.restore();
            if (band > .001f && bt < 1 || band > .5f) blindfold(c, t, cx, cy, R, bt, c1, A);
            c.restore(); if (entry < 1 || since < 2 || colT < 1 || bt < 1 || flash > 0 || press.v > .001f || shake > 0) postInvalidateOnAnimation(); else if (animated) postInvalidateDelayed(state == RUN ? 16 : 33); else last = 0;
        }
        public void crown(Canvas c, float cx, float cy, float R, int c1, int c2, float A) {
            float d = R * .045f * Ui.cl(press.v);
            for (int i = 0; i < 2; i++) { c.save(); if (i == 1) c.rotate(41, cx, cy); float w = R * (i == 0 ? .115f : .07f), y = cy - R * (i == 0 ? 1.165f : 1.10f) + (i == 0 ? d : 0);
                fill(new LinearGradient(cx - w, 0, cx + w, 0, new int[]{unchecked((int)0xFF0C111B), unchecked((int)0xFF4A5A78), unchecked((int)0xFF1A2232)}, null, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * A)); c.drawRect(cx - w * .62f, y, cx + w * .62f, cy - R * .97f, p);
                rf.set(cx - w, y - R * (i == 0 ? .075f : .035f), cx + w, y + R * (i == 0 ? .055f : .045f)); fill(new LinearGradient(0, rf.top, 0, rf.bottom, new int[]{Ui.mix(c1, -1, .45f), Ui.mix(c1, c2, .5f), Ui.mix(c2, unchecked((int)0xFF000000), .55f)}, null, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * A * (i == 0 ? 1 : .8f))); c.drawRoundRect(rf, R * .035f, R * .035f, p); c.restore(); }
        }
        public void drawLabel(Canvas c, long now, float cx, float y, float R, int col, float A) {
            float k = Ui.outE((now - labelAt) / 420f); lab.setTextSize(R * .088f); if (k < 1 && prevLabel.Length > 0) tracked(c, prevLabel, cx, y - k * R * .10f, Ui.al(Ui.TXT2, (1 - k) * A), R); bool hot = state == HIT || state == SAFE || state == OVER || state == RUN; tracked(c, label, cx, y + (1 - k) * R * .10f, Ui.al(hot ? Ui.mix(col, -1, .15f) : Ui.TXT2, k * A), R);
        }
        public void tracked(Canvas c, string s, float cx, float y, int col, float R) { lab.setLetterSpacing(.16f); float w = lab.measureText(s), max = R * 1.08f; if (w > max) { lab.setTextSize(lab.getTextSize() * max / w); w = max; } lab.setColor(col); c.drawText(s, cx - w / 2 + lab.getTextSize() * .08f, Ui.cap(lab, y), lab); lab.setTextSize(R * .088f); }
        public void digits(Canvas c, long now, float cx, float cy, float R, int col, float A) {
            if (band > .97f) return; string s = time; dig.setTextSize(R * .50f); float w = dig.measureText(s), max = R * 1.16f; if (w > max) { dig.setTextSize(dig.getTextSize() * max / w); w = max; } float x = cx - w / 2, bas = Ui.cap(dig, cy + R * .015f), age = (now - revealAt) / 1000f; int main = state == HIT || state == OVER ? Ui.mix(col, -1, .25f) : Ui.TXT;
            for (int i = 0; i < s.Length; i++) {
                string ch = s.Substring(i, 1); float cw = dig.measureText(ch), k = age > 5 ? 1 : Ui.outE((age - i * .045f) / .55f); bool roll = char.IsDigit(ch[0]) && age < .16f + i * .07f && age >= 0; string d = roll ? ((int) (Ui.noise(now / 28f, i * 5) * 9.99f)).ToString() : ch;
                int cc = roll ? Ui.mix(col, -1, .2f) : i > s.IndexOf('.') && s.IndexOf('.') >= 0 ? Ui.mix(main, col, state == IDLE ? .0f : .35f) : main; dig.setColor(Ui.al(cc, k * A * Ui.cl(1 - band * 1.4f) * (state == IDLE ? .95f : 1))); c.drawText(d, x, bas + (1 - k) * R * .13f, dig); x += cw; }
            unit.setTextSize(R * .092f); unit.setColor(Ui.al(Ui.TXT3, A * Ui.cl(1 - band * 2) * Ui.cl(age * 3))); c.drawText(s.IndexOf(':') >= 0 ? "minuty : sekundy" : "sekundy", cx, Ui.cap(unit, cy + R * .37f), unit);
        }
        protected override bool Inside(System.Windows.Point q) { if (tap == null) return base.Inside(q); double dx = q.X - ActualWidth / 2, dy = q.Y - this.cy(), r = this.radius(); return dx * dx + dy * dy <= r * r; }
        protected override void Down(System.Windows.Point q) { if (tap == null) { base.Down(q); return; } press.to = 1; tap(); }
        protected override void Up(bool inside) { base.Up(inside); press.to = 0; invalidate(); }
    }
    /*
     * Wielki podświetlany przycisk, taki jak w timerach z TikToka: czarna podstawa i świecąca kopuła, która naprawdę się zapada.
     * Reaguje w chwili uderzenia. Uderzenie całą dłonią (kilka palców naraz) liczy się jako jedno.
     */
    public class DomeView : View {
        public int[] th = Ui.THEMES[0]; public const long BOUNCE = 170;
        public string text = "START", old = ""; public bool off, ambient = true, held; public float tt = 1, entry = 1, flash, wave = 1; public long last, hitAt = -9999; public Action down, up; public float tiltX, tiltY, sx, sy;
        public Ui.Spring press = new Ui.Spring(0, 1500, .55f), dim = new Ui.Spring(0, 90, 1); public Paint p = new Paint(); public Path path = new Path();
        public DomeView() { }
        public float radius() { return Math.Min(getWidth() / 2.10f, getHeight() / 2.16f); }
        public float cy() { return getHeight() / 2f - radius() * .035f; }
        public void set(string s, bool dead) { if (s != text) { old = text; text = s; tt = 0; } off = dead; dim.to = dead ? 1 : 0; invalidate(); }

        public Paint f(Shader s) { p.setStyle(Paint.Style.FILL); p.setShader(s); p.setColor(-1); return p; }
        public void disc(Canvas c, float x, float y, float r, Shader s, float a) { f(s); p.setAlpha((int) (255 * Ui.cl(a))); c.drawCircle(x, y, r, p); }
        public void ring(Canvas c, float x, float y, float r, float w, Shader s, float a) { f(s); p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(w); p.setAlpha((int) (255 * Ui.cl(a))); c.drawCircle(x, y, r, p); }
        public static Shader v(float y0, float y1, params int[] col) { return new LinearGradient(0, y0, 0, y1, col, null, Shader.TileMode.CLAMP); }

        public override void onDraw(Canvas c) {
            long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.Min(.05f, (now - last) / 1000f), t = now / 1000f; last = now; bool m = press.step(dt) | dim.step(dt); tt = Math.Min(1, tt + dt / .3f); flash = Math.Max(0, flash - dt * 2.6f); wave = Math.Min(1, wave + dt / .6f); sx += (tiltX - sx) * Math.Min(1, dt * 5); sy += (tiltY - sy) * Math.Min(1, dt * 5);
            float R = this.radius(), x = getWidth() / 2f, y = cy(), e = Ui.ENTER.getInterpolation(Ui.cl(entry)), A = Ui.cl(entry * 1.8f), k = Math.Max(-.12f, Math.Min(1.12f, press.v)), d = Ui.cl(dim.v), on = 1 - d, br = ambient ? .5f + .5f * (float) Math.Sin(t * 1.5f) : .5f;
            c.save(); float z = Ui.lerp(.82f, 1, e); c.scale(z, z, x, y); int led = Ui.mix(th[0], unchecked((int)0xFF7A1024), d), hot = Ui.mix(Ui.mix(th[0], -1, .93f), unchecked((int)0xFFB23A4E), d);
            // zielone światło na blacie
            float g = R * 1.42f, ga = A * (.36f + .07f * br + .34f * flash + .12f * Ui.cl(k)) * Ui.lerp(1, .25f, d); disc(c, x, y + R * .03f, g, new RadialGradient(x, y + R * .03f, g, new int[]{Ui.al(led, ga), Ui.al(led, ga), Ui.al(led, ga * .36f), Ui.al(led, ga * .10f), Ui.al(led, 0)}, new float[]{0, .66f, .78f, .90f, 1}, Shader.TileMode.CLAMP), 1);
            if (wave < 1) { float ww = Ui.outE(wave); p.setShader(null); for (int i = 3; i > 0; i--) { p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(Ui.dp(1.6f) * i * i); p.setColor(Ui.al(led, A * .30f / i * (1 - wave) * (1 - wave))); c.drawCircle(x, y, R * (1 + .30f * ww), p); } }
            // podstawa: cień, bok i górny kołnierz z czarnego plastiku
            disc(c, x, y + R * .13f, R * 1.09f, new RadialGradient(x, y + R * .13f, R * 1.09f, new int[]{unchecked((int)0xFF000000), unchecked((int)0xE6000000), 0}, new float[]{0, .88f, 1}, Shader.TileMode.CLAMP), A);
            disc(c, x, y + R * .062f, R, v(y - R, y + R * 1.06f, unchecked((int)0xFF171C22), unchecked((int)0xFF0A0C10), unchecked((int)0xFF020304)), A); ring(c, x, y + R * .062f, R - Ui.dp(.7f), Ui.dp(1.4f), v(y, y + R * 1.06f, 0, Ui.al(led, .10f), Ui.al(led, .22f * on + .08f)), A);
            disc(c, x, y, R, new LinearGradient(x - R * .5f, y - R, x + R * .4f, y + R, new int[]{unchecked((int)0xFF49525E), unchecked((int)0xFF20262E), unchecked((int)0xFF12161C), unchecked((int)0xFF0B0E12)}, new float[]{0, .28f, .65f, 1}, Shader.TileMode.CLAMP), A); ring(c, x, y, R - Ui.dp(.7f), Ui.dp(1.3f), new LinearGradient(x - R * .6f, y - R, x + R * .5f, y + R, new int[]{Ui.al(-1, .62f), Ui.al(-1, .08f), Ui.al(-1, .03f), Ui.al(-1, .16f)}, null, Shader.TileMode.CLAMP), A);
            // światło kopuły odbite od kołnierza
            disc(c, x, y, R * .985f, new RadialGradient(x, y, R * .985f, new int[]{0, 0, Ui.al(led, .55f * (on * .85f + .15f) * (1 + .5f * flash)), Ui.al(led, .06f), 0}, new float[]{0, .80f, .84f, .95f, 1}, Shader.TileMode.CLAMP), A);
            // gniazdo
            float rg = R * .845f; disc(c, x, y, rg, v(y - rg, y + rg, unchecked((int)0xFF000000), unchecked((int)0xFF050706), Ui.mix(unchecked((int)0xFF050706), led, .30f)), A);
            // kopuła: skok w dół przy naciśnięciu
            float rd = R * .80f, up = R * .085f * (1 - k), top = y - up + R * .012f; int side = Ui.mix(Ui.mix(led, unchecked((int)0xFF000000), .62f), led, .25f * flash); int n = Math.Max(1, (int) Math.Ceiling(up / Ui.dp(1.2f))); f(null); for (int i = 0; i <= n; i++) { float q = i / (float) n; p.setColor(Ui.al(Ui.mix(Ui.mix(side, unchecked((int)0xFF000000), .45f), side, q), A)); c.drawCircle(x, Ui.lerp(y + R * .012f, top, q), rd, p); }
            float I = (.86f + .05f * br + .22f * flash + .10f * Ui.cl(k)); int mid = Ui.mix(led, unchecked((int)0xFF000000), Ui.cl(.96f - I)), edge = Ui.mix(led, Ui.mix(led, unchecked((int)0xFF000000), .86f), .52f - .18f * flash);
            disc(c, x, top, rd, new RadialGradient(x - rd * .04f, top - rd * .05f, rd * 1.05f, new int[]{Ui.mix(mid, hot, .62f + .30f * flash), Ui.mix(mid, hot, .30f + .3f * flash), mid, Ui.mix(mid, edge, .55f), edge}, new float[]{0, .26f, .55f, .84f, 1}, Shader.TileMode.CLAMP), A);
            // diody widoczne przez mleczny plastik
            c.save(); path.reset(); path.addCircle(x, top, rd, Path.Direction.CW); c.clipPath(path);
            for (int i = 0; i < 7; i++) { double an = i * Math.PI / 3 + .35; float rr = i == 6 ? 0 : rd * .33f, lx = x + (float) Math.Cos(an) * rr + sx * rd * .03f, ly = top + (float) Math.Sin(an) * rr + sy * rd * .03f, lr = rd * (i == 6 ? .34f : .27f); f(new RadialGradient(lx, ly, lr, new int[]{Ui.al(hot, (.50f + .4f * flash) * (on * .85f + .15f)), Ui.al(hot, .16f * on), Ui.al(hot, 0)}, new float[]{0, .45f, 1}, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * A)); c.drawCircle(lx, ly, lr, p); }
            // wypukłość: cień u dołu, miękki blask u góry
            f(v(top + rd * .25f, top + rd, 0, Ui.al(Ui.mix(led, unchecked((int)0xFF000000), .88f), .42f))); p.setAlpha((int) (255 * A)); c.drawCircle(x, top, rd, p); if (k > 0) disc(c, x, top, rd, new RadialGradient(x, top + rd * .10f, rd * 1.02f, new int[]{0, 0, Ui.al(Ui.mix(led, unchecked((int)0xFF000000), .93f), .62f * Ui.cl(k))}, new float[]{0, .78f, 1}, Shader.TileMode.CLAMP), A);
            path.reset(); path.addOval(x - rd * .70f + sx * rd * .07f, top - rd * .955f + sy * rd * .05f, x + rd * .70f + sx * rd * .07f, top - rd * .26f + sy * rd * .05f, Path.Direction.CW); f(v(top - rd * .955f, top - rd * .26f, Ui.al(-1, .60f * (1 - .45f * Ui.cl(k)) * Ui.lerp(1, .3f, d)), Ui.al(-1, .10f), Ui.al(-1, 0))); p.setAlpha((int) (255 * A)); c.drawPath(path, p); c.restore();
            ring(c, x, top, rd - Ui.dp(1), Ui.dp(1.6f), v(top - rd, top + rd, Ui.al(-1, .75f * Ui.lerp(1, .35f, d)), Ui.al(-1, .08f), Ui.al(led, .55f)), A);
            // napis wytłoczony w kopule
            float w = Ui.ENTER.getInterpolation(tt); if (tt < 1) label(c, old, x, top - w * rd * .16f, rd, 1 - Ui.cl(w * 1.7f), d); label(c, text, x, top + (1 - w) * rd * .16f, rd, w * A, d); c.restore();
            if (m || tt < 1 || flash > 0 || wave < 1 || entry < 1 || false) postInvalidateOnAnimation(); else if (ambient && !off) postInvalidateDelayed(50); else last = 0;
        }
        public void label(Canvas c, string s, float x, float y, float rd, float a, float d) { if (a <= 0) return; Paint q = Ui.text(Ui.bold, 10, 0, Paint.Align.CENTER); q.setTextSize(rd * .34f); q.setLetterSpacing(.05f); float w = q.measureText(s), mx = rd * 1.36f; if (w > mx) q.setTextSize(q.getTextSize() * mx / w); y += rd * .05f; float o = q.getTextSize() * .030f, b = Ui.cap(q, y); q.setColor(Ui.al(-1, .55f * a * (1 - .8f * d))); c.drawText(s, x, b + o, q); q.setColor(Ui.al(Ui.mix(Ui.mix(th[0], unchecked((int)0xFF000000), .84f), unchecked((int)0xFFE4A3AE), d), .92f * a)); c.drawText(s, x, b, q); }
        protected override bool Inside(System.Windows.Point p) { double dx = p.X - ActualWidth / 2, dy = p.Y - this.cy(), r = this.radius() * 1.04; return dx * dx + dy * dy <= r * r; }
        public void strike() { held = true; press.to = 1; press.vel = Math.Max(press.vel, 28); if (!off) { flash = 1; wave = 0; } if (down != null) down(); invalidate(); }
        public void release() { if (held && up != null) up(); held = false; press.to = 0; invalidate(); }
        protected override void Down(System.Windows.Point p) { strike(); if (tap != null) tap(); }
        protected override void Up(bool inside) { release(); }
    }
    /* Karta pod tarczą: tryb, cel, wynik i wskaźnik celności. Nigdy nie zdradza czasu, gdy jest ukryty. */
    public class InfoCard : View {
        public class Data { public string[][] metrics = new string[0][], lines = new string[0][]; public int metricCol = Ui.TXT, tint = Ui.CYAN; public string title = ""; public bool gauge, chips; public float diff, tol; }
        public Data cur = new Data(), old; public float t = 1, entry = 1; public long last; public Ui.Spring needle = new Ui.Spring(0, 90, .42f); public RectF r = new RectF(); public Paint p = new Paint();
        public InfoCard() { }
        public void show(Data n) { old = cur; cur = n; t = 0; if (n.gauge) { needle.set(n.diff >= 0 ? 1.1f : -1.1f); float range = Math.Max(Math.Max(n.tol * 4, 100), Math.Abs(n.diff) * 1.18f); needle.to = n.diff / range; } invalidate(); }
        public override void onDraw(Canvas c) {
            long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.Min(.05f, (now - last) / 1000f); last = now; t = Math.Min(1, t + dt / .5f); bool m = t > .35f && needle.step(dt); float e = Ui.ENTER.getInterpolation(Ui.cl(entry)), a = Ui.cl(entry * 2);
            c.save(); c.translate(0, (1 - e) * Ui.dp(44)); r.set(Ui.dp(8), Ui.dp(2), getWidth() - Ui.dp(8), getHeight() - Ui.dp(16)); Ui.card(c, r, Ui.dp(Ui.R_CARD), a, cur.tint, .10f); c.clipRect(r);
            if (t < 1 && old != null) body(c, old, 1 - Ui.cl(t * 5), -Ui.dp(10) * Ui.outE(t), 1); body(c, cur, Ui.cl(t * 2.4f - .5f) * a, (1 - Ui.outE(t)) * Ui.dp(16), t); c.restore(); if (t < 1 || m || entry < 1) postInvalidateOnAnimation(); else last = 0;
        }
        public void body(Canvas c, Data d, float a, float dy, float k) {
            if (a <= 0) return; c.save(); c.translate(0, dy); float x = r.left + Ui.dp(20), R = r.right - Ui.dp(20), h = r.height(); bool tight = h < Ui.dp(104);
            if (d.metrics.Length > 0) {
                float y = d.chips ? r.top + Ui.dp(tight ? 14 : 17) : r.top + h * (d.gauge ? tight ? .135f : .165f : tight ? .24f : .23f), cw = (R - x) / Math.Max(2, d.metrics.Length);
                for (int i = 0; i < d.metrics.Length; i++) { float mx = x + i * cw; Paint q = Ui.text(Ui.medium, 12, Ui.al(Ui.TXT3, a), Paint.Align.LEFT); c.drawText(d.metrics[i][0], mx, Ui.cap(q, y), q); Paint v = Ui.text(Ui.display, tight ? 20 : 23, Ui.al(i == d.metrics.Length - 1 && i > 0 ? d.metricCol : Ui.TXT, a), Paint.Align.LEFT); Ui.fit(v, d.metrics[i][1], cw - Ui.dp(12)); c.drawText(d.metrics[i][1], mx, Ui.cap(v, y + Ui.dp(tight ? 20 : 23)), v); }
            }
            if (d.gauge) { gauge(c, d, x, R, r.bottom - (tight ? Ui.dp(33) : h * .305f), a, k); }
            else { int n = d.lines.Length; float lh = Ui.dp(tight ? 21 : 24), y = d.metrics.Length > 0 ? r.bottom - h * .20f - (n - 1) * lh * .5f : r.centerY() - (n - 1) * lh / 2 + (d.title.Length > 0 ? Ui.dp(13) : 0); if (d.chips) y = r.top + Ui.dp(tight ? 37 : 43); if (d.title.Length > 0) { Paint q = Ui.text(Ui.bold, 17, Ui.al(Ui.TXT, a), Paint.Align.LEFT); Ui.fit(q, d.title, R - x); c.drawText(d.title, x, Ui.cap(q, y - Ui.dp(d.chips ? 22 : 26)), q); }
                foreach (string[] l in d.lines) { Paint q = Ui.text(Ui.regular, 14.5f, Ui.al(Ui.TXT2, a), Paint.Align.LEFT); float ix = l[0].Length > 0 ? Ui.dp(28) : 0; if (ix > 0) Ui.icon(c, l[0], x + Ui.dp(9), y, Ui.dp(18), Ui.al(d.tint, a)); Ui.fit(q, l[1], R - x - ix); c.drawText(l[1], x + ix, Ui.cap(q, y), q); y += lh; } }
            c.restore();
        }
        /* Wskaźnik: środek to cel, jasne pole to tolerancja, wskazówka to Twój wynik. */
        public void gauge(Canvas c, Data d, float x, float R, float y, float a, float k) {
            float mid = (x + R) / 2, half = (R - x) / 2, range = Math.Max(Math.Max(d.tol * 4, 100), Math.Abs(d.diff) * 1.18f), z = Math.Max(Ui.dp(3), d.tol / range * half), g = Ui.outE(k * 1.2f); p.setStyle(Paint.Style.FILL); p.setShader(null);
            for (int i = -20; i <= 20; i++) { float px = mid + i / 20f * half * g; bool inn = Math.Abs(px - mid) <= z; p.setColor(Ui.al(inn ? Ui.GREEN : unchecked((int)0xFFB9C8E4), (inn ? .9f : i % 5 == 0 ? .42f : .2f) * a)); float hh = Ui.dp(i == 0 ? 9 : i % 5 == 0 ? 6 : 4); c.drawRoundRect(px - Ui.dp(.9f), y - hh, px + Ui.dp(.9f), y + hh, Ui.dp(1), Ui.dp(1), p); }
            p.setColor(Ui.al(Ui.GREEN, .13f * a)); c.drawRoundRect(mid - z - Ui.dp(3), y - Ui.dp(12), mid + z + Ui.dp(3), y + Ui.dp(12), Ui.dp(6), Ui.dp(6), p);
            float nx = Math.Max(x, Math.Min(R, mid + needle.v * half)); int col = d.metricCol; RectF q = new RectF(nx - Ui.dp(2), y - Ui.dp(14), nx + Ui.dp(2), y + Ui.dp(14)); Ui.glow(c, q, Ui.dp(2), col, Ui.dp(12), .9f * a); p.setColor(Ui.al(Ui.mix(col, -1, .3f), a)); c.drawRoundRect(q, Ui.dp(2), Ui.dp(2), p);
            Paint s = Ui.text(Ui.medium, 11, Ui.al(Ui.TXT3, a), Paint.Align.LEFT); float by = y + Ui.dp(24); c.drawText("za wcześnie", x, by, s); s.setTextAlign(Paint.Align.RIGHT); c.drawText("za późno", R, by, s); s.setTextAlign(Paint.Align.CENTER); s.setColor(Ui.al(Ui.TXT2, a)); c.drawText("cel", mid, by, s);
        }
    }
    /* Przyciski: główny (gradient stanu), szklany (RESET, drugorzędne) i okrągła ikona. Jedna fizyka naciśnięcia dla wszystkich. */
    public class DeckButton : View {
        public const int PRIMARY = 0, GLASS = 1, ICON = 2, SOFT = 3;
        public int kind; public string text, icon, oldText = "", oldIcon = ""; public int c1 = Ui.GREEN, c2 = Ui.CYAN, f1 = Ui.GREEN, f2 = Ui.CYAN; public float ct = 1, tt = 1, spin, tx, ty, wave = 1; public bool dim, hot, onDown, busy, ambient = true; public long last; float hovA; public Ui.Spring press = new Ui.Spring(0, 700, .6f), off = new Ui.Spring(0, 120, 1), hs = new Ui.Spring(0, 120, 1); public RectF r = new RectF(); public Paint p = new Paint(); public Path clip = new Path();
        public DeckButton(int kind, string icon, string text) { this.kind = kind; this.icon = icon; this.text = text; }
        public void set(string ic, string tx, int a, int b, bool dimmed) { f1 = Ui.mix(f1, c1, ct); f2 = Ui.mix(f2, c2, ct); if (a != c1 || b != c2) ct = 0; c1 = a; c2 = b; if (tx != text) { oldText = text; oldIcon = icon; text = tx; icon = ic; tt = 0; } dim = dimmed; off.to = dim ? 1 : 0; invalidate(); }
        public void setHot(bool h) { hot = h; hs.to = h ? 1 : 0; invalidate(); }
        public void doSpin() { spin = 1; invalidate(); }
        public override void onDraw(Canvas c) {
            long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.Min(.05f, (now - last) / 1000f); last = now; bool m = press.step(dt) | off.step(dt) | hs.step(dt); ct = Math.Min(1, ct + dt / .4f); tt = Math.Min(1, tt + dt / .42f); wave = Math.Min(1, wave + dt / .55f); spin = Math.Max(0, spin - dt / .6f);
            float w = getWidth(), h = getHeight(), pad = kind == PRIMARY ? Ui.dp(4) : Ui.dp(1), k = press.v; r.set(pad, pad, w - pad, h - pad); float rad = kind == ICON ? r.height() / 2 : kind == SOFT ? Ui.dp(16) : Ui.dp(Ui.R_CTRL); int a = Ui.mix(f1, c1, ct), b = Ui.mix(f2, c2, ct); float d = Ui.cl(off.v), z = 1 - (kind == ICON ? .08f : .035f) * k; bool en = IsEnabled; float al = en ? 1 : .38f;
            c.save(); c.scale(z, z, w / 2, h / 2);
            if (kind == PRIMARY) {
                float pulse = ambient ? .5f + .5f * (Ui.noise(now / 900f, 5) - .5f) * 2 : .5f; if (d < 1) { c.save(); c.translate(0, Ui.dp(6)); RectF g = new RectF(r.left + Ui.dp(10), r.top + Ui.dp(8), r.right - Ui.dp(10), r.bottom); Ui.glow(c, g, rad, Ui.mix(a, b, .5f), Ui.dp(26), (.42f + .16f * pulse + .3f * k) * (1 - d)); c.restore(); }
                fill(new LinearGradient(r.left, r.top, r.right, r.bottom, Ui.mix(a, Ui.PANEL_HI, d), Ui.mix(b, Ui.PANEL, d), Shader.TileMode.CLAMP)); c.drawRoundRect(r, rad, rad, p);
                fill(new LinearGradient(0, r.top, 0, r.bottom, new int[]{Ui.al(-1, .34f - .28f * d), Ui.al(-1, .04f), Ui.al(unchecked((int)0xFF000000), .20f)}, new float[]{0, .5f, 1}, Shader.TileMode.CLAMP)); c.drawRoundRect(r, rad, rad, p);
                p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(Ui.dp(1.2f)); p.setShader(new LinearGradient(0, r.top, 0, r.bottom, Ui.al(-1, .65f - .5f * d), Ui.al(-1, .05f), Shader.TileMode.CLAMP)); c.drawRoundRect(r.left + Ui.dp(.6f), r.top + Ui.dp(.6f), r.right - Ui.dp(.6f), r.bottom - Ui.dp(.6f), rad, rad, p);
            } else if (kind == SOFT) { fill(new LinearGradient(0, r.top, 0, r.bottom, Ui.al(unchecked((int)0xFF273248), al), Ui.al(unchecked((int)0xFF1A2232), al), Shader.TileMode.CLAMP)); c.drawRoundRect(r, rad, rad, p); Ui.edge(c, r, rad, al, a, 0); if (hs.v > .01f) { p.setShader(null); p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(Ui.dp(1.8f)); p.setColor(Ui.al(Ui.GREEN, hs.v)); c.drawRoundRect(r, rad, rad, p); } }
            else { if (hs.v > .01f) Ui.glow(c, r, rad, Ui.AMBER, Ui.dp(14), .5f * hs.v * (.6f + .4f * (float) Math.Sin(now / 260f))); fill(new LinearGradient(0, r.top, 0, r.bottom, Ui.mix(unchecked((int)0xFF1D2639), Ui.AMBER, .16f * hs.v), unchecked((int)0xFF0E131E), Shader.TileMode.CLAMP)); c.drawRoundRect(r, rad, rad, p); Ui.edge(c, r, rad, 1, Ui.AMBER, hs.v); if (hs.v > .01f) Ui.edge(c, r, rad, hs.v, Ui.AMBER, 1); }
            hovA += ((over && IsEnabled ? 1 : 0) - hovA) * Math.Min(1, dt * 14); if (Math.Abs(hovA - (over && IsEnabled ? 1 : 0)) < .02f) hovA = over && IsEnabled ? 1 : 0; if (hovA > 0) { p.setShader(null); p.setStyle(Paint.Style.FILL); p.setColor(Ui.al(-1, (kind == PRIMARY ? .12f : .06f) * hovA)); c.drawRoundRect(r, rad, rad, p); }
                if (wave < 1) { clip.reset(); clip.addRoundRect(r, rad, rad, Path.Direction.CW); c.save(); c.clipPath(clip); float R = Math.Max(w, h) * Ui.outE(wave) * 1.1f + 1; fill(new RadialGradient(tx, ty, R, new int[]{Ui.al(-1, 0), Ui.al(-1, .26f * (1 - wave)), Ui.al(-1, 0)}, new float[]{0, .8f, 1}, Shader.TileMode.CLAMP)); c.drawCircle(tx, ty, R, p); c.restore(); }
            float e = Ui.ENTER.getInterpolation(tt);
            if (kind == PRIMARY) { if (tt < 1) content(c, oldIcon, oldText, w, h, -e, 1 - Ui.cl(e * 1.8f), d); content(c, icon, text, w, h, 1 - e, e, d); }
            else if (kind == GLASS && w > h * 1.6f) { int col = Ui.mix(Ui.TXT, Ui.AMBER, hs.v); Paint q = Ui.text(Ui.bold, 17, Ui.al(col, dim ? .55f : 1), Paint.Align.LEFT); q.setLetterSpacing(.10f); float tw = q.measureText(text), x0 = (w - tw - Ui.dp(34)) / 2; c.save(); c.rotate(-360 * Ui.MOVE.getInterpolation(spin), x0 + Ui.dp(12), h / 2); Ui.icon(c, icon, x0 + Ui.dp(12), h / 2, Ui.dp(24), Ui.al(col, dim ? .55f : 1)); c.restore(); c.drawText(text, x0 + Ui.dp(34), Ui.cap(q, h / 2), q); }
            else if (kind == GLASS) { int col = Ui.mix(Ui.TXT, Ui.AMBER, hs.v); c.save(); float iy = h / 2 - Math.Min(h * .09f, Ui.dp(9)); c.rotate(-360 * Ui.MOVE.getInterpolation(spin), w / 2, iy); Ui.icon(c, icon, w / 2, iy, Ui.dp(26), Ui.al(col, dim ? .55f : 1)); c.restore(); Paint q = Ui.text(Ui.bold, 11, Ui.al(col, dim ? .5f : .85f), Paint.Align.CENTER); q.setLetterSpacing(.12f); c.drawText(text, w / 2 + Ui.dp(.6f), Ui.cap(q, h / 2 + Math.Min(h * .23f, Ui.dp(20))), q); }
            else if (kind == ICON) Ui.icon(c, icon, w / 2, h / 2, Ui.dp(22), Ui.TXT);
            else { Paint q = Ui.text(Ui.medium, 15, Ui.al(Ui.TXT, al), Paint.Align.LEFT); if (text.Length == 0) { Ui.icon(c, icon, w / 2, h / 2, Ui.dp(22), Ui.al(Ui.TXT, al)); c.restore(); if (m || wave < 1) postInvalidateOnAnimation(); else last = 0; return; } float isz = icon.Length > 0 ? Ui.dp(28) : 0; Ui.fit(q, text, w - isz - Ui.dp(24)); float tw = q.measureText(text), x = (w - tw - isz) / 2; if (isz > 0) { if (busy) eq(c, x + Ui.dp(10), h / 2, now); else Ui.icon(c, icon, x + Ui.dp(10), h / 2, Ui.dp(19), Ui.al(Ui.TXT2, al)); } c.drawText(text, x + isz, Ui.cap(q, h / 2), q); }
            c.restore(); if (m || ct < 1 || tt < 1 || wave < 1 || spin > 0 || busy || hs.v > .01f && kind != SOFT || hovA != (over && IsEnabled ? 1 : 0)) postInvalidateOnAnimation(); else if (kind == PRIMARY && ambient && !dim) postInvalidateDelayed(33); else last = 0;
        }
        public void content(Canvas c, string ic, string s, float w, float h, float slide, float a, float d) { if (a <= 0) return; int col = Ui.al(Ui.mix(Ui.ON_ACCENT, Ui.TXT3, d), a); Paint q = Ui.text(Ui.bold, 25, col, Paint.Align.LEFT); q.setLetterSpacing(.05f); Ui.fit(q, s, w - Ui.dp(38 + 44)); float tw = q.measureText(s), isz = Ui.dp(38), x = (w - tw - isz) / 2, y = h / 2 + slide * Ui.dp(16); float z = .7f + .3f * a; c.save(); c.scale(z, z, x + Ui.dp(12), y); Ui.icon(c, ic, x + Ui.dp(12), y, Ui.dp(27), col); c.restore(); c.drawText(s, x + isz, Ui.cap(q, y), q); }
        public void eq(Canvas c, float x, float y, long now) { p.setShader(null); p.setStyle(Paint.Style.FILL); p.setColor(Ui.GREEN); for (int i = 0; i < 4; i++) { float hh = Ui.dp(3 + 6 * Ui.noise(now / 130f, i * 9)), l = x - Ui.dp(9) + i * Ui.dp(5); c.drawRoundRect(l, y - hh, l + Ui.dp(3), y + hh, Ui.dp(1.5f), Ui.dp(1.5f), p); } }
        public void fill(Shader s) { p.setStyle(Paint.Style.FILL); p.setColor(-1); p.setShader(s); }
        public void strike() { press.to = 1; tx = getWidth() / 2; ty = getHeight() / 2; wave = 0; invalidate(); }
        public void release() { press.to = 0; invalidate(); }
        protected override void Down(System.Windows.Point q) { press.to = 1; tx = (float) q.X; ty = (float) q.Y; wave = 0; invalidate(); if (onDown && tap != null) tap(); }
        protected override void Up(bool inside) { press.to = 0; invalidate(); if (!onDown && inside && tap != null) tap(); }
    }
    /* Efekty wyniku (iskry po trafieniu, czerwona winieta z krzyżem po przekroczeniu) i szklane komunikaty. Nie łapie dotyku. */
    public class FxView : View {
        public const int N = 64; public float[][] q = new float[N][]; public long burstAt = -9999, failAt = -9999, noteAt = -99999; public float bx, by, br, fx0; public bool good; public int bc1, bc2; public string noteS = ""; public float inset; public Paint p = new Paint(); public Random rnd = new Random();
        public FxView() { for (int i = 0; i < N; i++) q[i] = new float[7]; IsHitTestVisible = false; }
        public void burst(float x, float y, float r, int c1, int c2) { bx = x; by = y; br = r; bc1 = c1; bc2 = c2; burstAt = SystemClock.uptimeMillis(); foreach (float[] a in q) { double g = rnd.NextDouble() * 2 * Math.PI; float v = Ui.dp(120 + 420 * (float)rnd.NextDouble()); a[0] = (float) Math.Cos(g); a[1] = (float) Math.Sin(g); a[2] = v; a[3] = Ui.dp(1.2f + 2.6f * (float)rnd.NextDouble()); a[4] = .5f + .8f * (float)rnd.NextDouble(); a[5] = (float)rnd.NextDouble(); a[6] = (float)rnd.NextDouble() * 90; } invalidate(); }
        public void fail() { failAt = SystemClock.uptimeMillis(); invalidate(); }
        public void note(string s) { note(s, false); }
        public void note(string s, bool ok) { good = ok; noteS = s; noteAt = SystemClock.uptimeMillis(); invalidate(); }
        public void clear() { burstAt = failAt = -9999; invalidate(); }
        public override void onDraw(Canvas c) {
            long now = SystemClock.uptimeMillis(); float w = getWidth(), h = getHeight(), b = (now - burstAt) / 1000f, f = (now - failAt) / 1000f, n = (now - noteAt) / 1000f; bool live = false;
            if (b < 1.4f) { live = true; for (int i = 0; i < 2; i++) { float k = Ui.outE((b - i * .09f) / 1.1f), a = 1 - Ui.cl((b - i * .09f) / .9f); if (b < i * .09f) continue; p.setShader(null); p.setStyle(Paint.Style.STROKE); for (int j = 4; j > 0; j--) { p.setStrokeWidth(Ui.dp(2) * j * j * .7f); p.setColor(Ui.al(i == 0 ? bc1 : bc2, a * a * .26f / j)); c.drawCircle(bx, by, br * (1 + k * 1.1f), p); } } p.setStyle(Paint.Style.FILL);
                foreach (float[] a in q) { float k = Ui.cl(b / a[4]); if (k >= 1) continue; float dist = br * .95f + a[2] * (1 - (float) Math.Exp(-b * 3.2f)) / 3.2f * 1.5f, x = bx + a[0] * dist, y = by + a[1] * dist + Ui.dp(70) * b * b, s = a[3] * (1 - k * .6f); p.setColor(Ui.al(Ui.mix(Ui.mix(bc1, bc2, a[5]), -1, .35f), (1 - k) * (1 - k * k))); c.save(); c.rotate(a[6] + b * 200, x, y); c.drawRect(x - s, y - s, x + s, y + s, p); c.restore(); } }
            if (f < 1.5f) { live = true; float a = 1 - Ui.ss(.55f, 1.45f, f); a *= Ui.cl(f * 12); p.setStyle(Paint.Style.FILL); p.setColor(-1); p.setShader(new RadialGradient(w / 2, h * .42f, h * .72f, new int[]{Ui.al(unchecked((int)0xFFFF1744), .16f * a), Ui.al(unchecked((int)0xFFFF1744), .30f * a), Ui.al(unchecked((int)0xFFD0002E), .72f * a)}, new float[]{0, .55f, 1}, Shader.TileMode.CLAMP)); c.drawRect(0, 0, w, h, p); p.setShader(null);
                float s = Math.Min(w, h) * .15f, k1 = Ui.outE(f / .32f), k2 = Ui.outE((f - .10f) / .32f), z = 1 + .12f * (1 - Ui.outE(f / .5f)); c.save(); c.translate(fx0 > 0 ? fx0 : w / 2, by > 0 ? by : h * .4f); c.scale(z, z); p.setStyle(Paint.Style.STROKE); p.setStrokeCap(Paint.Cap.ROUND); for (int j = 4; j >= 0; j--) { p.setStrokeWidth(s * .34f + j * j * Ui.dp(2.2f)); p.setColor(j == 0 ? Ui.al(-1, a) : Ui.al(unchecked((int)0xFFFF2E58), .13f * a)); c.drawLine(-s, -s, -s + 2 * s * k1, -s + 2 * s * k1, p); if (k2 > 0) c.drawLine(s, -s, s - 2 * s * k2, -s + 2 * s * k2, p); } c.restore(); }
            if (n < 2.9f) { live = true; float inn = Ui.ENTER.getInterpolation(Ui.cl(n / .45f)), ou = Ui.ss(2.45f, 2.8f, n), a = inn * (1 - ou); Paint t = Ui.text(Ui.medium, 15, Ui.al(Ui.TXT, a), Paint.Align.LEFT); float tw = Math.Min(t.measureText(noteS), w - Ui.dp(96)); Ui.fit(t, noteS, tw); float ww = tw + Ui.dp(60), y = inset + Ui.dp(12) - (1 - inn) * Ui.dp(40) - ou * Ui.dp(20); RectF r = new RectF((w - ww) / 2, y, (w + ww) / 2, y + Ui.dp(50)); p.setShader(null); p.setStyle(Paint.Style.FILL); p.setColor(Ui.al(unchecked((int)0xFF141B29), a)); c.drawRoundRect(r, Ui.dp(25), Ui.dp(25), p); Ui.card(c, r, Ui.dp(25), a, good ? Ui.GREEN : Ui.CORAL, .22f); Ui.icon(c, good ? "check" : "alert", r.left + Ui.dp(25), r.centerY(), Ui.dp(21), Ui.al(good ? Ui.GREEN : Ui.CORAL, a)); c.drawText(noteS, r.left + Ui.dp(43), Ui.cap(t, r.centerY()), t); }
            if (live) postInvalidateOnAnimation();
        }
    }
}
