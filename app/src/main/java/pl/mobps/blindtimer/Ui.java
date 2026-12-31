package pl.mobps.blindtimer;

import android.content.Context;
import android.graphics.*;
import android.view.View;
import android.view.animation.PathInterpolator;

/** System wizualny MOB BlindTimer: kolory, typografia, krzywe ruchu i wspólne sposoby rysowania. */
final class Ui {
    /** Kolory do wyboru: światło LED i kopuły, a potem gradient stopera i klasycznego przycisku. */
    static final int[][] THEMES = {{0xFF35FF4A, 0xFF00FFA3, 0xFF00C2FF}, {0xFF22B4FF, 0xFF2FC0FF, 0xFF5B7BFF}, {0xFFA768FF, 0xFFB583FF, 0xFF6E7BFF}, {0xFFFF4DBE, 0xFFFF6CC9, 0xFFB46CFF}, {0xFFFF9420, 0xFFFFBE4D, 0xFFFF7A3D}};
    static final String[] THEME_NAMES = {"Zielony", "Niebieski", "Fioletowy", "Różowy", "Pomarańczowy"};

    private Ui() { }
    // głębia
    static final int INK = 0xFF04060B, GRAPHITE = 0xFF0D121C, PANEL = 0xFF141B29, PANEL_HI = 0xFF1C2536, LINE = 0xFF2A3548;
    // tekst
    static final int TXT = 0xFFF1F6FF, TXT2 = 0xFFA3B0C8, TXT3 = 0xFF7484A0;
    // marka (te same co na ekranie ładowania)
    static final int GREEN = 0xFF00FFA3, CYAN = 0xFF00C2FF, INDIGO = 0xFF8E9AFF;
    static final int CORAL = 0xFFFF4D6D, CORAL2 = 0xFFFF8A5C, AMBER = 0xFFFFC24D, AMBER2 = 0xFFFF9442;
    static final int ON_ACCENT = 0xFF04110E;
    // odstępy i promienie (dp)
    static final int GUTTER = 20, R_CARD = 24, R_CTRL = 26;

    static Typeface display, bold, medium, regular, texMain, texItal, texBig;
    static float d = 1;
    static void init(Context c) {
        d = c.getResources().getDisplayMetrics().density; if (display != null) return;
        display = f(c, "display"); bold = f(c, "bold"); medium = f(c, "medium"); regular = f(c, "regular");
        texMain = f(c, "KaTeX_Main-Regular"); texItal = f(c, "KaTeX_Math-Italic"); texBig = f(c, "KaTeX_Size2-Regular");
    }
    private static Typeface f(Context c, String n) { try { return Typeface.createFromAsset(c.getAssets(), "fonts/" + n + ".ttf"); } catch (Exception e) { return Typeface.DEFAULT; } }
    static float dp(float v) { return v * d; }
    static int px(float v) { return Math.round(v * d); }

    // ruch: jedno wejście, jedno wyjście, jedno podkreślenie
    static final PathInterpolator ENTER = new PathInterpolator(.16f, 1f, .3f, 1f), EXIT = new PathInterpolator(.7f, 0f, .84f, 0f), MOVE = new PathInterpolator(.65f, 0f, .2f, 1f);
    static float cl(float x) { return x < 0 ? 0 : x > 1 ? 1 : x; }
    static float ss(float a, float b, float x) { x = cl((x - a) / (b - a)); return x * x * (3 - 2 * x); }
    static float out(float x) { x = cl(x); return x >= 1 ? 1 : 1 - (float) Math.pow(2, -10 * x); }
    static float in3(float x) { x = cl(x); return x * x * x; }
    static float lerp(float a, float b, float k) { return a + (b - a) * k; }
    static int al(int c, float a) { return (c & 0xFFFFFF) | (Math.round(255 * cl(a)) << 24); }
    static int mix(int a, int b, float k) { k = cl(k); return Color.argb((int) lerp(Color.alpha(a), Color.alpha(b), k), (int) lerp(Color.red(a), Color.red(b), k), (int) lerp(Color.green(a), Color.green(b), k), (int) lerp(Color.blue(a), Color.blue(b), k)); }
    /** Gładki szum 0..1, nieokresowy: nie da się z niego odliczać czasu. */
    static float noise(float t, float seed) {
        int i = (int) Math.floor(t); float f = t - i; f = f * f * (3 - 2 * f); return lerp(h(i, seed), h(i + 1, seed), f);
    }
    private static float h(int i, float s) { double v = Math.sin(i * 127.1 + s * 311.7) * 43758.5453; return (float) (v - Math.floor(v)); }

