package pl.mobps.blindtimer;

import android.content.Context;
import android.graphics.*;
import android.os.SystemClock;
import android.view.View;

/** Karta pod tarczą: tryb, cel, wynik i wskaźnik celności. Nigdy nie zdradza czasu, gdy jest ukryty. */
final class InfoCard extends View {
    static final class Data { String[][] metrics = {}; int metricCol = Ui.TXT; String[][] lines = {}; String title = ""; boolean gauge, chips; float diff, tol; int tint = Ui.CYAN; }
    Data cur = new Data(), old; float t = 1, entry = 1; long last; final Ui.Spring needle = new Ui.Spring(0, 90, .42f); final RectF r = new RectF(); final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
    InfoCard(Context c) { super(c); }
    void show(Data n) { old = cur; cur = n; t = 0; if (n.gauge) { needle.set(n.diff >= 0 ? 1.1f : -1.1f); float range = Math.max(Math.max(n.tol * 4, 100), Math.abs(n.diff) * 1.18f); needle.to = n.diff / range; } StringBuilder b = new StringBuilder(n.title); for (String[] m : n.metrics) b.append(", ").append(m[0]).append(": ").append(m[1]); for (String[] l : n.lines) b.append(", ").append(l[1]); setContentDescription(b); invalidate(); }
    protected void onDraw(Canvas c) {
        long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.min(.05f, (now - last) / 1000f); last = now; t = Math.min(1, t + dt / .5f); boolean m = t > .35f && needle.step(dt); float e = Ui.ENTER.getInterpolation(Ui.cl(entry)), a = Ui.cl(entry * 2);
        c.save(); c.translate(0, (1 - e) * Ui.dp(44)); r.set(Ui.dp(8), Ui.dp(2), getWidth() - Ui.dp(8), getHeight() - Ui.dp(16)); Ui.card(c, r, Ui.dp(Ui.R_CARD), a, cur.tint, .10f); c.clipRect(r);
        if (t < 1 && old != null) body(c, old, 1 - Ui.cl(t * 5), -Ui.dp(10) * Ui.out(t), 1); body(c, cur, Ui.cl(t * 2.4f - .5f) * a, (1 - Ui.out(t)) * Ui.dp(16), t); c.restore(); if (t < 1 || m || entry < 1) postInvalidateOnAnimation(); else last = 0;
    }
    void body(Canvas c, Data d, float a, float dy, float k) {
        if (a <= 0) return; c.save(); c.translate(0, dy); float x = r.left + Ui.dp(20), R = r.right - Ui.dp(20), h = r.height(); boolean tight = h < Ui.dp(104);
        if (d.metrics.length > 0) {
            float y = d.chips ? r.top + Ui.dp(tight ? 14 : 17) : r.top + h * (d.gauge ? tight ? .135f : .165f : tight ? .24f : .23f), cw = (R - x) / Math.max(2, d.metrics.length);
            for (int i = 0; i < d.metrics.length; i++) { float mx = x + i * cw; Paint q = Ui.text(Ui.medium, 12, Ui.al(Ui.TXT3, a), Paint.Align.LEFT); c.drawText(d.metrics[i][0], mx, Ui.cap(q, y), q); Paint v = Ui.text(Ui.display, tight ? 20 : 23, Ui.al(i == d.metrics.length - 1 && i > 0 ? d.metricCol : Ui.TXT, a), Paint.Align.LEFT); v.setFontFeatureSettings("tnum"); Ui.fit(v, d.metrics[i][1], cw - Ui.dp(12)); c.drawText(d.metrics[i][1], mx, Ui.cap(v, y + Ui.dp(tight ? 20 : 23)), v); }
        }
        if (d.gauge) { gauge(c, d, x, R, r.bottom - (tight ? Ui.dp(33) : h * .305f), a, k); }
        else { int n = d.lines.length; float lh = Ui.dp(tight ? 21 : 24), y = d.metrics.length > 0 ? r.bottom - h * .20f - (n - 1) * lh * .5f : r.centerY() - (n - 1) * lh / 2 + (d.title.length() > 0 ? Ui.dp(13) : 0); if (d.chips) y = r.top + Ui.dp(tight ? 37 : 43); if (d.title.length() > 0) { Paint q = Ui.text(Ui.bold, 17, Ui.al(Ui.TXT, a), Paint.Align.LEFT); Ui.fit(q, d.title, R - x); c.drawText(d.title, x, Ui.cap(q, y - Ui.dp(d.chips ? 22 : 26)), q); }
            for (String[] l : d.lines) { Paint q = Ui.text(Ui.regular, 14.5f, Ui.al(Ui.TXT2, a), Paint.Align.LEFT); float ix = l[0].length() > 0 ? Ui.dp(28) : 0; if (ix > 0) Ui.icon(c, l[0], x + Ui.dp(9), y, Ui.dp(18), Ui.al(d.tint, a)); Ui.fit(q, l[1], R - x - ix); c.drawText(l[1], x + ix, Ui.cap(q, y), q); y += lh; } }
        c.restore();
    }
    /** Wskaźnik: środek to cel, jasne pole to tolerancja, wskazówka to Twój wynik. */
    void gauge(Canvas c, Data d, float x, float R, float y, float a, float k) {
        float mid = (x + R) / 2, half = (R - x) / 2, range = Math.max(Math.max(d.tol * 4, 100), Math.abs(d.diff) * 1.18f), z = Math.max(Ui.dp(3), d.tol / range * half), g = Ui.out(k * 1.2f); p.setStyle(Paint.Style.FILL); p.setShader(null);
        for (int i = -20; i <= 20; i++) { float px = mid + i / 20f * half * g; boolean in = Math.abs(px - mid) <= z; p.setColor(Ui.al(in ? Ui.GREEN : 0xFFB9C8E4, (in ? .9f : i % 5 == 0 ? .42f : .2f) * a)); float hh = Ui.dp(i == 0 ? 9 : i % 5 == 0 ? 6 : 4); c.drawRoundRect(px - Ui.dp(.9f), y - hh, px + Ui.dp(.9f), y + hh, Ui.dp(1), Ui.dp(1), p); }
        p.setColor(Ui.al(Ui.GREEN, .13f * a)); c.drawRoundRect(mid - z - Ui.dp(3), y - Ui.dp(12), mid + z + Ui.dp(3), y + Ui.dp(12), Ui.dp(6), Ui.dp(6), p);
        float nx = Math.max(x, Math.min(R, mid + needle.v * half)); int col = d.metricCol; RectF q = new RectF(nx - Ui.dp(2), y - Ui.dp(14), nx + Ui.dp(2), y + Ui.dp(14)); Ui.glow(c, q, Ui.dp(2), col, Ui.dp(12), .9f * a); p.setColor(Ui.al(Ui.mix(col, -1, .3f), a)); c.drawRoundRect(q, Ui.dp(2), Ui.dp(2), p);
        Paint s = Ui.text(Ui.medium, 11, Ui.al(Ui.TXT3, a), Paint.Align.LEFT); float by = y + Ui.dp(24); c.drawText("za wcześnie", x, by, s); s.setTextAlign(Paint.Align.RIGHT); c.drawText("za późno", R, by, s); s.setTextAlign(Paint.Align.CENTER); s.setColor(Ui.al(Ui.TXT2, a)); c.drawText("cel", mid, by, s);
    }
}
