package pl.mobps.blindtimer;

import android.content.Context;
import android.graphics.*;
import android.os.SystemClock;
import android.view.View;
import java.util.Random;

/** Efekty wyniku (iskry po trafieniu, czerwona winieta z krzyżem po przekroczeniu) i szklane komunikaty. Nie łapie dotyku. */
final class FxView extends View {
    static final int N = 64; final float[][] q = new float[N][7]; long burstAt = -9999, failAt = -9999, noteAt = -99999; float bx, by, br, fx0; boolean good; int bc1, bc2; String note = ""; float inset; final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG); final Random rnd = new Random();
    FxView(Context c) { super(c); }
    void burst(float x, float y, float r, int c1, int c2) { bx = x; by = y; br = r; bc1 = c1; bc2 = c2; burstAt = SystemClock.uptimeMillis(); for (float[] a : q) { double g = rnd.nextDouble() * 2 * Math.PI; float v = Ui.dp(120 + 420 * rnd.nextFloat()); a[0] = (float) Math.cos(g); a[1] = (float) Math.sin(g); a[2] = v; a[3] = Ui.dp(1.2f + 2.6f * rnd.nextFloat()); a[4] = .5f + .8f * rnd.nextFloat(); a[5] = rnd.nextFloat(); a[6] = rnd.nextFloat() * 90; } invalidate(); }
    void fail() { failAt = SystemClock.uptimeMillis(); invalidate(); }
    void note(String s) { note(s, false); }
    void note(String s, boolean ok) { good = ok; note = s; noteAt = SystemClock.uptimeMillis(); announceForAccessibility(s); invalidate(); }
    void clear() { burstAt = failAt = -9999; invalidate(); }
    protected void onDraw(Canvas c) {
        long now = SystemClock.uptimeMillis(); float w = getWidth(), h = getHeight(), b = (now - burstAt) / 1000f, f = (now - failAt) / 1000f, n = (now - noteAt) / 1000f; boolean live = false;
        if (b < 1.4f) { live = true; for (int i = 0; i < 2; i++) { float k = Ui.out((b - i * .09f) / 1.1f), a = 1 - Ui.cl((b - i * .09f) / .9f); if (b < i * .09f) continue; p.setShader(null); p.setStyle(Paint.Style.STROKE); for (int j = 4; j > 0; j--) { p.setStrokeWidth(Ui.dp(2) * j * j * .7f); p.setColor(Ui.al(i == 0 ? bc1 : bc2, a * a * .26f / j)); c.drawCircle(bx, by, br * (1 + k * 1.1f), p); } } p.setStyle(Paint.Style.FILL);
            for (float[] a : q) { float k = Ui.cl(b / a[4]); if (k >= 1) continue; float dist = br * .95f + a[2] * (1 - (float) Math.exp(-b * 3.2f)) / 3.2f * 1.5f, x = bx + a[0] * dist, y = by + a[1] * dist + Ui.dp(70) * b * b, s = a[3] * (1 - k * .6f); p.setColor(Ui.al(Ui.mix(Ui.mix(bc1, bc2, a[5]), -1, .35f), (1 - k) * (1 - k * k))); c.save(); c.rotate(a[6] + b * 200, x, y); c.drawRect(x - s, y - s, x + s, y + s, p); c.restore(); } }
        if (f < 1.5f) { live = true; float a = 1 - Ui.ss(.55f, 1.45f, f); a *= Ui.cl(f * 12); p.setStyle(Paint.Style.FILL); p.setColor(-1); p.setShader(new RadialGradient(w / 2, h * .42f, h * .72f, new int[]{Ui.al(0xFFFF1744, .16f * a), Ui.al(0xFFFF1744, .30f * a), Ui.al(0xFFD0002E, .72f * a)}, new float[]{0, .55f, 1}, Shader.TileMode.CLAMP)); c.drawRect(0, 0, w, h, p); p.setShader(null);
            float s = Math.min(w, h) * .15f, k1 = Ui.out(f / .32f), k2 = Ui.out((f - .10f) / .32f), z = 1 + .12f * (1 - Ui.out(f / .5f)); c.save(); c.translate(fx0 > 0 ? fx0 : w / 2, by > 0 ? by : h * .4f); c.scale(z, z); p.setStyle(Paint.Style.STROKE); p.setStrokeCap(Paint.Cap.ROUND); for (int j = 4; j >= 0; j--) { p.setStrokeWidth(s * .34f + j * j * Ui.dp(2.2f)); p.setColor(j == 0 ? Ui.al(-1, a) : Ui.al(0xFFFF2E58, .13f * a)); c.drawLine(-s, -s, -s + 2 * s * k1, -s + 2 * s * k1, p); if (k2 > 0) c.drawLine(s, -s, s - 2 * s * k2, -s + 2 * s * k2, p); } c.restore(); }
        if (n < 2.9f) { live = true; float in = Ui.ENTER.getInterpolation(Ui.cl(n / .45f)), ou = Ui.ss(2.45f, 2.8f, n), a = in * (1 - ou); Paint t = Ui.text(Ui.medium, 15, Ui.al(Ui.TXT, a), Paint.Align.LEFT); float tw = Math.min(t.measureText(note), w - Ui.dp(96)); Ui.fit(t, note, tw); float ww = tw + Ui.dp(60), y = inset + Ui.dp(12) - (1 - in) * Ui.dp(40) - ou * Ui.dp(20); RectF r = new RectF((w - ww) / 2, y, (w + ww) / 2, y + Ui.dp(50)); p.setShader(null); p.setStyle(Paint.Style.FILL); p.setColor(Ui.al(0xFF141B29, a)); c.drawRoundRect(r, Ui.dp(25), Ui.dp(25), p); Ui.card(c, r, Ui.dp(25), a, good ? Ui.GREEN : Ui.CORAL, .22f); Ui.icon(c, good ? "check" : "alert", r.left + Ui.dp(25), r.centerY(), Ui.dp(21), Ui.al(good ? Ui.GREEN : Ui.CORAL, a)); c.drawText(note, r.left + Ui.dp(43), Ui.cap(t, r.centerY()), t); }
        if (live) postInvalidateOnAnimation();
    }
}