    /** Sprężyna używana do naciśnięć, kolorów i wskaźników. */
    static final class Spring {
        float v, to, vel; final float k, c;
        Spring(float start, float stiffness, float damping) { v = to = start; k = stiffness; c = 2 * damping * (float) Math.sqrt(stiffness); }
        boolean step(float dt) {
            int n = Math.max(1, (int) Math.ceil(dt / .008f)); float h = dt / n; for (int i = 0; i < n; i++) { vel += ((to - v) * k - vel * c) * h; v += vel * h; }
            if (Math.abs(to - v) < .0005f && Math.abs(vel) < .005f) { v = to; vel = 0; return false; } return true;
        }
        void set(float x) { v = to = x; vel = 0; }
    }

    // ---------- wspólne powierzchnie ----------
    static final Paint P = new Paint(Paint.ANTI_ALIAS_FLAG);
    private static Paint fill(Shader s) { P.reset(); P.setAntiAlias(true); P.setDither(true); P.setColor(-1); P.setShader(s); return P; }
    /** Karta: cień, szklane wypełnienie, światło z góry i cienka krawędź. */
    static void card(Canvas c, RectF r, float rad, float a, int tint, float tintA) {
        for (int i = 4; i > 0; i--) { P.reset(); P.setAntiAlias(true); P.setColor(al(0xFF000000, .10f * a)); float g = dp(3f * i); c.drawRoundRect(r.left - g * .4f, r.top + dp(4), r.right + g * .4f, r.bottom + g + dp(2), rad + g * .6f, rad + g * .6f, P); }
        c.drawRoundRect(r, rad, rad, fill(new LinearGradient(0, r.top, 0, r.bottom, al(0xFF182133, .94f * a), al(0xFF0B101A, .96f * a), Shader.TileMode.CLAMP)));
        if (tintA > 0) c.drawRoundRect(r, rad, rad, fill(new RadialGradient(r.left + r.width() * .12f, r.top, r.width() * .8f, al(tint, tintA * a), al(tint, 0), Shader.TileMode.CLAMP)));
        edge(c, r, rad, a, tint, tintA > 0 ? .5f : 0);
    }
    static void edge(Canvas c, RectF r, float rad, float a, int tint, float tintA) {
        Paint p = fill(new LinearGradient(r.left, r.top, r.left + r.width() * .5f, r.bottom, new int[]{al(mix(0xFFFFFFFF, tint, tintA), .26f * a), al(0xFFFFFFFF, .07f * a), al(0xFFFFFFFF, .04f * a)}, new float[]{0, .5f, 1}, Shader.TileMode.CLAMP));
        p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(dp(1)); float h = dp(.5f); c.drawRoundRect(r.left + h, r.top + h, r.right - h, r.bottom - h, rad - h, rad - h, p);
    }
    /** Poświata z kilku przezroczystych warstw: szybka na telefonie, bez rozmywania. */
    static void glow(Canvas c, RectF r, float rad, int col, float size, float a) {
        P.reset(); P.setAntiAlias(true); int n = 18; for (int i = n; i > 0; i--) { float k = i / (float) n, g = size * k; P.setColor(al(col, a * (.095f * (1 - k) * (1 - k) + .006f))); c.drawRoundRect(r.left - g, r.top - g, r.right + g, r.bottom + g, rad + g, rad + g, P); }
    }
    static Paint text(Typeface f, float dp, int col, Paint.Align al) { Paint p = new Paint(Paint.ANTI_ALIAS_FLAG | Paint.SUBPIXEL_TEXT_FLAG); p.setTypeface(f); p.setTextSize(dp(dp)); p.setColor(col); p.setTextAlign(al); return p; }
    static float mid(Paint p, float cy) { return cy - (p.ascent() + p.descent()) / 2; }
    /** Tekst na środku y według wysokości wielkich liter. */
    static float cap(Paint p, float cy) { return cy + p.getTextSize() * .352f; }
    static float fit(Paint p, String s, float max) { float z = p.getTextSize(), w = p.measureText(s); if (w > max) p.setTextSize(z * max / w); return z; }

    // ---------- jeden zestaw ikon: siatka 24, linia 2, zaokrąglone końce ----------
    static void icon(Canvas c, String n, float cx, float cy, float size, int col) {
        P.reset(); P.setAntiAlias(true); P.setColor(col); P.setStrokeWidth(2f); P.setStrokeCap(Paint.Cap.ROUND); P.setStrokeJoin(Paint.Join.ROUND); P.setStyle(Paint.Style.STROKE);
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
