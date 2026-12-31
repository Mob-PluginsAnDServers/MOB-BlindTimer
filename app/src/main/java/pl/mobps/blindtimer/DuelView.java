package pl.mobps.blindtimer;

import android.content.Context;
import android.graphics.*;
import android.os.SystemClock;
import android.view.*;

/** 1 na 1 na jednym telefonie. Każdy gracz ma swój wyświetlacz i swój przycisk; czasy odsłaniają się razem, gdy obaj skończą. */
final class DuelView extends ViewGroup {
    static final int WIN = 5; static final long PAUSE = 900;
    final MainActivity act; final Side[] s = new Side[2]; final DeckButton exit, again, swap; int it, ib, il, ir; long target, doneAt; boolean done, over; final RectF r = new RectF(); final Runnable reveal = new Runnable() { public void run() { reveal(); } };
    DuelView(MainActivity a, long target) {
        super(a); act = a; this.target = target; setWillNotDraw(false); setClipChildren(false); setClickable(true); setMotionEventSplittingEnabled(true);
        for (int i = 0; i < 2; i++) { final int n = i; s[i] = new Side(a, (a.uiColor + i * 3) % Ui.THEMES.length); addView(s[i]); s[i].dome.tap = new Runnable() { public void run() { press(n); } }; }
        exit = new DeckButton(a, DeckButton.ICON, "close", "Zakończ pojedynek"); again = new DeckButton(a, DeckButton.ICON, "reset", "Zacznij mecz od nowa"); swap = new DeckButton(a, DeckButton.ICON, "clock", "Zmień wyświetlacz: LED albo stoper"); addView(exit); addView(again); addView(swap); swap.tap = new Runnable() { public void run() { if (!busy()) act.duelStyle(!act.duelLed); } }; exit.tap = new Runnable() { public void run() { if (!busy()) act.closeDuel(); } }; again.tap = new Runnable() { public void run() { if (!busy()) restart(); } };
        style(a.duelLed); restart();
    }
    boolean busy() { return s[0].dome.busy() || s[1].dome.busy(); }
    void insets(int l, int t, int rr, int b) { il = l; it = t; ir = rr; ib = b; requestLayout(); }
    void restart() { for (Side q : s) q.score = 0; over = false; round(); }
    void round() { removeCallbacks(reveal); done = false; for (Side q : s) { q.st = 0; q.diff = null; q.show(DialView.IDLE, "GOTOWY", 0, false); q.dome.set("START", false); q.invalidate(); } invalidate(); }
    void press(int i) {
        long now = SystemClock.elapsedRealtime(); if (done) { if (now - doneAt < PAUSE) return; if (over) restart(); else round(); return; } Side q = s[i];
        if (q.st == 0) { q.st = 1; q.t0 = now; q.show(DialView.RUN, "LICZYSZ…", 0, true); q.dome.set("STOP", false); }
        else if (q.st == 1) { q.ms = now - q.t0; q.st = 2; q.show(DialView.SAFE, s[1 - i].st == 2 ? "SPRAWDZAM" : "CZEKASZ", 0, true); q.dome.set("CZEKAJ", false); if (s[1 - i].st == 2) postDelayed(reveal, 650); }
    }
    void reveal() {
        done = true; doneAt = SystemClock.elapsedRealtime(); long a = MainActivity.truncDiff(s[0].ms, target), b = MainActivity.truncDiff(s[1].ms, target); int w = Math.abs(a) < Math.abs(b) ? 0 : Math.abs(b) < Math.abs(a) ? 1 : -1; if (w >= 0 && ++s[w].score >= WIN) over = true;
        for (int i = 0; i < 2; i++) { Side q = s[i]; q.diff = MainActivity.signed(i == 0 ? a : b); q.show(i == w ? DialView.HIT : DialView.STOP, w < 0 ? "REMIS" : i == w ? over ? "WYGRYWASZ!" : "PUNKT!" : over ? "KONIEC MECZU" : "PUDŁO", q.ms, false); q.dome.set(over ? "REWANŻ" : "DALEJ", false); if (i == w) q.pop = 1; q.invalidate(); }
        if (w >= 0 && act.animEnabled) { Side q = s[w]; float[] p = {q.dome.getLeft() + q.dome.getWidth() / 2f, q.dome.getTop() + q.dome.cy()}; q.getMatrix().mapPoints(p); if (over) act.fx.burst(q.getLeft() + p[0], q.getTop() + p[1], q.dome.radius(), q.th[0], Ui.mix(q.th[0], -1, .5f)); act.back.energy = over ? 1 : .5f; }
        invalidate();
    }
    /** LED albo stoper, u obu graczy naraz. Wolno zmienić w każdej chwili, bo oba wyświetlacze znają stan. */
    void style(boolean led) { swap.icon = led ? "clock" : "led"; swap.invalidate(); for (Side q : s) q.style(led); }
    protected void onMeasure(int ws, int hs) { setMeasuredDimension(MeasureSpec.getSize(ws), MeasureSpec.getSize(hs)); }
    void put(View v, int l, int t, int w, int h) { v.measure(MeasureSpec.makeMeasureSpec(w, MeasureSpec.EXACTLY), MeasureSpec.makeMeasureSpec(h, MeasureSpec.EXACTLY)); v.layout(l, t, l + w, t + h); }
    protected void onLayout(boolean ch, int l0, int t0, int r0, int b0) {
        int W = r0 - l0, H = b0 - t0, bar = Ui.px(52), z = Ui.px(44), g = Ui.px(12);
        if (H >= W) { int mid = (it + H - ib) / 2, a = mid - bar / 2; put(s[1], 0, it, W, a - it); s[1].setPivotX(W / 2f); s[1].setPivotY((a - it) / 2f); s[1].setRotation(180); put(s[0], 0, a + bar, W, H - ib - a - bar); put(exit, g, a + (bar - z) / 2, z, z); put(again, W - g - z, a + (bar - z) / 2, z, z); put(swap, g + z + Ui.px(6), a + (bar - z) / 2, z, z); r.set(g + 2 * z + Ui.px(6) + g, a + Ui.dp(8), W - g - z - g, a + bar - Ui.dp(8)); }
        else { int w = (W - il - ir) / 2, top = it + bar; put(s[0], il, top, w, H - ib - top); s[1].setRotation(0); put(s[1], il + w, top, w, H - ib - top); put(exit, il + g, it + (bar - z) / 2, z, z); put(again, W - ir - g - z, it + (bar - z) / 2, z, z); put(swap, il + g + z + Ui.px(6), it + (bar - z) / 2, z, z); float c = il + w; r.set(c - Ui.dp(120), it + Ui.dp(8), c + Ui.dp(120), it + bar - Ui.dp(8)); }
    }
    protected void onDraw(Canvas c) { Ui.card(c, r, r.height() / 2, 1, 0, 0); Paint q = Ui.text(Ui.bold, 16, Ui.TXT, Paint.Align.CENTER); String t = "Cel " + MainActivity.formatSec(target) + "  •  do " + WIN + " pkt"; Ui.fit(q, t, r.width() - Ui.dp(24)); c.drawText(t, r.centerX(), Ui.cap(q, r.centerY()), q); }

