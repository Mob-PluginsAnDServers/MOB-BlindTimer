package pl.mobps.blindtimer;

import android.content.Context;
import android.content.res.ColorStateList;
import android.graphics.*;
import android.graphics.drawable.GradientDrawable;
import android.os.Build;
import android.os.SystemClock;
import android.text.*;
import android.view.*;
import android.view.accessibility.AccessibilityNodeInfo;
import android.widget.*;
import java.util.Locale;

/** Ustawienia: te same opcje co wcześniej, pogrupowane w karty. "Zapisz" leży pod kciukiem, X i Wstecz zamykają bez zapisywania. */
final class SettingsView extends FrameLayout {
    final MainActivity act; final LinearLayout col; final ScrollView scroll; final FrameLayout bar; final View fade, cap; final SwitchRow edit, safe, anim, full; final Field target, tol; final TextView preview, song; final DeckButton pick, test, save, close;
    SettingsView(final MainActivity a) {
        super(a); act = a; setClickable(true); setClipChildren(false); setVisibility(GONE); setBackgroundColor(Ui.al(Ui.INK, .86f)); Context c = a;
        col = new LinearLayout(c); col.setOrientation(LinearLayout.VERTICAL); col.setClipChildren(false); scroll = new ScrollView(c); scroll.setVerticalScrollBarEnabled(false); scroll.setOverScrollMode(OVER_SCROLL_NEVER); scroll.setClipToPadding(false); scroll.addView(col);
        FrameLayout head = new FrameLayout(c); TextView t = tv(Ui.display, 30, Ui.TXT, "Ustawienia"); head.addView(t, new LayoutParams(-2, -2, Gravity.CENTER_VERTICAL)); close = new DeckButton(c, DeckButton.ICON, "close", "Zamknij bez zapisywania"); head.addView(close, new LayoutParams(Ui.px(48), Ui.px(48), Gravity.CENTER_VERTICAL | Gravity.END)); head.setPadding(Ui.px(12), 0, Ui.px(4), 0); col.addView(head, new LinearLayout.LayoutParams(-1, Ui.px(72)));

        Card g = card("Tryb gry"); edit = new SwitchRow(c, "target", "Edit mode", "Trafisz w docelowy czas z tolerancją: zagra piosenka.", Ui.GREEN); safe = new SwitchRow(c, "shield", "Safe mode", "Nie przekraczaj docelowego czasu. Czas zobaczysz dopiero po przekroczeniu.", Ui.INDIGO); g.addView(edit); g.addView(line()); g.addView(safe);
        Card k = card("Cel"); target = new Field(c, "clock", "Docelowy czas / limit", "s", true); tol = new Field(c, "range", "Tolerancja", "ms", false); k.addView(target); k.addView(space(10)); k.addView(tol); preview = tv(Ui.regular, 14, Ui.TXT2, ""); preview.setLineSpacing(Ui.dp(3), 1); LinearLayout.LayoutParams pl = new LinearLayout.LayoutParams(-1, -2); pl.topMargin = Ui.px(12); k.addView(preview, pl);
        Card u = card("Wygląd"); u.addView(sub("Wyświetlacz")); u.addView(pair(tiles[0] = new Tile(c, 0, "LED"), tiles[1] = new Tile(c, 1, "Stoper"))); u.addView(space(18)); u.addView(sub("Przycisk")); u.addView(pair(tiles[2] = new Tile(c, 2, "Wielki"), tiles[3] = new Tile(c, 3, "Klasyczny"))); u.addView(space(18)); u.addView(colName = sub("")); LinearLayout cl = new LinearLayout(c); cl.setClipChildren(false); for (int i = 0; i < sw.length; i++) { final int n = i; sw[i] = new Swatch(c, i); sw[i].tap = new Runnable() { public void run() { look(uiLed, uiBig, n); } }; cl.addView(sw[i], new LinearLayout.LayoutParams(0, Ui.px(56), 1)); } u.addView(cl); for (int i = 0; i < 4; i++) { final int n = i; tiles[i].tap = new Runnable() { public void run() { look(n < 2 ? n == 0 : uiLed, n < 2 ? uiBig : n == 2, uiColor); } }; }
        Card s = card("Piosenka po trafieniu"); song = tv(Ui.medium, 16, Ui.TXT, ""); song.setSingleLine(true); song.setEllipsize(TextUtils.TruncateAt.MIDDLE); s.addView(song); s.addView(space(12)); LinearLayout two = new LinearLayout(c); pick = new DeckButton(c, DeckButton.SOFT, "folder", "Zmień piosenkę"); test = new DeckButton(c, DeckButton.SOFT, "play", "Odtwórz test"); two.addView(pick, new LinearLayout.LayoutParams(0, Ui.px(52), 1.12f)); View gap = new View(c); two.addView(gap, new LinearLayout.LayoutParams(Ui.px(10), 1)); two.addView(test, new LinearLayout.LayoutParams(0, Ui.px(52), 1)); s.addView(two);
        Card m = card("Animacje"); anim = new SwitchRow(c, "spark", "Animacje", "Ekran ładowania, wzory po trafieniu i ruch w tle.", Ui.CYAN); full = new SwitchRow(c, "expand", "Na cały ekran", "Wyłączone: wzory w kwadracie nad czasem.", Ui.CYAN); m.addView(anim); m.addView(line()); m.addView(full);
        LinearLayout sign = new LinearLayout(c); sign.setGravity(Gravity.CENTER); ImageView hd = new ImageView(c); hd.setImageResource(R.drawable.head); hd.setClipToOutline(true); hd.setOutlineProvider(new ViewOutlineProvider() { public void getOutline(View v, Outline o) { o.setRoundRect(0, 0, v.getWidth(), v.getHeight(), Ui.dp(6)); } }); sign.addView(hd, new LinearLayout.LayoutParams(Ui.px(26), Ui.px(26))); TextView by = tv(Ui.bold, 13, Ui.INDIGO, "by BenioYouTube"); by.setLetterSpacing(.08f); by.setPadding(Ui.px(10), 0, 0, 0); sign.addView(by); col.addView(sign, new LinearLayout.LayoutParams(-1, Ui.px(64)));
        addView(scroll, new LayoutParams(-1, -1, Gravity.CENTER_HORIZONTAL));
        fade = new View(c); fade.setBackground(new GradientDrawable(GradientDrawable.Orientation.TOP_BOTTOM, new int[]{0x0004060B, 0xF204060B, 0xFF04060B})); addView(fade, new LayoutParams(-1, Ui.px(130), Gravity.BOTTOM));
        cap = new View(c); cap.setBackground(new GradientDrawable(GradientDrawable.Orientation.BOTTOM_TOP, new int[]{0x0004060B, 0xE604060B, 0xFF04060B})); addView(cap, new LayoutParams(-1, Ui.px(40), Gravity.TOP));
        bar = new FrameLayout(c); bar.setClipChildren(false); save = new DeckButton(c, DeckButton.PRIMARY, "check", "Zapisz i zamknij"); bar.addView(save, new LayoutParams(-1, Ui.px(72))); addView(bar, new LayoutParams(-1, Ui.px(72), Gravity.BOTTOM));
        final Runnable upd = new Runnable() { public void run() { preview(); } }; target.changed = upd; tol.changed = upd; edit.changed = safe.changed = upd; anim.changed = new Runnable() { public void run() { full.setEnabled(anim.on); } };
        close.tap = new Runnable() { public void run() { act.closeSettings(); } }; save.tap = new Runnable() { public void run() { act.saveSettings(true); } }; pick.tap = new Runnable() { public void run() { act.pickSong(); } }; test.tap = new Runnable() { public void run() { act.testSong(); } };
    }
    protected void onMeasure(int ws, int hs) { int w = MeasureSpec.getSize(ws), side = Math.max(Ui.px(12), (w - Ui.px(520)) / 2); scroll.setPadding(side, scroll.getPaddingTop(), side, scroll.getPaddingBottom()); ((LayoutParams) bar.getLayoutParams()).leftMargin = ((LayoutParams) bar.getLayoutParams()).rightMargin = side + Ui.px(4); super.onMeasure(ws, hs); }
    boolean ime; void insets(int top, int bottom) {
        final boolean k = bottom > Ui.px(200); scroll.setPadding(scroll.getPaddingLeft(), top + Ui.px(8), scroll.getPaddingRight(), bottom + Ui.px(k ? 20 : 104)); ((LayoutParams) bar.getLayoutParams()).bottomMargin = bottom + Ui.px(14); fade.getLayoutParams().height = bottom + Ui.px(130); cap.getLayoutParams().height = top + Ui.px(10);
        if (k != ime) { ime = k; bar.animate().cancel(); bar.setVisibility(k ? INVISIBLE : VISIBLE); fade.setVisibility(k ? INVISIBLE : VISIBLE); if (!k) { bar.setTranslationY(Ui.dp(90)); bar.animate().translationY(0).setStartDelay(0).setDuration(420).setInterpolator(Ui.ENTER).start(); } }
        requestLayout(); if (k) postDelayed(new Runnable() { public void run() { Field f = target.ed.hasFocus() ? target : tol.ed.hasFocus() ? tol : null; if (f == null) return; android.graphics.Rect r = new android.graphics.Rect(0, 0, f.getWidth(), f.getHeight()); scroll.offsetDescendantRectToMyCoords(f, r); scroll.smoothScrollBy(0, r.top - scroll.getPaddingTop() - Ui.px(48)); } }, 80);
    }
    static TextView tvs(Context c, Typeface f, float z, int col, String s) { TextView t = new TextView(c); t.setTypeface(f); t.setTextSize(android.util.TypedValue.COMPLEX_UNIT_PX, Ui.dp(z)); t.setTextColor(col); t.setText(s); t.setIncludeFontPadding(false); return t; }
    TextView tv(Typeface f, float z, int col, String s) { return tvs(getContext(), f, z, col, s); }
    View space(int h) { View v = new View(getContext()); v.setLayoutParams(new LinearLayout.LayoutParams(-1, Ui.px(h))); return v; }
    View line() { View v = new View(getContext()); v.setBackgroundColor(0x14FFFFFF); LinearLayout.LayoutParams l = new LinearLayout.LayoutParams(-1, Math.max(1, Ui.px(1))); l.setMargins(Ui.px(56), Ui.px(4), 0, Ui.px(4)); v.setLayoutParams(l); return v; }
    Card card(String title) { Card k = new Card(getContext()); TextView t = tv(Ui.bold, 14, Ui.TXT3, title); t.setPadding(0, 0, 0, Ui.px(12)); k.addView(t); col.addView(k, new LinearLayout.LayoutParams(-1, -2)); return k; }
    static final class Card extends LinearLayout { final RectF r = new RectF(); Card(Context c) { super(c); setClipChildren(false); setClipToPadding(false); setOrientation(VERTICAL); setPadding(Ui.px(24), Ui.px(20), Ui.px(24), Ui.px(32)); setWillNotDraw(false); } protected void onDraw(Canvas c) { r.set(Ui.dp(4), Ui.dp(2), getWidth() - Ui.dp(4), getHeight() - Ui.dp(14)); Ui.card(c, r, Ui.dp(Ui.R_CARD), 1, 0, 0); } }

