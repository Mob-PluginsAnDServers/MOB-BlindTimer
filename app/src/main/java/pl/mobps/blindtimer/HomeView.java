package pl.mobps.blindtimer;

import android.animation.ValueAnimator;
import android.content.Context;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.*;

/** Ekran główny: marka u góry, wyświetlacz, a pod nim jak największy przycisk. Sam dobiera proporcje do ekranu. */
final class HomeView extends ViewGroup {
    final LinearLayout brand; final DeckButton gear, reset, deck; final DomeView dome; final DialView led; final WatchView watch; DialView dial; boolean big = true; final InfoCard card; int it, ib;
    HomeView(Context c) {
        super(c); setClipChildren(false); brand = new LinearLayout(c); brand.setGravity(Gravity.CENTER_VERTICAL); ImageView lg = new ImageView(c); lg.setImageResource(R.drawable.logo); brand.addView(lg, new LinearLayout.LayoutParams(Ui.px(42), Ui.px(42))); LinearLayout tx = new LinearLayout(c); tx.setOrientation(LinearLayout.VERTICAL); tx.setPadding(Ui.px(10), 0, 0, 0); TextView a = SettingsView.tvs(c, Ui.bold, 16, Ui.TXT, "BLIND TIMER"); a.setLetterSpacing(.14f); tx.addView(a); TextView b = SettingsView.tvs(c, Ui.medium, 12.5f, Ui.INDIGO, "by BenioYouTube"); b.setLetterSpacing(.03f); b.setPadding(0, Ui.px(3), 0, 0); tx.addView(b); brand.addView(tx);
        gear = new DeckButton(c, DeckButton.ICON, "tune", "Ustawienia"); dial = led = new DialView(c); watch = new WatchView(c); deck = new DeckButton(c, DeckButton.PRIMARY, "play", "START"); deck.onDown = true; card = new InfoCard(c); reset = new DeckButton(c, DeckButton.GLASS, "reset", "RESET"); dome = new DomeView(c); addView(dome); addView(card); addView(led); addView(watch); addView(deck); addView(brand); addView(gear); addView(reset);
    }
    /** Dowolne połączenie: LED albo stoper, wielka kopuła albo klasyczny przycisk, i kolor. */
    void style(boolean ledOn, boolean bigOn, int theme) {
        dial = ledOn ? led : watch; big = bigOn; led.setVisibility(ledOn ? VISIBLE : GONE); watch.setVisibility(ledOn ? GONE : VISIBLE); dome.setVisibility(big ? VISIBLE : GONE); deck.setVisibility(big ? GONE : VISIBLE);
        watch.mono = big; led.theme(theme); watch.theme(theme); dome.th = Ui.THEMES[theme]; dome.invalidate(); led.entry = watch.entry = dome.entry = dial.entry; requestLayout();
    }
    void main(String icon, String text, int c1, int c2, boolean dead) { deck.set(icon, text, c1, c2, dead); dome.set(text, dead); }
    boolean busy() { return big && dome.busy(); }
    float fxY() { return big ? dome.getTop() + dome.cy() : dial.getTop() + dial.cy(); }
    float fxR() { return big ? dome.radius() : dial.radius(); }
    void insets(int t, int b) { it = t; ib = b; requestLayout(); }
    protected void onMeasure(int ws, int hs) { setMeasuredDimension(MeasureSpec.getSize(ws), MeasureSpec.getSize(hs)); }
    void put(View v, int l, int t, int w, int h) { v.measure(MeasureSpec.makeMeasureSpec(w, MeasureSpec.EXACTLY), MeasureSpec.makeMeasureSpec(h, MeasureSpec.EXACTLY)); v.layout(l, t, l + w, t + h); }
    protected void onLayout(boolean ch, int l0, int t0, int r0, int b0) {
        int W = r0 - l0, H = b0 - t0, w = Math.min(W, Ui.px(560)), x = (W - w) / 2, g = Ui.px(Ui.GUTTER), avail = H - it - ib; float k = Ui.cl((avail / Ui.d - 500) / 240);
        int top = Ui.px(Ui.lerp(54, 62, k)), gs = Ui.px(48), ty = it + Ui.px(4); put(brand, x + g - Ui.px(4), ty, w - 2 * g - gs - Ui.px(8), top); put(gear, x + w - g - gs, ty + (top - gs) / 2, gs, gs);
        boolean isLed = dial == led; int ledH = Math.min(Ui.px(30) + Math.round(w * .43f / 1.62f), Math.round(avail * .24f));
        if (!big) {
            // klasyczny przycisk: RESET i START obok siebie na dole
            int bh = Ui.px(Ui.lerp(66, isLed ? 104 : 84, k)), cd = Ui.px(Ui.lerp(118, 146, k)), gap = Ui.px(Ui.lerp(4, 12, k)), dy = H - ib - Ui.px(Ui.lerp(8, 18, k)) - bh, rs = bh + Ui.px(4); put(reset, x + g, dy, rs, bh); put(deck, x + g + rs + Ui.px(8), dy - Ui.px(4), w - 2 * g - rs - Ui.px(4), bh + Ui.px(8));
            int cy = dy - gap - cd, d0 = ty + top, room = Math.max(Ui.px(120), cy - gap / 2 - d0); put(card, x + g - Ui.px(8), cy, w - 2 * g + Ui.px(16), cd); if (isLed) put(dial, 0, d0 + (room - ledH) / 2, W, ledH); else put(dial, 0, d0, W, room); return;
        }
        // wielki przycisk dostaje całe pozostałe miejsce, do szerokości ekranu; gdy jest ciasno, RESET idzie w róg obok kopuły
        int rh = Ui.px(Ui.lerp(44, 56, k)), rw = Ui.px(Ui.lerp(150, 190, k)), cd = Ui.px(Ui.lerp(114, 124, k)), dh = isLed ? ledH : Math.round(avail * Ui.lerp(.27f, .30f, k)), used = Ui.px(4) + top + dh + cd + Ui.px(Ui.lerp(6, 16, k)); boolean corner = avail - used - rh < w * .86f; if (corner) rw = rh = Ui.px(58); else used += rh;
        int size = Math.min(Math.round(w * 1.02f), avail - used - Ui.px(6)), free = Math.max(0, avail - used - size), y = ty + top + Math.round(free * .16f); put(dial, 0, y, W, dh); y += dh + Math.round(free * .10f); put(card, x + g - Ui.px(8), y, w - 2 * g + Ui.px(16), cd); y += cd;
        int by = H - ib - Ui.px(Ui.lerp(6, 16, k)) - rh; put(reset, corner ? x + Ui.px(10) : (W - rw) / 2, by, rw, rh); int room = (corner ? by + rh : by) - y; put(dome, (W - Math.min(W, size + Ui.px(8))) / 2, y + Math.max(0, (room - size) / 2), Math.min(W, size + Ui.px(8)), Math.min(room, size));
    }
    void enter(final boolean anim) {
        setVisibility(VISIBLE); if (!anim) { dial.entry = card.entry = dome.entry = 1; dome.invalidate(); for (int i = 0; i < getChildCount(); i++) { getChildAt(i).setAlpha(1); getChildAt(i).setTranslationY(0); } dial.invalidate(); card.invalidate(); return; }
        dial.entry = card.entry = dome.entry = 0; ValueAnimator v = ValueAnimator.ofFloat(0, 1.25f); v.setDuration(1150); v.setInterpolator(null); v.addUpdateListener(new ValueAnimator.AnimatorUpdateListener() { public void onAnimationUpdate(ValueAnimator a) { float t = (Float) a.getAnimatedValue(); dial.entry = Ui.cl(t); card.entry = Ui.cl((t - .18f) / .8f); dome.entry = Ui.cl((t - .26f) / .85f); dome.invalidate(); dial.invalidate(); card.invalidate(); } }); v.start();
        View[] s = {brand, gear, reset, deck}; for (int i = 0; i < s.length; i++) { boolean up = i > 1; s[i].setAlpha(0); s[i].setTranslationY(Ui.dp(up ? 60 : -30)); s[i].animate().alpha(1).translationY(0).setStartDelay(up ? 220 + 60 * i : 120 + 50 * i).setDuration(620).setInterpolator(Ui.ENTER).start(); }
    }
}