    /** Połowa ekranu jednego gracza: punkty, wyświetlacz, różnica i przycisk. */
    static final class Side extends ViewGroup {
        DialView dial; final DialView led; final WatchView watch; final DomeView dome; final int[] th; int st, score; long t0, ms; String diff; float pop; long last;
        Side(MainActivity a, int theme) { super(a); setWillNotDraw(false); setClipChildren(false); setMotionEventSplittingEnabled(true); th = Ui.THEMES[theme]; dome = new DomeView(a); led = new DialView(a); watch = new WatchView(a); watch.mono = true; dial = led; addView(dome); addView(led); addView(watch); led.theme(theme); watch.theme(theme); dome.th = th; led.animated = watch.animated = dome.ambient = a.animEnabled; style(a.duelLed); a.sound(dome); }
        protected void onMeasure(int ws, int hs) { setMeasuredDimension(MeasureSpec.getSize(ws), MeasureSpec.getSize(hs)); }
        void put(View v, int l, int t, int w, int h) { v.measure(MeasureSpec.makeMeasureSpec(w, MeasureSpec.EXACTLY), MeasureSpec.makeMeasureSpec(h, MeasureSpec.EXACTLY)); v.layout(l, t, l + w, t + h); }
        void style(boolean l) { dial = l ? led : watch; led.setVisibility(l ? VISIBLE : GONE); watch.setVisibility(l ? GONE : VISIBLE); requestLayout(); invalidate(); }
        void show(int st, String lb, long ms, boolean hide) { led.show(st, lb, led.fmt(ms), hide); watch.show(st, lb, watch.fmt(ms), hide); }
        protected void onLayout(boolean ch, int l0, int t0, int r0, int b0) { int W = r0 - l0, H = b0 - t0, w = Math.min(W, Ui.px(620)), dw = Math.round(w * .66f), dh = dial == led ? Math.min(Ui.px(30) + Math.round(dw * .43f / 1.62f) + Ui.px(4), Math.round(H * .32f)) : Math.min(Math.round(H * .42f), Math.round(w * .62f)), z = Math.min(w, H - dh - Ui.px(8)); put(dial, (W - dw) / 2, 0, dw, dh); put(dome, (W - z) / 2, dh + Math.max(0, (H - dh - z) / 2), z, z); }
        protected void onDraw(Canvas c) {
            long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.min(.05f, (now - last) / 1000f); last = now; pop = Math.max(0, pop - dt * 1.6f); float y = dial.cy(), L = dial.getLeft() + dial.getWidth() / 2f - dial.radius(), R = getWidth() - L, side = Math.min(L, Ui.dp(110));
            Paint q = Ui.text(Ui.display, 40 * (1 + .35f * pop), Ui.mix(th[0], -1, .25f + .6f * pop), Paint.Align.CENTER); Ui.fit(q, "5", side * .6f); c.drawText(String.valueOf(score), L - side / 2, Ui.cap(q, y - Ui.dp(5)), q);
            float gap = Math.min(Ui.dp(9), side / 6.5f), py = y + Ui.dp(24); Paint p = new Paint(Paint.ANTI_ALIAS_FLAG); for (int i = 0; i < WIN; i++) { p.setColor(i < score ? th[0] : 0x33FFFFFF); c.drawCircle(L - side / 2 + (i - 2) * gap, py, gap * .33f, p); }
            if (diff != null) { Paint a = Ui.text(Ui.medium, 11, Ui.TXT3, Paint.Align.CENTER), b = Ui.text(Ui.display, 17, Ui.TXT, Paint.Align.CENTER); Ui.fit(a, "różnica", side - Ui.dp(12)); c.drawText("różnica", R + side / 2, Ui.cap(a, y - Ui.dp(13)), a); Ui.fit(b, diff, side - Ui.dp(12)); c.drawText(diff, R + side / 2, Ui.cap(b, y + Ui.dp(6)), b); }
            if (pop > 0) postInvalidateOnAnimation(); else last = 0;
        }
    }
}