    boolean uiLed = true, uiBig = true; int uiColor; final Tile[] tiles = new Tile[4]; final Swatch[] sw = new Swatch[Ui.THEMES.length]; final TextView colName;
    void look(boolean led, boolean big, int color) { uiLed = led; uiBig = big; uiColor = color; colName.setText("Kolor: " + Ui.THEME_NAMES[color].toLowerCase(new Locale("pl"))); boolean[] on = {led, !led, big, !big}; for (int i = 0; i < 4; i++) tiles[i].state(on[i], big, color); for (int i = 0; i < sw.length; i++) sw[i].state(i == color); }
    TextView sub(String s) { TextView t = tv(Ui.medium, 15, Ui.TXT, s); t.setPadding(0, 0, 0, Ui.px(8)); return t; }
    LinearLayout pair(View a, View b) { LinearLayout l = new LinearLayout(getContext()); l.setClipChildren(false); LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(0, Ui.px(128), 1); p.rightMargin = Ui.px(10); l.addView(a, p); l.addView(b, new LinearLayout.LayoutParams(0, Ui.px(128), 1)); return l; }
    /** Wspólny wybór: jedno dotknięcie zaznacza, zaznaczenie narasta miękko. */
    static abstract class Pick extends View {
        boolean on; long last; Runnable tap; final Ui.Spring k = new Ui.Spring(0, 320, .8f), pr = new Ui.Spring(0, 700, .7f); final RectF r = new RectF(); final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG | Paint.DITHER_FLAG);
        Pick(Context c, String d) { super(c); setClickable(true); setFocusable(true); setContentDescription(d); }
        public void onInitializeAccessibilityNodeInfo(AccessibilityNodeInfo i) { super.onInitializeAccessibilityNodeInfo(i); i.setClassName("android.widget.RadioButton"); i.setCheckable(true); i.setChecked(on); }
        public boolean performClick() { super.performClick(); performHapticFeedback(HapticFeedbackConstants.VIRTUAL_KEY); if (tap != null) tap.run(); return true; }
        public boolean onTouchEvent(MotionEvent e) { int a = e.getActionMasked(); if (a == MotionEvent.ACTION_DOWN) pr.to = 1; if (a == MotionEvent.ACTION_UP || a == MotionEvent.ACTION_CANCEL) pr.to = 0; invalidate(); return super.onTouchEvent(e); }
        void state(boolean b) { on = b; k.to = b ? 1 : 0; invalidate(); }
        protected void onDraw(Canvas c) { long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.min(.05f, (now - last) / 1000f); last = now; boolean m = k.step(dt) | pr.step(dt); float z = 1 - .04f * pr.v; c.save(); c.scale(z, z, getWidth() / 2f, getHeight() / 2f); paint(c, Ui.cl(k.v)); c.restore(); if (m) postInvalidateOnAnimation(); else last = 0; }
        abstract void paint(Canvas c, float v);
    }
    /** Kafelek z podglądem: rysuje go ten sam kod, co ekran główny. */
    static final class Tile extends Pick {
        final int kind; final String name; final View demo; int color; Bitmap bm;
        Tile(Context c, int kind, String name) { super(c, (kind < 2 ? "Wyświetlacz: " : "Przycisk: ") + name); this.kind = kind; this.name = name; if (kind == 2) { DomeView d = new DomeView(c); d.ambient = false; demo = d; } else if (kind == 3) { DeckButton d = new DeckButton(c, DeckButton.PRIMARY, "play", "START"); d.ambient = false; demo = d; } else { DialView d = kind == 0 ? new DialView(c) : new WatchView(c); d.animated = false; d.time = kind == 0 ? "00:10:00" : "10.00"; d.stateAt = -9999; if (kind == 0) d.label = ""; demo = d; } }
        void state(boolean b, boolean big, int col) { if (demo instanceof WatchView) ((WatchView) demo).mono = big; if (demo instanceof DialView) ((DialView) demo).theme(col); if (kind == 2) ((DomeView) demo).th = Ui.THEMES[col]; if (kind == 3) { DeckButton d = (DeckButton) demo; d.c1 = d.f1 = Ui.THEMES[col][1]; d.c2 = d.f2 = Ui.THEMES[col][2]; } bm = null; state(b); }
        void paint(Canvas c, float v) {
            int w = getWidth(), h = getHeight(), ph = h - Ui.px(38); float o = Ui.dp(1.2f), rad = Ui.dp(18); int acc = Ui.GREEN; r.set(o, o, w - o, h - o); if (v > .02f) Ui.glow(c, r, rad, acc, Ui.dp(9), .35f * v); p.setStyle(Paint.Style.FILL); p.setColor(-1); p.setShader(new LinearGradient(0, 0, 0, h, 0xFF070A11, 0xFF0E1420, Shader.TileMode.CLAMP)); c.drawRoundRect(r, rad, rad, p);
            if (bm == null && w > 0) { bm = Bitmap.createBitmap(w, ph, Bitmap.Config.ARGB_8888); Canvas b = new Canvas(bm); float f = kind == 0 ? 2.5f : kind == 1 ? 2.3f : kind == 2 ? 3f : 1.9f; int dw = Math.round(w * f), dh = Math.round(ph * f); if (kind == 3) dh = Ui.px(84); int vw = kind == 3 ? dw - Ui.px(44) : dw; demo.layout(0, 0, vw, dh); b.scale(1 / f, 1 / f); b.translate((dw - vw) / 2f, (ph * f - dh) / 2f + (kind == 0 ? -Ui.dp(8) : 0)); demo.draw(b); }
            p.setShader(null); p.setColor(-1); p.setAlpha((int) (255 * Ui.lerp(.62f, 1, v))); if (bm != null) c.drawBitmap(bm, 0, Ui.dp(5), p);
            Ui.edge(c, r, rad, 1, acc, 0); if (v > .01f) { p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(Ui.dp(2)); p.setColor(Ui.al(acc, v)); c.drawRoundRect(r, rad, rad, p); }
            Paint t = Ui.text(Ui.bold, 15, Ui.mix(Ui.TXT2, Ui.TXT, v), Paint.Align.LEFT); float ty = h - Ui.dp(19), tw = t.measureText(name), s = Ui.dp(22) * v, x = (w - tw - s) / 2; if (v > .05f) Ui.icon(c, "check", x + Ui.dp(8), ty, Ui.dp(17) * v, Ui.al(acc, v)); c.drawText(name, x + s, Ui.cap(t, ty), t);
        }
    }
    static final class Swatch extends Pick {
        final int[] th; Swatch(Context c, int i) { super(c, "Kolor: " + Ui.THEME_NAMES[i]); th = Ui.THEMES[i]; }
        void paint(Canvas c, float v) { float x = getWidth() / 2f, y = getHeight() / 2f, q = Ui.dp(Ui.lerp(16, 18, v)); p.setStyle(Paint.Style.FILL); p.setColor(-1); p.setShader(new RadialGradient(x, y - q * .3f, q * 1.35f, new int[]{Ui.mix(th[0], -1, .35f), th[0], Ui.mix(th[0], 0xFF000000, .4f)}, new float[]{0, .5f, 1}, Shader.TileMode.CLAMP)); c.drawCircle(x, y, q, p); p.setShader(null); if (v > .01f) { p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(Ui.dp(2)); p.setColor(Ui.al(-1, v)); c.drawCircle(x, y, q + Ui.dp(4.5f), p); Ui.icon(c, "check", x, y, Ui.dp(20) * v, Ui.al(0xFF05080E, v)); } }
    }

    void load(boolean e, boolean s, boolean an, boolean fu, long tgt, long to, String name) { edit.init(e); safe.init(s); anim.init(an); full.init(fu); full.setEnabled(an); target.ed.setText(String.format(Locale.US, "%.2f", tgt / 1000.0)); tol.ed.setText(String.valueOf(to)); song.setText(name); scroll.scrollTo(0, 0); preview(); playing(false); }
    void playing(boolean p) { test.busy = p; test.text = p ? "Zatrzymaj" : "Odtwórz test"; test.setContentDescription(test.text); test.invalidate(); }
    Double sec() { try { double d = Double.parseDouble(target.ed.getText().toString().trim().replace(',', '.')); return d > 0 ? d : null; } catch (Exception e) { return null; } }
    long tolMs() { try { return Math.max(0, Math.min(1000, Long.parseLong(tol.ed.getText().toString().trim()))); } catch (Exception e) { return 10; } }
    void preview() {
        Double d = sec(); target.bad(d == null); if (d == null) { preview.setText("Wpisz poprawny czas, np. 1.00"); preview.setTextColor(Ui.CORAL); return; } preview.setTextColor(Ui.TXT2); long t = Math.round(d * 1000) / 10 * 10, k = tolMs() / 10 * 10; String hit = k == 0 ? "Trafienie: dokładnie " + MainActivity.formatSec(t) : "Trafienie: od " + MainActivity.formatSec(Math.max(0, t - k)) + " do " + MainActivity.formatSec(t + k); String lim = "Limit safe mode: " + MainActivity.formatSec(t);
        preview.setText(edit.on && safe.on ? hit + "\n" + lim : safe.on ? lim : edit.on ? hit : hit + "\nDziała po włączeniu Edit mode lub Safe mode."); }
    void enter(final boolean in, final Runnable end) {
        animate().cancel(); if (in) { setVisibility(VISIBLE); setAlpha(0); scroll.setTranslationY(Ui.dp(70)); bar.setTranslationY(Ui.dp(120)); for (int i = 0; i < col.getChildCount(); i++) { View v = col.getChildAt(i); v.animate().cancel(); v.setAlpha(0); v.setTranslationY(Ui.dp(26 + 14 * i)); v.animate().alpha(1).translationY(0).setStartDelay(40 + 45 * i).setDuration(520).setInterpolator(Ui.ENTER).start(); } animate().alpha(1).setDuration(220).setListener(null).start(); scroll.animate().translationY(0).setDuration(520).setInterpolator(Ui.ENTER).start(); bar.animate().translationY(0).setStartDelay(120).setDuration(560).setInterpolator(Ui.ENTER).start(); }
        else { scroll.animate().translationY(Ui.dp(60)).setDuration(240).setInterpolator(Ui.EXIT).start(); bar.animate().translationY(Ui.dp(140)).setStartDelay(0).setDuration(240).setInterpolator(Ui.EXIT).start(); animate().alpha(0).setDuration(240).withEndAction(new Runnable() { public void run() { setVisibility(GONE); if (end != null) end.run(); } }).start(); }
    }

    /** Wiersz z przełącznikiem: cały jest polem dotyku. */
    static final class SwitchRow extends View {
        final String ic, title, desc; final int col; boolean on; StaticLayout sl; long last; final Ui.Spring k = new Ui.Spring(0, 420, .72f), pr = new Ui.Spring(0, 700, .7f), en = new Ui.Spring(1, 140, 1); Runnable changed; final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG); final RectF r = new RectF();
        SwitchRow(Context c, String ic, String title, String desc, int col) { super(c); this.ic = ic; this.title = title; this.desc = desc; this.col = col; setClickable(true); setFocusable(true); }
        void init(boolean b) { on = b; k.set(b ? 1 : 0); d(); } void d() { setContentDescription(title + ". " + desc); invalidate(); }
        public void setEnabled(boolean e) { super.setEnabled(e); en.to = e ? 1 : 0; invalidate(); }
        public void onInitializeAccessibilityNodeInfo(AccessibilityNodeInfo i) { super.onInitializeAccessibilityNodeInfo(i); i.setClassName("android.widget.Switch"); i.setCheckable(true); i.setChecked(on); }
        public boolean performClick() { super.performClick(); on = !on; k.to = on ? 1 : 0; performHapticFeedback(HapticFeedbackConstants.VIRTUAL_KEY); if (changed != null) changed.run(); invalidate(); return true; }
        public boolean onTouchEvent(MotionEvent e) { if (!isEnabled()) return false; int a = e.getActionMasked(); if (a == MotionEvent.ACTION_DOWN) pr.to = 1; if (a == MotionEvent.ACTION_UP || a == MotionEvent.ACTION_CANCEL) pr.to = 0; invalidate(); return super.onTouchEvent(e); }
        protected void onMeasure(int ws, int hs) { int w = MeasureSpec.getSize(ws), tw = Math.max(1, w - Ui.px(56 + 70)); TextPaint q = new TextPaint(Paint.ANTI_ALIAS_FLAG); q.setTypeface(Ui.regular); q.setTextSize(Ui.dp(14)); q.setColor(Ui.TXT2); sl = StaticLayout.Builder.obtain(desc, 0, desc.length(), q, tw).setLineSpacing(Ui.dp(2), 1).setIncludePad(false).build(); setMeasuredDimension(w, Math.max(Ui.px(60), sl.getHeight() + Ui.px(42))); }
        protected void onDraw(Canvas c) {
            long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.min(.05f, (now - last) / 1000f); last = now; boolean m = k.step(dt) | pr.step(dt) | en.step(dt); float w = getWidth(), h = getHeight(), v = Ui.cl(k.v); if (en.v < .999f) c.saveLayerAlpha(0, 0, w, h, (int) (255 * Ui.lerp(.35f, 1, Ui.cl(en.v)))); if (pr.v > .01f) { p.setShader(null); p.setStyle(Paint.Style.FILL); p.setColor(Ui.al(-1, .05f * pr.v)); c.drawRoundRect(0, 0, w, h, Ui.dp(16), Ui.dp(16), p); }
            float y = h / 2; r.set(0, y - Ui.dp(21), Ui.dp(42), y + Ui.dp(21)); p.setStyle(Paint.Style.FILL); p.setColor(-1); p.setShader(new LinearGradient(r.left, r.top, r.right, r.bottom, Ui.mix(0xFF232D42, Ui.mix(col, 0xFF101624, .68f), v), 0xFF121826, Shader.TileMode.CLAMP)); c.drawRoundRect(r, Ui.dp(13), Ui.dp(13), p); Ui.edge(c, r, Ui.dp(13), 1, col, v); Ui.icon(c, ic, r.centerX(), y, Ui.dp(22), Ui.mix(Ui.TXT2, Ui.mix(col, -1, .2f), v));
            Paint t = Ui.text(Ui.bold, 17, Ui.TXT, Paint.Align.LEFT); float bh = sl.getHeight() + Ui.dp(24), ty = y - bh / 2; c.drawText(title, Ui.dp(56), Ui.cap(t, ty + Ui.dp(9)), t); c.save(); c.translate(Ui.dp(56), ty + Ui.dp(24)); sl.draw(c); c.restore();
            float tw = Ui.dp(54), th = Ui.dp(32), x = w - tw; r.set(x, y - th / 2, x + tw, y + th / 2); if (v > .02f) Ui.glow(c, r, th / 2, col, Ui.dp(11), .55f * v); p.setShader(new LinearGradient(x, 0, x + tw, 0, Ui.mix(0xFF0A0E17, col, v), Ui.mix(0xFF0A0E17, Ui.mix(col, Ui.CYAN, .55f), v), Shader.TileMode.CLAMP)); c.drawRoundRect(r, th / 2, th / 2, p); Ui.edge(c, r, th / 2, 1, col, v * .5f);
            float kr = Ui.dp(11.5f), st = Ui.dp(5) * pr.v, kx = Ui.lerp(x + th / 2, x + tw - th / 2, k.v); p.setShader(null); p.setColor(0x40000000); c.drawRoundRect(kx - kr - st * v, y - kr + Ui.dp(2), kx + kr + st * (1 - v), y + kr + Ui.dp(2), kr, kr, p); p.setColor(Ui.mix(0xFF8593AD, 0xFFFFFFFF, v)); c.drawRoundRect(kx - kr - st * v, y - kr, kx + kr + st * (1 - v), y + kr, kr, kr, p); if (v > .3f) Ui.icon(c, "check", kx, y, Ui.dp(14), Ui.al(0xFF0B3B33, (v - .3f) / .7f));
            if (en.v < .999f) c.restore(); if (m) postInvalidateOnAnimation(); else last = 0;
        }
    }

    /** Pole liczbowe z dużymi cyframi i przyciskami - / + pod kciuk. */
    static final class Field extends FrameLayout {
        final EditText ed; final boolean dec; Runnable changed; boolean bad; final RectF r = new RectF(); final String ic, name, un; float foc; final DeckButton minus, plus;
        Field(Context c, String ic, String name, String un, final boolean dec) {
            super(c); this.ic = ic; this.name = name; this.un = un; this.dec = dec; setWillNotDraw(false); ed = new EditText(c); ed.setBackground(null); ed.setTypeface(Ui.display); ed.setTextSize(android.util.TypedValue.COMPLEX_UNIT_PX, Ui.dp(28)); ed.setTextColor(Ui.TXT); ed.setSingleLine(true); ed.setIncludeFontPadding(false); ed.setPadding(0, 0, 0, 0); ed.setGravity(Gravity.CENTER_VERTICAL); ed.setFontFeatureSettings("tnum"); ed.setInputType(InputType.TYPE_CLASS_NUMBER | (dec ? InputType.TYPE_NUMBER_FLAG_DECIMAL : 0)); ed.setTypeface(Ui.display); ed.setFilters(new android.text.InputFilter[]{new android.text.InputFilter.LengthFilter(7)}); ed.setContentDescription(name); ed.setSelectAllOnFocus(true); ed.setImeOptions(android.view.inputmethod.EditorInfo.IME_ACTION_DONE);
            if (Build.VERSION.SDK_INT >= 29) { GradientDrawable cu = new GradientDrawable(); cu.setColor(Ui.GREEN); cu.setSize(Ui.px(2), Ui.px(28)); ed.setTextCursorDrawable(cu); }
            LayoutParams l = new LayoutParams(-1, Ui.px(44), Gravity.BOTTOM); l.leftMargin = Ui.px(16); l.rightMargin = Ui.px(124); l.bottomMargin = Ui.px(8); addView(ed, l);
            minus = new DeckButton(c, DeckButton.SOFT, "minus", ""); plus = new DeckButton(c, DeckButton.SOFT, "plus", ""); minus.setContentDescription(name + ": mniej"); plus.setContentDescription(name + ": więcej"); addView(minus, p(64)); addView(plus, p(12)); minus.tap = new Runnable() { public void run() { step(-1); } }; plus.tap = new Runnable() { public void run() { step(1); } };
            ed.addTextChangedListener(new TextWatcher() { public void beforeTextChanged(CharSequence s, int a, int b, int d) { } public void onTextChanged(CharSequence s, int a, int b, int d) { } public void afterTextChanged(Editable e) { if (changed != null) changed.run(); invalidate(); } }); ed.setOnFocusChangeListener(new OnFocusChangeListener() { public void onFocusChange(View v, boolean f) { foc = f ? 1 : 0; invalidate(); } });
        }
        LayoutParams p(int right) { LayoutParams l = new LayoutParams(Ui.px(46), Ui.px(46), Gravity.CENTER_VERTICAL | Gravity.END); l.rightMargin = Ui.px(right); return l; }
        void step(int s) { minus.performHapticFeedback(HapticFeedbackConstants.VIRTUAL_KEY); try { if (dec) { double d = Double.parseDouble(ed.getText().toString().replace(',', '.')); ed.setText(String.format(Locale.US, "%.2f", Math.max(.01, Math.round((d + s * .1) * 100) / 100.0))); } else ed.setText(String.valueOf(Math.max(0, Math.min(1000, Long.parseLong(ed.getText().toString()) + s * 10)))); } catch (Exception e) { ed.setText(dec ? "1.00" : "10"); } ed.setSelection(ed.length()); }
        void bad(boolean b) { bad = b; invalidate(); }
        protected void onMeasure(int w, int h) { super.onMeasure(w, MeasureSpec.makeMeasureSpec(Ui.px(82), MeasureSpec.EXACTLY)); }
        protected void onDraw(Canvas c) {
            r.set(0, 0, getWidth(), getHeight()); Paint q = new Paint(Paint.ANTI_ALIAS_FLAG); q.setShader(new LinearGradient(0, 0, 0, getHeight(), 0xFF070A11, 0xFF0C111B, Shader.TileMode.CLAMP)); c.drawRoundRect(r, Ui.dp(18), Ui.dp(18), q); int col = bad ? Ui.CORAL : Ui.GREEN; boolean hi = foc > 0 || bad; if (hi) { q = new Paint(Paint.ANTI_ALIAS_FLAG); q.setStyle(Paint.Style.STROKE); for (int i = 3; i >= 0; i--) { q.setStrokeWidth(Ui.dp(1.5f) + i * Ui.dp(1.6f)); q.setColor(Ui.al(col, i == 0 ? 1 : .10f)); float o = Ui.dp(1); c.drawRoundRect(r.left + o, r.top + o, r.right - o, r.bottom - o, Ui.dp(17), Ui.dp(17), q); } } else Ui.edge(c, r, Ui.dp(18), .8f, 0, 0);
            Paint t = Ui.text(Ui.medium, 13, Ui.TXT3, Paint.Align.LEFT); Ui.icon(c, ic, Ui.dp(24), Ui.dp(20), Ui.dp(16), hi ? col : Ui.TXT3); c.drawText(name, Ui.dp(38), Ui.cap(t, Ui.dp(20)), t); Paint v = Ui.text(Ui.display, 28, 0, Paint.Align.LEFT); v.setFontFeatureSettings("tnum"); Paint u = Ui.text(Ui.medium, 16, Ui.TXT3, Paint.Align.LEFT); c.drawText(un, Ui.dp(16) + v.measureText(ed.getText().toString()) + Ui.dp(8), Ui.dp(82 - 8 - 22) + Ui.dp(28) * .35f, u);
        }
    }
}
