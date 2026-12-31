package pl.mobps.blindtimer;

import android.content.Context;
import android.graphics.*;
import android.os.SystemClock;
import android.view.HapticFeedbackConstants;
import android.view.MotionEvent;
import android.view.View;
import java.util.Random;

/**
 * Wyświetlacz LED jak w timerach z TikToka: 00:00:00 (minuty, sekundy, setne) z segmentów w czarnej obudowie.
 * Podczas liczenia zakrywa go opaska z ikony aplikacji. Jej ruch jest nieregularny, żeby nie dało się z niego odliczać sekund.
 */
class DialView extends View {
    static final int IDLE = 0, RUN = 1, STOP = 2, HIT = 3, SAFE = 4, OVER = 5;
    int state = IDLE; String label = "GOTOWY", time = "00:00:00"; boolean animated = true, hidden;
    int[] th = Ui.THEMES[0]; int a1 = th[0], a2 = th[0], f1 = a1, f2 = a2; float colT = 1, entry = 1; long last, stateAt, revealAt = -9999, bandAt = -9999, labelAt; String prevLabel = "";
    final Ui.Spring kick = new Ui.Spring(0, 300, .32f); float flash, band, bandFrom, shake; float seed = 3; final Random rnd = new Random();
    float tiltX, tiltY, sx, sy;
    final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG | Paint.DITHER_FLAG), dig = Ui.text(Ui.display, 60, Ui.TXT, Paint.Align.LEFT);
    final Matrix mx = new Matrix(); final Path path = new Path(); final RectF rf = new RectF();
    DialView(Context c) { super(c); dig.setFontFeatureSettings("tnum"); }

    /** Połowa szerokości obudowy podzielona tak, by opaska obejmowała cały wyświetlacz. */
    float radius() { return Math.min(getWidth() * .43f, (getHeight() - lab()) * 1.62f); }
    float lab() { return Ui.dp(30); }
    float half() { return radius() * .285f; }
    float cy() { return lab() + (getHeight() - lab()) / 2f; }
    float topEdge() { return cy() - half(); }

    String fmt(long ms) { return MainActivity.led(ms); }
    void colors(int st) { a1 = a2 = st == OVER ? 0xFFFF2B3F : th[0]; }
    void theme(int i) { th = Ui.THEMES[i]; colors(state); f1 = a1; f2 = a2; invalidate(); }
    void show(int st, String lb, String tm, boolean hide) {
        long now = SystemClock.uptimeMillis(); f1 = Ui.mix(f1, a1, colT); f2 = Ui.mix(f2, a2, colT);
        colors(st);
        colT = 0; if (!lb.equals(label)) { prevLabel = label; label = lb; labelAt = now; }
        boolean cover = st == RUN || hide; if (cover != hidden) { hidden = cover; bandAt = now; bandFrom = band; if (!cover) { revealAt = now + 120; flash = 1; } else seed = rnd.nextFloat() * 900; } else if (!tm.equals(time)) revealAt = now;
        time = tm; state = st; stateAt = now; setContentDescription(label + (hidden ? ", czas ukryty" : ", " + time)); invalidate();
    }
    void nudge() { shake = 1; invalidate(); }
    Shader sweep(float cx, float cy, float rot, int c1, int c2, float a) { SweepGradient s = new SweepGradient(cx, cy, new int[]{Ui.al(c1, a), Ui.al(c2, a), Ui.al(c1, a)}, null); mx.setRotate(rot, cx, cy); s.setLocalMatrix(mx); return s; }
    Paint fill(Shader s) { p.setShader(s); p.setStyle(Paint.Style.FILL); p.setColor(-1); p.setStrokeCap(Paint.Cap.BUTT); return p; }
    Paint stroke(Shader s, float w) { fill(s); p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(w); return p; }

    protected void onDraw(Canvas c) {
        long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.min(.05f, (now - last) / 1000f); last = now; float t = now / 1000f, since = (now - stateAt) / 1000f;
        colT = Math.min(1, colT + dt / .45f); kick.step(dt); flash = Math.max(0, flash - dt * 1.7f); shake = Math.max(0, shake - dt * 2.2f); sx += (tiltX - sx) * Math.min(1, dt * 5); sy += (tiltY - sy) * Math.min(1, dt * 5);
        float bt = Ui.cl((now - bandAt) / (hidden ? 520f : 430f)); band = hidden ? Ui.lerp(bandFrom, 1, Ui.ENTER.getInterpolation(bt)) : Ui.lerp(bandFrom, 0, bt);
        int c1 = Ui.mix(f1, a1, colT), c2 = Ui.mix(f2, a2, colT); float R = radius(), cx = getWidth() / 2f, cy = cy(), e = Ui.ENTER.getInterpolation(Ui.cl(entry)); 
        c.save(); c.translate((float) Math.sin(shake * 34) * shake * Ui.dp(9), (1 - e) * -Ui.dp(26)); float z = 1 + .012f * kick.v, A = Ui.cl(entry * 1.6f); c.scale(z, z, cx, cy); float hw = R * 1.0f, hh = half(), rd = R * .055f, br = animated ? .5f + .5f * (float) Math.sin(t * 1.3f) : .5f, lit = Ui.cl(1 - band * 1.6f);
        status(c, now, cx, lab() * .42f, c1, A);
        // światło cyfr na ścianie za wyświetlaczem
        rf.set(cx - hw, cy - hh, cx + hw, cy + hh); c.save(); c.translate(cx, cy); c.scale(1, .42f); float go = hw * 1.32f, ga = A * (.13f + .20f * lit + .03f * br + .34f * flash); fill(new RadialGradient(0, 0, go, new int[]{Ui.al(c1, ga), Ui.al(c1, ga * .8f), Ui.al(c1, ga * .25f), Ui.al(c1, 0)}, new float[]{0, .55f, .80f, 1}, Shader.TileMode.CLAMP)); c.drawCircle(0, 0, go, p); c.restore();
        // obudowa: czarny plastik, boczne zaślepki, uchwyt
        for (int i = 4; i > 0; i--) { fill(null); p.setColor(Ui.al(0xFF000000, .16f * A)); float g = Ui.dp(3) * i; c.drawRoundRect(rf.left - g * .3f, rf.top + g * .6f, rf.right + g * .3f, rf.bottom + g * 1.5f, rd + g, rd + g, p); }
        fill(new LinearGradient(0, rf.top - R * .05f, 0, rf.top, 0xFF3B434D, 0xFF15191E, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * A)); c.drawRoundRect(cx - R * .13f, rf.top - R * .038f, cx + R * .13f, rf.top + R * .05f, R * .02f, R * .02f, p);
        fill(new LinearGradient(0, rf.top, 0, rf.bottom, new int[]{0xFF3C444F, 0xFF1D2228, 0xFF111418, 0xFF090B0E}, new float[]{0, .12f, .6f, 1}, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * A)); c.drawRoundRect(rf, rd, rd, p);
        for (int i = -1; i < 2; i += 2) { float ex = cx + i * hw, ew = R * .062f; fill(new LinearGradient(ex, 0, ex - i * ew, 0, 0xFF0C0F13, 0xFF2A3038, Shader.TileMode.CLAMP)); p.setAlpha((int) (200 * A)); c.save(); path.reset(); path.addRoundRect(rf, rd, rd, Path.Direction.CW); c.clipPath(path); c.drawRect(Math.min(ex, ex - i * ew), rf.top, Math.max(ex, ex - i * ew), rf.bottom, p); fill(null); p.setColor(Ui.al(0xFF000000, .75f * A)); c.drawRect(ex - i * ew - Ui.dp(.7f), rf.top, ex - i * ew + Ui.dp(.7f), rf.bottom, p); c.restore(); }
        stroke(new LinearGradient(0, rf.top, 0, rf.bottom, new int[]{Ui.al(-1, .55f * A), Ui.al(-1, .05f * A), Ui.al(c1, .28f * A)}, null, Shader.TileMode.CLAMP), Ui.dp(1.1f)); c.drawRoundRect(rf, rd, rd, p);
        // szyba i cyfry
        float gx = hw - R * .085f, gy = hh - R * .042f; RectF g = new RectF(cx - gx, cy - gy, cx + gx, cy + gy); fill(new LinearGradient(0, g.top, 0, g.bottom, Ui.mix(0xFF000000, c1, .045f + .05f * lit), 0xFF010302, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * A)); c.drawRoundRect(g, R * .02f, R * .02f, p); c.save(); path.reset(); path.addRoundRect(g, R * .02f, R * .02f, Path.Direction.CW); c.clipPath(path);
        if (flash > 0) { fill(new RadialGradient(cx, cy, gx, Ui.al(c1, .30f * flash * flash), Ui.al(c1, 0), Shader.TileMode.CLAMP)); c.drawRect(g, p); } leds(c, now, cx, cy, gx * 2, gy * 2, c1, A, lit);
        path.reset(); path.moveTo(g.left, g.top); path.lineTo(g.right, g.top); path.lineTo(g.right, g.top + gy * .42f); path.lineTo(g.left, g.top + gy * .95f); path.close(); fill(new LinearGradient(0, g.top, 0, g.top + gy, Ui.al(-1, .10f * A), Ui.al(-1, .015f * A), Shader.TileMode.CLAMP)); c.drawPath(path, p); c.restore();
        if (band > .001f && bt < 1 || band > .5f) blindfold(c, t, cx, cy, R, bt, c1, A);
        c.restore(); if (animated || entry < 1 || since < 2 || shake > 0 || colT < 1 || bt < 1 || flash > 0) postInvalidateOnAnimation(); else last = 0;
    }
    static final int[] SEG = {0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F};
    /** Cyfry siedmiosegmentowe z widocznymi zgaszonymi segmentami. Przy odsłonięciu szybko przeskakują i zatrzymują się po kolei. */
    void leds(Canvas c, long now, float cx, float cy, float w, float h, int col, float A, float lit) {
        String s = time; float H = Math.min(h * .80f, w * .186f), W = H * .56f, th = H * .158f, gap = H * .175f, cw = H * .24f, total = 6 * W + 3 * gap + 2 * (cw + gap * 2 - gap * .0f); float x = cx - total / 2, age = (now - revealAt) / 1000f; int di = 0; c.save(); c.translate(cx, cy); c.skew(-.09f, 0); c.translate(-cx, -cy);
        for (int i = 0; i < 8; i++) {
            boolean colon = i == 2 || i == 5; if (colon) { x += gap * .10f; for (int j = -1; j < 2; j += 2) { RectF q = new RectF(x + cw / 2 - th * .62f, cy + j * H * .21f - th * .62f, x + cw / 2 + th * .62f, cy + j * H * .21f + th * .62f); if (lit > 0) { for (int k = 8; k > 0; k--) { float g = th * .17f * k; fill(null); p.setColor(Ui.al(col, .032f * lit * A)); c.drawRoundRect(q.left - g, q.top - g, q.right + g, q.bottom + g, g, g, p); } } fill(null); p.setColor(Ui.mix(Ui.al(col, .07f * A), Ui.al(Ui.mix(col, -1, .5f), A), lit)); c.drawRoundRect(q, th * .2f, th * .2f, p); } x += cw + gap * .9f; continue; }
            char ch = i < s.length() ? s.charAt(i) : '0'; boolean roll = age >= 0 && age < .22f + di * .075f; int v = roll ? (int) (Ui.noise(now / 26f, di * 5 + 1) * 9.99f) : ch - '0'; float on = lit * (age < 0 ? 0 : 1); seg(c, x, cy - H / 2, W, H, th, SEG[Math.max(0, Math.min(9, v))], col, A, on); x += W + gap; di++;
        }
        c.restore();
    }
    void seg(Canvas c, float x, float y, float W, float H, float t, int mask, int col, float A, float on) {
        float g = t * .10f, h2 = H / 2; float[][] q = {{x + t / 2, y + t / 2, x + W - t / 2, y + t / 2}, {x + W - t / 2, y + t / 2, x + W - t / 2, y + h2}, {x + W - t / 2, y + h2, x + W - t / 2, y + H - t / 2}, {x + t / 2, y + H - t / 2, x + W - t / 2, y + H - t / 2}, {x + t / 2, y + h2, x + t / 2, y + H - t / 2}, {x + t / 2, y + t / 2, x + t / 2, y + h2}, {x + t / 2, y + h2, x + W - t / 2, y + h2}};
        for (int pass = 0; pass < 2; pass++) for (int i = 0; i < 7; i++) { boolean l = (mask >> i & 1) == 1 && on > 0; float[] a = q[i]; boolean ho = a[1] == a[3]; float o = g + t * .02f, x0 = a[0] + (ho ? o : 0), y0 = a[1] + (ho ? 0 : o), x1 = a[2] - (ho ? o : 0), y1 = a[3] - (ho ? 0 : o);
            if (pass == 0) { if (l) { p.setShader(null); p.setStyle(Paint.Style.STROKE); p.setStrokeCap(Paint.Cap.ROUND); for (int k = 9; k > 0; k--) { p.setStrokeWidth(t * (.8f + .30f * k)); p.setColor(Ui.al(col, .030f * on * A * (1.25f - k / 12f))); c.drawLine(x0, y0, x1, y1, p); } } continue; }
            path.reset(); float b = t / 2; if (ho) { path.moveTo(x0, y0); path.lineTo(x0 + b, y0 - b); path.lineTo(x1 - b, y0 - b); path.lineTo(x1, y0); path.lineTo(x1 - b, y0 + b); path.lineTo(x0 + b, y0 + b); } else { path.moveTo(x0, y0); path.lineTo(x0 + b, y0 + b); path.lineTo(x0 + b, y1 - b); path.lineTo(x0, y1); path.lineTo(x0 - b, y1 - b); path.lineTo(x0 - b, y0 + b); } path.close();
            fill(null); p.setColor(Ui.al(col, .065f * A)); c.drawPath(path, p); if (l) { p.setColor(Ui.al(Ui.mix(col, -1, .16f), on * A)); c.drawPath(path, p); p.setStyle(Paint.Style.STROKE); p.setStrokeCap(Paint.Cap.ROUND); p.setStrokeWidth(t * .34f); p.setColor(Ui.al(Ui.mix(col, -1, .72f), on * A * .9f)); float s = b * .9f; if (ho) c.drawLine(x0 + s, y0, x1 - s, y0, p); else c.drawLine(x0, y0 + s, x0, y1 - s, p); } }
    }
    void status(Canvas c, long now, float cx, float y, int col, float A) {
        float k = Ui.out((now - labelAt) / 420f); boolean hot = state != IDLE && state != STOP; for (int i = 0; i < 2; i++) { String s = i == 0 ? prevLabel : label; float a = (i == 0 ? 1 - Ui.cl(k * 1.6f) : k) * A; if (a <= 0 || s.length() == 0) continue; Paint q = Ui.text(Ui.bold, 15, 0, Paint.Align.LEFT); q.setLetterSpacing(.18f); float w = q.measureText(s), yy = y + (i == 0 ? -k : 1 - k) * Ui.dp(12), x = cx - w / 2 + Ui.dp(9); q.setColor(Ui.al(hot ? Ui.mix(col, -1, .25f) : Ui.TXT, a)); c.drawText(s, x, Ui.cap(q, yy), q); fill(null); float dx = x - Ui.dp(14); int dc = state == RUN ? Ui.CORAL : col; for (int j = 3; j > 0; j--) { p.setColor(Ui.al(dc, .13f * a)); c.drawCircle(dx, yy, Ui.dp(3.5f + 2.6f * j), p); } p.setColor(Ui.al(Ui.mix(dc, -1, .3f), a)); c.drawCircle(dx, yy, Ui.dp(3.5f), p); }
    }
    /** Opaska jak na ikonie: materiał z fałdami, niebieskim światłem na krawędzi, węzłem i końcami poruszanymi wiatrem. */
    void blindfold(Canvas c, float t, float cx, float cy, float R, float bt, int col, float A) {
        float ox, rot, a = A; if (hidden) { float k = Ui.ENTER.getInterpolation(bt); ox = (1 - Math.max(bandFrom, k)) * R * 2.7f; rot = (1 - k) * 9; } else { float k = Ui.in3(bt) * .55f + bt * bt * .45f; ox = -k * R * 3.1f; rot = -k * 16; a *= 1 - Ui.ss(.75f, 1, bt); }
        float w1 = animated ? Ui.noise(t * .8f, seed + 40) - .5f : 0, w2 = animated ? Ui.noise(t * 1.1f, seed + 60) - .5f : 0; float mo = Math.abs(1 - 2 * Ui.cl(bt)) < 1 && bt < 1 ? (1 - bt) : 0;
        c.save(); c.translate(cx + ox + sx * R * .02f, cy + R * .02f + (hidden ? 0 : -bt * R * .25f)); c.rotate(rot - 3f + w1 * 1.4f); float L = -R * 1.035f, Q = R * .955f;
        // końce opaski: dwie wstążki z wcięciem, poruszane niezależnie
        for (int i = 1; i >= 0; i--) { float s = (i == 0 ? w1 : w2) * R, ex = R * (i == 0 ? 1.17f : 1.10f), ey = i == 0 ? -R * .31f + s * .14f : R * .50f + s * .16f, wd = R * (i == 0 ? .105f : .12f), nx = i == 0 ? .75f : .95f, ny = i == 0 ? .66f : -.25f; path.reset(); path.moveTo(Q, i == 0 ? -R * .05f : R * .0f); path.cubicTo(Q + R * .06f, ey * .35f - R * .02f, ex - nx * wd - R * .03f, ey * .75f, ex - nx * wd, ey - ny * wd); path.lineTo(ex - R * .035f, ey + (i == 0 ? R * .055f : -R * .045f)); path.lineTo(ex + nx * wd * .55f, ey + ny * wd * 1.1f); path.cubicTo(ex + nx * wd * .5f, ey * .7f, Q + R * .17f, ey * .30f + R * .06f, Q, R * (i == 0 ? .05f : .10f)); path.close();
            fill(new LinearGradient(Q - R * .02f, 0, ex, ey, new int[]{0xFF0A0E1A, 0xFF36436A, 0xFF161D33}, null, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * a)); c.drawPath(path, p); stroke(new LinearGradient(Q, 0, ex, ey, Ui.al(Ui.CYAN, .15f * a), Ui.al(Ui.mix(Ui.CYAN, col, .2f), .75f * a), Shader.TileMode.CLAMP), Ui.dp(1)); c.drawPath(path, p); }
        c.save(); path.reset(); path.addCircle(-ox, -R * .02f, R, Path.Direction.CW); c.clipPath(path);
        for (int i = 4; i > 0; i--) { cloth(L, Q, R, R * .020f * i); fill(null); p.setColor(Ui.al(0xFF000000, .13f * a)); c.save(); c.translate(0, R * .022f * i); c.drawPath(path, p); c.restore(); }
        c.restore();
        cloth(L, Q, R, 0); fill(new LinearGradient(0, -R * .28f, R * .06f, R * .28f, new int[]{0xFF414F78, 0xFF2B3556, 0xFF1B2238, 0xFF0C1020}, new float[]{0, .28f, .62f, 1}, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * a)); c.drawPath(path, p);
        c.save(); c.clipPath(path);
        // fałdy rozchodzą się wachlarzem od węzła: cień i światło po przeciwnych stronach
        float[][] f = {{-.10f, -.245f, -.05f, .050f, 1.0f}, {-.055f, -.115f, .05f, .070f, .92f}, {-.01f, .015f, -.055f, .055f, .66f}, {.03f, .115f, .06f, .075f, 1.0f}, {.075f, .235f, .02f, .050f, .80f}};
        for (float[] q : f) { float x1 = Ui.lerp(Q, L, q[4]), y0 = q[0] * R, y1 = q[1] * R + w1 * R * .015f, be = q[2] * R, th = q[3] * R; for (int j = 0; j < 2; j++) { float o = j == 0 ? 0 : -th * .42f, t2 = j == 0 ? th : th * .40f; Path v = new Path(); v.moveTo(Q, y0 + o * .4f); v.cubicTo(Ui.lerp(Q, x1, .33f), y0 + be + o, Ui.lerp(Q, x1, .68f), y1 - be * .7f + o, x1, y1 + o * .5f); v.cubicTo(Ui.lerp(Q, x1, .64f), y1 - be * .7f + o + t2, Ui.lerp(Q, x1, .30f), y0 + be + o + t2, Q, y0 + o * .4f); v.close(); fill(new LinearGradient(Q, 0, x1, 0, new int[]{j == 0 ? Ui.al(0xFF02040A, .80f * a) : Ui.al(0xFFB9CBFF, .34f * a), j == 0 ? Ui.al(0xFF02040A, .52f * a) : Ui.al(0xFFB9CBFF, .17f * a), j == 0 ? Ui.al(0xFF02040A, .10f * a) : Ui.al(0xFFB9CBFF, .02f * a)}, new float[]{0, .5f, 1}, Shader.TileMode.CLAMP)); c.drawPath(v, p); } }
        fill(new LinearGradient(L, 0, Q, 0, new int[]{Ui.al(0xFF03050B, .70f * a), Ui.al(0xFF03050B, .08f * a), 0, Ui.al(0xFF03050B, .10f * a), Ui.al(0xFF03050B, .62f * a)}, new float[]{0, .16f, .45f, .80f, 1}, Shader.TileMode.CLAMP)); c.drawRect(L - R * .1f, -R * .5f, Q + R * .1f, R * .5f, p); c.restore();
        // światło na górnej i dolnej krawędzi, jak na ikonie
        for (int j = 0; j < 2; j++) { path.reset(); float g = j == 0 ? -1 : 1; if (j == 0) top(L, Q, R, 0, true); else bottom(L, Q, R, 0); int ec = j == 0 ? Ui.CYAN : Ui.mix(0xFF3D6BFF, col, .4f); for (int i = 3; i >= 0; i--) { float ea = (i == 0 ? .95f : .11f) * a * (j == 0 ? 1 : .6f); stroke(new LinearGradient(L, 0, Q, 0, new int[]{Ui.al(ec, .15f * ea), Ui.al(ec, ea), Ui.al(ec, .35f * ea)}, new float[]{0, .5f, 1}, Shader.TileMode.CLAMP), Ui.dp(1.2f) + i * i * Ui.dp(1.2f)); c.drawPath(path, p); } }
        // węzeł
        path.reset(); path.moveTo(Q - R * .065f, -R * .115f); path.cubicTo(Q - R * .02f, -R * .165f, Q + R * .065f, -R * .14f, Q + R * .075f, -R * .06f); path.cubicTo(Q + R * .095f, R * .02f, Q + R * .075f, R * .12f, Q + R * .015f, R * .145f); path.cubicTo(Q - R * .05f, R * .16f, Q - R * .085f, R * .11f, Q - R * .080f, R * .03f); path.cubicTo(Q - R * .075f, -R * .03f, Q - R * .09f, -R * .08f, Q - R * .065f, -R * .115f); path.close(); fill(new LinearGradient(Q - R * .08f, -R * .14f, Q + R * .08f, R * .15f, new int[]{0xFF53628F, 0xFF252E4C, 0xFF0B0F1D}, null, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * a)); c.drawPath(path, p); stroke(new LinearGradient(0, -R * .15f, 0, R * .15f, Ui.al(Ui.CYAN, .9f * a), Ui.al(Ui.CYAN, .12f * a), Shader.TileMode.CLAMP), Ui.dp(1.1f)); c.drawPath(path, p); path.reset(); path.moveTo(Q - R * .045f, -R * .07f); path.cubicTo(Q, -R * .02f, Q + R * .01f, R * .05f, Q - R * .02f, R * .11f); path.moveTo(Q + R * .01f, -R * .09f); path.cubicTo(Q + R * .045f, -R * .03f, Q + R * .045f, R * .04f, Q + R * .02f, R * .09f); stroke(null, R * .013f); p.setStrokeCap(Paint.Cap.ROUND); p.setColor(Ui.al(0xFF02040A, .55f * a)); c.drawPath(path, p);
        if (state == SAFE) { dig.setTextSize(R * .27f); dig.setLetterSpacing(.12f); dig.setTextAlign(Paint.Align.CENTER); dig.setColor(Ui.al(0xFF04060D, .8f * a)); c.drawText("???", R * .012f, Ui.cap(dig, -R * .01f) + R * .014f, dig); dig.setColor(Ui.al(Ui.mix(col, -1, .35f), .95f * a)); c.drawText("???", 0, Ui.cap(dig, -R * .01f), dig); dig.setTextAlign(Paint.Align.LEFT); dig.setLetterSpacing(0); }
        c.restore();
    }
    void top(float L, float Q, float R, float g, boolean move) { if (move) path.moveTo(L, -R * .235f - g); path.cubicTo(L * .70f, -R * .315f - g, L * .25f, -R * .245f - g, R * .12f, -R * .262f - g); path.cubicTo(Q * .45f, -R * .272f - g, Q * .80f, -R * .20f - g, Q, -R * .125f - g * .5f); }
    void bottom(float L, float Q, float R, float g) { path.moveTo(Q, R * .125f + g * .5f); path.cubicTo(Q * .82f, R * .20f + g, Q * .50f, R * .235f + g, R * .15f, R * .245f + g); path.cubicTo(L * .20f, R * .262f + g, L * .62f, R * .305f + g, L * .985f, R * .235f + g); }
    /** Kształt opaski: szeroka po lewej, zebrana przy węźle, z lekko falującą krawędzią. */
    void cloth(float L, float Q, float R, float g) { path.reset(); top(L, Q, R, g, true); path.lineTo(Q, R * .125f + g * .5f); path.cubicTo(Q * .82f, R * .20f + g, Q * .50f, R * .235f + g, R * .15f, R * .245f + g); path.cubicTo(L * .20f, R * .262f + g, L * .62f, R * .305f + g, L * .985f, R * .235f + g); path.cubicTo(L * 1.03f, R * .08f, L * 1.035f, -R * .10f, L, -R * .235f - g); path.close(); }
}
