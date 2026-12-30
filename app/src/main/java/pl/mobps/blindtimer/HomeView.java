package pl.mobps.blindtimer;

import android.animation.ValueAnimator;
import android.content.Context;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.*;

/** Ekran główny: marka u góry, tarcza w centrum, sterowanie w zasięgu kciuka. Sam dobiera proporcje do ekranu. */
final class HomeView extends ViewGroup {
    final LinearLayout brand; final DeckButton gear, main, reset; final DialView dial; final InfoCard card; int it, ib;
    HomeView(Context c) {
        super(c); setClipChildren(false); brand = new LinearLayout(c); brand.setGravity(Gravity.CENTER_VERTICAL); ImageView lg = new ImageView(c); lg.setImageResource(R.drawable.logo); brand.addView(lg, new LinearLayout.LayoutParams(Ui.px(42), Ui.px(42))); LinearLayout tx = new LinearLayout(c); tx.setOrientation(LinearLayout.VERTICAL); tx.setPadding(Ui.px(10), 0, 0, 0); TextView a = SettingsView.tvs(c, Ui.bold, 16, Ui.TXT, "BLIND TIMER"); a.setLetterSpacing(.14f); tx.addView(a); TextView b = SettingsView.tvs(c, Ui.medium, 12.5f, Ui.INDIGO, "by BenioYouTube"); b.setLetterSpacing(.03f); b.setPadding(0, Ui.px(3), 0, 0); tx.addView(b); brand.addView(tx);
        gear = new DeckButton(c, DeckButton.ICON, "tune", "Ustawienia"); dial = new DialView(c); card = new InfoCard(c); reset = new DeckButton(c, DeckButton.GLASS, "reset", "RESET"); main = new DeckButton(c, DeckButton.PRIMARY, "play", "START"); main.onDown = true; addView(dial); addView(card); addView(brand); addView(gear); addView(reset); addView(main);
    }
    void insets(int t, int b) { it = t; ib = b; requestLayout(); }
    protected void onMeasure(int ws, int hs) { setMeasuredDimension(MeasureSpec.getSize(ws), MeasureSpec.getSize(hs)); }
    void put(View v, int l, int t, int w, int h) { v.measure(MeasureSpec.makeMeasureSpec(w, MeasureSpec.EXACTLY), MeasureSpec.makeMeasureSpec(h, MeasureSpec.EXACTLY)); v.layout(l, t, l + w, t + h); }
    protected void onLayout(boolean ch, int l0, int t0, int r0, int b0) {
        int W = r0 - l0, H = b0 - t0, w = Math.min(W, Ui.px(520)), x = (W - w) / 2, g = Ui.px(Ui.GUTTER), avail = H - it - ib; float k = Ui.cl((avail / Ui.d - 500) / 220);
        int top = Ui.px(60), deck = Math.round(Ui.dp(Ui.lerp(66, 84, k))), cd = Math.round(Ui.dp(Ui.lerp(118, 146, k))), gap = Math.round(Ui.dp(Ui.lerp(4, 12, k))), bot = Math.round(Ui.dp(Ui.lerp(8, 18, k)));
        int gs = Ui.px(48), ty = it + Ui.px(6); put(brand, x + g - Ui.px(4), ty, w - 2 * g - gs - Ui.px(8), top); put(gear, x + w - g - gs, ty + (top - gs) / 2, gs, gs);
        int dy = H - ib - bot - deck, rs = deck + Ui.px(4); put(reset, x + g, dy, rs, deck); put(main, x + g + rs + Ui.px(8), dy - Ui.px(4), w - 2 * g - rs - Ui.px(4), deck + Ui.px(8)); int cy = dy - gap - cd; put(card, x + g - Ui.px(8), cy, w - 2 * g + Ui.px(16), cd); int d0 = ty + top; put(dial, 0, d0, W, Math.max(Ui.px(120), cy - gap / 2 - d0));
    }
    void enter(final boolean anim) {
        setVisibility(VISIBLE); if (!anim) { dial.entry = card.entry = 1; for (int i = 0; i < getChildCount(); i++) { getChildAt(i).setAlpha(1); getChildAt(i).setTranslationY(0); } dial.invalidate(); card.invalidate(); return; }
        dial.entry = card.entry = 0; ValueAnimator v = ValueAnimator.ofFloat(0, 1.25f); v.setDuration(1150); v.setInterpolator(null); v.addUpdateListener(new ValueAnimator.AnimatorUpdateListener() { public void onAnimationUpdate(ValueAnimator a) { float t = (Float) a.getAnimatedValue(); dial.entry = Ui.cl(t); card.entry = Ui.cl((t - .22f) / .8f); dial.invalidate(); card.invalidate(); } }); v.start();
        View[] s = {brand, gear, reset, main}; for (int i = 0; i < s.length; i++) { boolean up = i > 1; s[i].setAlpha(0); s[i].setTranslationY(Ui.dp(up ? 60 : -30)); s[i].animate().alpha(1).translationY(0).setStartDelay(up ? 220 + 60 * i : 120 + 50 * i).setDuration(620).setInterpolator(Ui.ENTER).start(); }
    }
}
