package pl.mobps.blindtimer;

import android.content.Context;
import android.graphics.*;
import android.os.SystemClock;
import android.view.HapticFeedbackConstants;
import android.view.MotionEvent;
import android.view.View;

/**
 * Wielki podświetlany przycisk, taki jak w timerach z TikToka: czarna podstawa i świecąca kopuła, która naprawdę się zapada.
 * Reaguje w chwili uderzenia. Uderzenie całą dłonią (kilka palców naraz) liczy się jako jedno.
 */
final class DomeView extends View {
    int[] th = Ui.THEMES[0]; static final long BOUNCE = 170;
    String text = "START", old = ""; boolean off, ambient = true, held; float tt = 1, entry = 1, flash, wave = 1; long last, hitAt = -9999; Runnable tap, down, up; float tiltX, tiltY, sx, sy;
    final Ui.Spring press = new Ui.Spring(0, 1500, .55f), dim = new Ui.Spring(0, 90, 1); final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG | Paint.DITHER_FLAG); final Path path = new Path();
    DomeView(Context c) { super(c); setClickable(true); setFocusable(true); setContentDescription(text); }
    float radius() { return Math.min(getWidth() / 2.10f, getHeight() / 2.16f); }
    float cy() { return getHeight() / 2f - radius() * .035f; }
    void set(String s, boolean dead) { if (!s.equals(text)) { old = text; text = s; tt = 0; } off = dead; dim.to = dead ? 1 : 0; setContentDescription(s); invalidate(); }
    boolean busy() { return held || SystemClock.uptimeMillis() - hitAt < 350; }
    public boolean onTouchEvent(MotionEvent e) {
        int a = e.getActionMasked();
        if (a == MotionEvent.ACTION_DOWN) { float dx = e.getX() - getWidth() / 2f, dy = e.getY() - cy(), r = radius() * 1.04f; if (dx * dx + dy * dy > r * r) return false; held = true; press.to = 1; press.vel = Math.max(press.vel, 28); invalidate(); long now = SystemClock.uptimeMillis(); if (now - hitAt > BOUNCE) { hitAt = now; performClick(); } return true; }
        if (a == MotionEvent.ACTION_UP || a == MotionEvent.ACTION_CANCEL) { if (held && up != null) up.run(); held = false; press.to = 0; invalidate(); } return true;
    }
    public boolean performClick() { super.performClick(); if (!off) { flash = 1; wave = 0; } performHapticFeedback(HapticFeedbackConstants.LONG_PRESS); if (down != null) down.run(); if (tap != null) tap.run(); invalidate(); return true; }

    Paint f(Shader s) { p.setStyle(Paint.Style.FILL); p.setShader(s); p.setColor(-1); return p; }
    void disc(Canvas c, float x, float y, float r, Shader s, float a) { f(s); p.setAlpha((int) (255 * Ui.cl(a))); c.drawCircle(x, y, r, p); }
    void ring(Canvas c, float x, float y, float r, float w, Shader s, float a) { f(s); p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(w); p.setAlpha((int) (255 * Ui.cl(a))); c.drawCircle(x, y, r, p); }
    static Shader v(float y0, float y1, int... col) { return new LinearGradient(0, y0, 0, y1, col, null, Shader.TileMode.CLAMP); }

    protected void onDraw(Canvas c) {
        long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.min(.05f, (now - last) / 1000f), t = now / 1000f; last = now; boolean m = press.step(dt) | dim.step(dt); tt = Math.min(1, tt + dt / .3f); flash = Math.max(0, flash - dt * 2.6f); wave = Math.min(1, wave + dt / .6f); sx += (tiltX - sx) * Math.min(1, dt * 5); sy += (tiltY - sy) * Math.min(1, dt * 5);
        float R = radius(), x = getWidth() / 2f, y = cy(), e = Ui.ENTER.getInterpolation(Ui.cl(entry)), A = Ui.cl(entry * 1.8f), k = Math.max(-.12f, Math.min(1.12f, press.v)), d = Ui.cl(dim.v), on = 1 - d, br = ambient ? .5f + .5f * (float) Math.sin(t * 1.5f) : .5f;
        c.save(); float z = Ui.lerp(.82f, 1, e); c.scale(z, z, x, y); int led = Ui.mix(th[0], 0xFF7A1024, d), hot = Ui.mix(Ui.mix(th[0], -1, .93f), 0xFFB23A4E, d);
        // zielone światło na blacie
        float g = R * 1.42f, ga = A * (.36f + .07f * br + .34f * flash + .12f * Ui.cl(k)) * Ui.lerp(1, .25f, d); disc(c, x, y + R * .03f, g, new RadialGradient(x, y + R * .03f, g, new int[]{Ui.al(led, ga), Ui.al(led, ga), Ui.al(led, ga * .36f), Ui.al(led, ga * .10f), Ui.al(led, 0)}, new float[]{0, .66f, .78f, .90f, 1}, Shader.TileMode.CLAMP), 1);
        if (wave < 1) { float w = Ui.out(wave); for (int i = 3; i > 0; i--) ring(c, x, y, R * (1 + .34f * w), Ui.dp(2) * i * i * .7f, null, 0); p.setShader(null); for (int i = 3; i > 0; i--) { p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(Ui.dp(1.6f) * i * i); p.setColor(Ui.al(led, A * .30f / i * (1 - wave) * (1 - wave))); c.drawCircle(x, y, R * (1 + .30f * w), p); } }
        // podstawa: cień, bok i górny kołnierz z czarnego plastiku
        disc(c, x, y + R * .13f, R * 1.09f, new RadialGradient(x, y + R * .13f, R * 1.09f, new int[]{0xFF000000, 0xE6000000, 0}, new float[]{0, .88f, 1}, Shader.TileMode.CLAMP), A);
        disc(c, x, y + R * .062f, R, v(y - R, y + R * 1.06f, 0xFF171C22, 0xFF0A0C10, 0xFF020304), A); ring(c, x, y + R * .062f, R - Ui.dp(.7f), Ui.dp(1.4f), v(y, y + R * 1.06f, 0, Ui.al(led, .10f), Ui.al(led, .22f * on + .08f)), A);
        disc(c, x, y, R, new LinearGradient(x - R * .5f, y - R, x + R * .4f, y + R, new int[]{0xFF49525E, 0xFF20262E, 0xFF12161C, 0xFF0B0E12}, new float[]{0, .28f, .65f, 1}, Shader.TileMode.CLAMP), A); ring(c, x, y, R - Ui.dp(.7f), Ui.dp(1.3f), new LinearGradient(x - R * .6f, y - R, x + R * .5f, y + R, new int[]{Ui.al(-1, .62f), Ui.al(-1, .08f), Ui.al(-1, .03f), Ui.al(-1, .16f)}, null, Shader.TileMode.CLAMP), A);
        // światło kopuły odbite od kołnierza
        disc(c, x, y, R * .985f, new RadialGradient(x, y, R * .985f, new int[]{0, 0, Ui.al(led, .55f * (on * .85f + .15f) * (1 + .5f * flash)), Ui.al(led, .06f), 0}, new float[]{0, .80f, .84f, .95f, 1}, Shader.TileMode.CLAMP), A);
        // gniazdo
        float rg = R * .845f; disc(c, x, y, rg, v(y - rg, y + rg, 0xFF000000, 0xFF050706, Ui.mix(0xFF050706, led, .30f)), A);
        // kopuła: skok w dół przy naciśnięciu
        float rd = R * .80f, up = R * .085f * (1 - k), top = y - up + R * .012f; int side = Ui.mix(Ui.mix(led, 0xFF000000, .62f), led, .25f * flash); int n = Math.max(1, (int) Math.ceil(up / Ui.dp(1.2f))); f(null); for (int i = 0; i <= n; i++) { float q = i / (float) n; p.setColor(Ui.al(Ui.mix(Ui.mix(side, 0xFF000000, .45f), side, q), A)); c.drawCircle(x, Ui.lerp(y + R * .012f, top, q), rd, p); }
        float I = (.86f + .05f * br + .22f * flash + .10f * Ui.cl(k)); int mid = Ui.mix(led, 0xFF000000, Ui.cl(.96f - I)), edge = Ui.mix(led, Ui.mix(led, 0xFF000000, .86f), .52f - .18f * flash);
        disc(c, x, top, rd, new RadialGradient(x - rd * .04f, top - rd * .05f, rd * 1.05f, new int[]{Ui.mix(mid, hot, .62f + .30f * flash), Ui.mix(mid, hot, .30f + .3f * flash), mid, Ui.mix(mid, edge, .55f), edge}, new float[]{0, .26f, .55f, .84f, 1}, Shader.TileMode.CLAMP), A);
        // diody widoczne przez mleczny plastik
        c.save(); path.reset(); path.addCircle(x, top, rd, Path.Direction.CW); c.clipPath(path);
        for (int i = 0; i < 7; i++) { double an = i * Math.PI / 3 + .35; float rr = i == 6 ? 0 : rd * .33f, lx = x + (float) Math.cos(an) * rr + sx * rd * .03f, ly = top + (float) Math.sin(an) * rr + sy * rd * .03f, lr = rd * (i == 6 ? .34f : .27f); f(new RadialGradient(lx, ly, lr, new int[]{Ui.al(hot, (.50f + .4f * flash) * (on * .85f + .15f)), Ui.al(hot, .16f * on), Ui.al(hot, 0)}, new float[]{0, .45f, 1}, Shader.TileMode.CLAMP)); p.setAlpha((int) (255 * A)); c.drawCircle(lx, ly, lr, p); }
        // wypukłość: cień u dołu, miękki blask u góry
        f(v(top + rd * .25f, top + rd, 0, Ui.al(Ui.mix(led, 0xFF000000, .88f), .42f))); p.setAlpha((int) (255 * A)); c.drawCircle(x, top, rd, p); if (k > 0) disc(c, x, top, rd, new RadialGradient(x, top + rd * .10f, rd * 1.02f, new int[]{0, 0, Ui.al(Ui.mix(led, 0xFF000000, .93f), .62f * Ui.cl(k))}, new float[]{0, .78f, 1}, Shader.TileMode.CLAMP), A);
        path.reset(); path.addOval(x - rd * .70f + sx * rd * .07f, top - rd * .955f + sy * rd * .05f, x + rd * .70f + sx * rd * .07f, top - rd * .26f + sy * rd * .05f, Path.Direction.CW); f(v(top - rd * .955f, top - rd * .26f, Ui.al(-1, .60f * (1 - .45f * Ui.cl(k)) * Ui.lerp(1, .3f, d)), Ui.al(-1, .10f), Ui.al(-1, 0))); p.setAlpha((int) (255 * A)); c.drawPath(path, p); c.restore();
        ring(c, x, top, rd - Ui.dp(1), Ui.dp(1.6f), v(top - rd, top + rd, Ui.al(-1, .75f * Ui.lerp(1, .35f, d)), Ui.al(-1, .08f), Ui.al(led, .55f)), A);
        // napis wytłoczony w kopule
        float w = Ui.ENTER.getInterpolation(tt); if (tt < 1) label(c, old, x, top - w * rd * .16f, rd, 1 - Ui.cl(w * 1.7f), d); label(c, text, x, top + (1 - w) * rd * .16f, rd, w * A, d); c.restore();
        if (m || tt < 1 || flash > 0 || wave < 1 || entry < 1 || ambient && !off) postInvalidateOnAnimation(); else last = 0;
    }
    void label(Canvas c, String s, float x, float y, float rd, float a, float d) { if (a <= 0) return; Paint q = Ui.text(Ui.bold, 10, 0, Paint.Align.CENTER); q.setTextSize(rd * .34f); q.setLetterSpacing(.05f); float w = q.measureText(s), mx = rd * 1.36f; if (w > mx) q.setTextSize(q.getTextSize() * mx / w); y += rd * .05f; float o = q.getTextSize() * .030f, b = Ui.cap(q, y); q.setColor(Ui.al(-1, .55f * a * (1 - .8f * d))); c.drawText(s, x, b + o, q); q.setColor(Ui.al(Ui.mix(Ui.mix(th[0], 0xFF000000, .84f), 0xFFE4A3AE, d), .92f * a)); c.drawText(s, x, b, q); }
}
