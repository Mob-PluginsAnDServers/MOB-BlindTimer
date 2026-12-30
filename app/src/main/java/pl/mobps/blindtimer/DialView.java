package pl.mobps.blindtimer;

import android.content.Context;
import android.graphics.*;
import android.os.SystemClock;
import android.view.HapticFeedbackConstants;
import android.view.MotionEvent;
import android.view.View;
import java.util.Random;

/**
 * Tarcza stopera. Podczas liczenia zakrywa ją opaska z ikony aplikacji, a po zatrzymaniu zsuwa się i odsłania czas.
 * Ruch w trakcie liczenia jest celowo nieregularny (szum), żeby nie dało się z niego odliczać sekund.
 */
final class DialView extends View {
    static final int IDLE = 0, RUN = 1, STOP = 2, HIT = 3, SAFE = 4, OVER = 5;
    int state = IDLE; String label = "GOTOWY", time = "0.00"; boolean animated = true, hidden;
    int a1 = Ui.GREEN, a2 = Ui.CYAN, f1 = a1, f2 = a2; float colT = 1, entry = 1; long last, stateAt, revealAt = -9999, bandAt = -9999, labelAt; String prevLabel = "";
    final Ui.Spring press = new Ui.Spring(0, 620, .62f), run = new Ui.Spring(0, 60, 1f), kick = new Ui.Spring(0, 300, .32f); float flash, band, bandFrom, shake; float[] ang = new float[3]; float seed = 3; final Random rnd = new Random();
    float tiltX, tiltY, sx, sy; Runnable tap;
    final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG | Paint.DITHER_FLAG), dig = Ui.text(Ui.display, 60, Ui.TXT, Paint.Align.LEFT), lab = Ui.text(Ui.bold, 12, Ui.TXT2, Paint.Align.LEFT), unit = Ui.text(Ui.medium, 13, Ui.TXT3, Paint.Align.CENTER);
    final Matrix mx = new Matrix(); final Path path = new Path(); final RectF rf = new RectF();
    DialView(Context c) { super(c); dig.setFontFeatureSettings("tnum"); setClickable(true); setFocusable(true); }

    float radius() { return Math.min(getWidth() / 2.36f, getHeight() / 2.42f); }
    float cy() { return getHeight() / 2f + radius() * .09f; }

    void show(int st, String lb, String tm, boolean hide) {
        long now = SystemClock.uptimeMillis(); f1 = Ui.mix(f1, a1, colT); f2 = Ui.mix(f2, a2, colT);
        switch (st) { case RUN: a1 = Ui.CORAL; a2 = Ui.CORAL2; break; case STOP: a1 = Ui.AMBER; a2 = Ui.AMBER2; break; case OVER: a1 = Ui.CORAL; a2 = 0xFFFF1F5A; break; default: a1 = Ui.GREEN; a2 = Ui.CYAN; }
        colT = 0; if (!lb.equals(label)) { prevLabel = label; label = lb; labelAt = now; }
        boolean cover = st == RUN || hide; if (cover != hidden) { hidden = cover; bandAt = now; bandFrom = band; if (!cover) { revealAt = now + 120; flash = 1; } else seed = rnd.nextFloat() * 900; } else if (!tm.equals(time)) revealAt = now;
        time = tm; run.to = st == RUN ? 1 : 0; state = st; stateAt = now; setContentDescription(label + (hidden ? ", czas ukryty" : ", " + time + " s")); invalidate();
    }
    void nudge() { shake = 1; invalidate(); }
    public boolean onTouchEvent(MotionEvent e) {
        float dx = e.getX() - getWidth() / 2f, dy = e.getY() - cy(), r = radius() * 1.05f;
        if (e.getActionMasked() == MotionEvent.ACTION_DOWN) { if (dx * dx + dy * dy > r * r) return false; press.to = 1; performClick(); invalidate(); return true; }
        if (e.getActionMasked() == MotionEvent.ACTION_UP || e.getActionMasked() == MotionEvent.ACTION_CANCEL) { press.to = 0; invalidate(); } return true;
    }
    public boolean performClick() { super.performClick(); if (tap != null) tap.run(); return true; }

    Shader sweep(float cx, float cy, float rot, int c1, int c2, float a) { SweepGradient s = new SweepGradient(cx, cy, new int[]{Ui.al(c1, a), Ui.al(c2, a), Ui.al(c1, a)}, null); mx.setRotate(rot, cx, cy); s.setLocalMatrix(mx); return s; }
    Paint fill(Shader s) { p.setShader(s); p.setStyle(Paint.Style.FILL); p.setColor(-1); p.setStrokeCap(Paint.Cap.BUTT); return p; }
    Paint stroke(Shader s, float w) { fill(s); p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(w); return p; }

    protected void onDraw(Canvas c) {
        long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.min(.05f, (now - last) / 1000f); last = now; float t = now / 1000f, since = (now - stateAt) / 1000f;
        colT = Math.min(1, colT + dt / .45f); press.step(dt); run.step(dt); kick.step(dt); flash = Math.max(0, flash - dt * 1.7f); shake = Math.max(0, shake - dt * 2.2f); sx += (tiltX - sx) * Math.min(1, dt * 5); sy += (tiltY - sy) * Math.min(1, dt * 5);
        float bt = Ui.cl((now - bandAt) / (hidden ? 520f : 430f)); band = hidden ? Ui.lerp(bandFrom, 1, Ui.ENTER.getInterpolation(bt)) : Ui.lerp(bandFrom, 0, bt);
        int c1 = Ui.mix(f1, a1, colT), c2 = Ui.mix(f2, a2, colT); float R = radius(), cx = getWidth() / 2f, cy = cy(), e = Ui.ENTER.getInterpolation(Ui.cl(entry)); float rv = run.v;
        c.save(); c.translate((float) Math.sin(shake * 34) * shake * Ui.dp(9), 0); float z = (1 - .018f * press.v + .02f * kick.v) * Ui.lerp(1.22f, 1, e); c.scale(z, z, cx, cy); float A = Ui.cl(entry * 1.6f);
        float breathe = animated ? .5f + .5f * (float) Math.sin(t * 1.3f) : .5f; if (rv > .01f) breathe = Ui.lerp(breathe, animated ? Ui.noise(t * 1.4f, seed) : .5f, Ui.cl(rv));

        // poświata pierścienia
        float rr = R * .925f, go = R * 1.36f, ga = A * (.40f + .16f * breathe + .44f * flash) * Ui.lerp(1, .62f, Ui.cl(rv)); fill(new ComposeShader(sweep(cx, cy, -90, c1, c2, 1), new RadialGradient(cx, cy, go, new int[]{0, 0, Ui.al(-1, ga), Ui.al(-1, ga * .42f), Ui.al(-1, ga * .12f), 0}, new float[]{0, .60f, .70f, .78f, .88f, 1}, Shader.TileMode.CLAMP), PorterDuff.Mode.DST_IN)); c.drawCircle(cx, cy, go, p);
        crown(c, cx, cy, R, c1, c2, A);
        // cień i koperta
        fill(new RadialGradient(cx, cy + R * .16f, R * 1.16f, new int[]{Ui.al(0xFF000000, .75f * A), Ui.al(0xFF000000, .6f * A), 0}, new float[]{0, .82f, 1}, Shader.TileMode.CLAMP)); c.drawCircle(cx, cy + R * .16f, R * 1.16f, p);
        fill(new LinearGradient(cx - R * .4f, cy - R, cx + R * .4f, cy + R, new int[]{Ui.mix(0xFF2B374D, c1, .05f), 0xFF141B29, 0xFF070A11}, null, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * A)); c.drawCircle(cx, cy, R, p);
        stroke(new LinearGradient(cx - R * .5f, cy - R, cx + R * .5f, cy + R, new int[]{Ui.al(-1, .5f * A), Ui.al(-1, .06f * A), Ui.al(c2, .30f * A)}, null, Shader.TileMode.CLAMP), Ui.dp(1.2f)); c.drawCircle(cx, cy, R - Ui.dp(.6f), p);
        // kanał pierścienia i światło
        stroke(null, R * .066f); p.setColor(Ui.al(0xFF04060A, A)); c.drawCircle(cx, cy, rr, p); rf.set(cx - rr, cy - rr, cx + rr, cy + rr);
        float full = 1 - .93f * Ui.cl(rv), ring = Ui.ss(.1f, 1, entry); stroke(sweep(cx, cy, -90, c1, c2, A * full), R * .030f); p.setStrokeCap(Paint.Cap.ROUND); if (ring >= 1) c.drawCircle(cx, cy, rr, p); else c.drawArc(rf, -90, 359.9f * ring, false, p);
        if (rv > .02f) for (int i = 0; i < 3; i++) {
            if (animated) ang[i] += dt * (30 + 300 * (float) Math.pow(Ui.noise(t * (.55f + .13f * i), seed + i * 17), 2)) * (i == 1 ? -1 : 1); float len = 26 + 70 * Ui.noise(t * .6f, seed + i * 7 + 3), ar = Ui.cl(rv) * A;
            int ac = i == 1 ? c2 : c1; float fr = len / 360f; SweepGradient sg = new SweepGradient(cx, cy, i == 1 ? new int[]{Ui.al(ac, .9f * ar), Ui.al(ac, 0), Ui.al(ac, 0)} : new int[]{Ui.al(ac, 0), Ui.al(ac, .9f * ar), Ui.al(ac, .9f * ar)}, new float[]{0, fr, 1}); mx.setRotate(ang[i], cx, cy); sg.setLocalMatrix(mx); stroke(sg, R * .030f); c.drawArc(rf, ang[i] + .2f, len - .4f, false, p);
            float hd = (float) Math.toRadians(ang[i] + (i == 1 ? 0 : len)); fill(null); p.setColor(Ui.al(Ui.mix(i == 1 ? c2 : c1, -1, .55f), ar)); c.drawCircle(cx + (float) Math.cos(hd) * rr, cy + (float) Math.sin(hd) * rr, R * .021f, p);
        }
        // podziałka: spokojna fala w spoczynku, nieregularne iskrzenie podczas liczenia
        for (int i = 0; i < 60; i++) {
            boolean big = i % 5 == 0; float in = Ui.cl(entry * 2.4f - i * .02f), wave = animated ? (float) Math.pow(Math.max(0, Math.cos((i / 60f - t * .07f) * 2 * Math.PI)), 14) : 0, spark = Ui.noise(t * 2.6f, seed + i * 3.7f); spark = spark * spark * spark; float b = Ui.lerp((big ? .55f : .22f) + .55f * wave, (big ? .30f : .12f) + 1.1f * spark, Ui.cl(rv)) + flash * .5f;
            double g = i / 60.0 * 2 * Math.PI; float s = (float) Math.sin(g), q = -(float) Math.cos(g), r0 = R * .83f, r1 = r0 - R * (big ? .075f : .038f) * in; stroke(null, Ui.dp(big ? 2.2f : 1.3f)); p.setStrokeCap(Paint.Cap.ROUND); p.setColor(Ui.al(Ui.mix(0xFFDCE8FF, Ui.mix(c1, c2, (1 + s) / 2), Ui.cl(.35f + wave + spark * rv)), b * in * A)); c.drawLine(cx + s * r0, cy + q * r0, cx + s * r1, cy + q * r1, p);
        }
        // szkło tarczy z paralaksą
        float ri = R * .715f; fill(new RadialGradient(cx - R * .1f + sx * R * .05f, cy - ri * .75f + sy * R * .05f, ri * 1.9f, new int[]{Ui.mix(0xFF1A2438, c1, .07f + .12f * flash), 0xFF0B1019, 0xFF05070C}, new float[]{0, .55f, 1}, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * A)); c.drawCircle(cx, cy, ri, p);
        stroke(new LinearGradient(cx, cy - ri, cx, cy + ri, new int[]{Ui.al(0xFF000000, .85f * A), Ui.al(-1, .02f * A), Ui.al(-1, .20f * A)}, null, Shader.TileMode.CLAMP), Ui.dp(1.5f)); c.drawCircle(cx, cy, ri, p);
        if (flash > 0) { fill(new RadialGradient(cx, cy, ri, Ui.al(c1, .34f * flash * flash), Ui.al(c1, 0), Shader.TileMode.CLAMP)); c.drawCircle(cx, cy, ri, p); }
        label(c, now, cx, cy - R * .40f, R, c1, A); digits(c, now, cx, cy, R, c1, A);
        // odbicie światła
        c.save(); path.reset(); path.addCircle(cx, cy, ri - Ui.dp(2), Path.Direction.CW); c.clipPath(path); path.reset(); path.addCircle(cx + sx * R * .06f, cy - ri * 1.34f + sy * R * .05f, ri * 1.25f, Path.Direction.CW); fill(new LinearGradient(0, cy - ri, 0, cy - ri * .1f, Ui.al(-1, .085f * A), Ui.al(-1, .008f * A), Shader.TileMode.CLAMP)); c.drawPath(path, p); c.restore();
        if (band > .001f && bt < 1 || band > .5f) blindfold(c, t, cx, cy, R, bt, c1, A);
        c.restore(); if (animated || entry < 1 || since < 2 || colT < 1 || bt < 1 || flash > 0 || press.v > .001f || shake > 0) postInvalidateOnAnimation(); else last = 0;
    }
    void crown(Canvas c, float cx, float cy, float R, int c1, int c2, float A) {
        float d = R * .045f * Ui.cl(press.v);
        for (int i = 0; i < 2; i++) { c.save(); if (i == 1) c.rotate(41, cx, cy); float w = R * (i == 0 ? .115f : .07f), y = cy - R * (i == 0 ? 1.165f : 1.10f) + (i == 0 ? d : 0);
            fill(new LinearGradient(cx - w, 0, cx + w, 0, new int[]{0xFF0C111B, 0xFF4A5A78, 0xFF1A2232}, null, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * A)); c.drawRect(cx - w * .62f, y, cx + w * .62f, cy - R * .97f, p);
            rf.set(cx - w, y - R * (i == 0 ? .075f : .035f), cx + w, y + R * (i == 0 ? .055f : .045f)); fill(new LinearGradient(0, rf.top, 0, rf.bottom, new int[]{Ui.mix(c1, -1, .45f), Ui.mix(c1, c2, .5f), Ui.mix(c2, 0xFF000000, .55f)}, null, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * A * (i == 0 ? 1 : .8f))); c.drawRoundRect(rf, R * .035f, R * .035f, p); c.restore(); }
    }
    void label(Canvas c, long now, float cx, float y, float R, int col, float A) {
        float k = Ui.out((now - labelAt) / 420f); lab.setTextSize(R * .088f); if (k < 1 && prevLabel.length() > 0) tracked(c, prevLabel, cx, y - k * R * .10f, Ui.al(Ui.TXT2, (1 - k) * A), R); boolean hot = state == HIT || state == SAFE || state == OVER || state == RUN; tracked(c, label, cx, y + (1 - k) * R * .10f, Ui.al(hot ? Ui.mix(col, -1, .15f) : Ui.TXT2, k * A), R);
    }
    void tracked(Canvas c, String s, float cx, float y, int col, float R) { lab.setLetterSpacing(.16f); float w = lab.measureText(s), max = R * 1.08f; if (w > max) { lab.setTextSize(lab.getTextSize() * max / w); w = max; } lab.setColor(col); c.drawText(s, cx - w / 2 + lab.getTextSize() * .08f, Ui.cap(lab, y), lab); lab.setTextSize(R * .088f); }
    void digits(Canvas c, long now, float cx, float cy, float R, int col, float A) {
        if (band > .97f) return; String s = time; dig.setTextSize(R * .50f); float w = dig.measureText(s), max = R * 1.16f; if (w > max) { dig.setTextSize(dig.getTextSize() * max / w); w = max; } float x = cx - w / 2, base = Ui.cap(dig, cy + R * .015f), age = (now - revealAt) / 1000f; int main = state == HIT || state == OVER ? Ui.mix(col, -1, .25f) : Ui.TXT;
        for (int i = 0; i < s.length(); i++) {
            String ch = s.substring(i, i + 1); float cw = dig.measureText(ch), k = age > 5 ? 1 : Ui.out((age - i * .045f) / .55f); boolean roll = Character.isDigit(ch.charAt(0)) && age < .16f + i * .07f && age >= 0; String d = roll ? String.valueOf((int) (Ui.noise(now / 28f, i * 5) * 9.99f)) : ch;
            int cc = roll ? Ui.mix(col, -1, .2f) : i > s.indexOf('.') && s.indexOf('.') >= 0 ? Ui.mix(main, col, state == IDLE ? .0f : .35f) : main; dig.setColor(Ui.al(cc, k * A * Ui.cl(1 - band * 1.4f) * (state == IDLE ? .95f : 1))); c.drawText(d, x, base + (1 - k) * R * .13f, dig); x += cw; }
        unit.setTextSize(R * .092f); unit.setColor(Ui.al(Ui.TXT3, A * Ui.cl(1 - band * 2) * Ui.cl(age * 3))); c.drawText(s.indexOf(':') >= 0 ? "minuty : sekundy" : "sekundy", cx, Ui.cap(unit, cy + R * .37f), unit);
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
