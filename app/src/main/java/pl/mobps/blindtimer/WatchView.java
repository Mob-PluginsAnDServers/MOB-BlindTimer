package pl.mobps.blindtimer;

import android.content.Context;
import android.graphics.*;
import android.os.SystemClock;
import android.view.MotionEvent;

/** Tarcza stopera z wersji 9. Opaskę i logikę odsłaniania dzieli z wyświetlaczem LED. Ruch podczas liczenia jest celowo nieregularny. */
final class WatchView extends DialView {
    final Ui.Spring press = new Ui.Spring(0, 620, .62f), run = new Ui.Spring(0, 60, 1f); final float[] ang = new float[3]; boolean mono; Runnable tap;
    final Paint lab = Ui.text(Ui.bold, 12, Ui.TXT2, Paint.Align.LEFT), unit = Ui.text(Ui.medium, 13, Ui.TXT3, Paint.Align.CENTER);
    WatchView(Context c) { super(c); time = "0.00"; colors(IDLE); f1 = a1; f2 = a2; }
    float radius() { return Math.min(getWidth() / 2.36f, getHeight() / 2.42f); }
    float cy() { return getHeight() / 2f + radius() * .09f; }
    float topEdge() { return cy() - radius() * .52f; }
    String fmt(long ms) { return MainActivity.format(ms); }
    /** Z dużym przyciskiem trzyma jeden kolor, z klasycznym zmienia go razem ze stanem. */
    void colors(int st) { if (st == OVER) { a1 = Ui.CORAL; a2 = 0xFFFF1F5A; } else if (mono) { a1 = th[0]; a2 = Ui.mix(th[0], th[2], .35f); } else if (st == RUN) { a1 = Ui.CORAL; a2 = Ui.CORAL2; } else if (st == STOP) { a1 = Ui.AMBER; a2 = Ui.AMBER2; } else { a1 = th[1]; a2 = th[2]; } }
    void show(int st, String lb, String tm, boolean hide) { super.show(st, lb, tm, hide); run.to = st == RUN ? 1 : 0; }
    public boolean onTouchEvent(MotionEvent e) {
        if (tap == null) return super.onTouchEvent(e); float dx = e.getX() - getWidth() / 2f, dy = e.getY() - cy(), r = radius() * 1.05f;
        if (e.getActionMasked() == MotionEvent.ACTION_DOWN) { if (dx * dx + dy * dy > r * r) return false; press.to = 1; performClick(); invalidate(); return true; }
        if (e.getActionMasked() == MotionEvent.ACTION_UP || e.getActionMasked() == MotionEvent.ACTION_CANCEL) { press.to = 0; invalidate(); } return true;
    }
    public boolean performClick() { super.performClick(); if (tap != null) tap.run(); return true; }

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
}
