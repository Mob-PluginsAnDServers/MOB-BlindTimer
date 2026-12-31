package pl.mobps.blindtimer;

import android.content.Context;
import android.graphics.*;
import android.os.SystemClock;
import android.view.MotionEvent;
import android.view.View;

/** Przyciski: główny (gradient stanu), szklany (RESET, drugorzędne) i okrągła ikona. Jedna fizyka naciśnięcia dla wszystkich. */
final class DeckButton extends View {
    static final int PRIMARY = 0, GLASS = 1, ICON = 2, SOFT = 3;
    final int kind; String text, icon, oldText = "", oldIcon = ""; int c1 = Ui.GREEN, c2 = Ui.CYAN, f1 = c1, f2 = c2; float ct = 1, tt = 1, spin, tx, ty, wave = 1; boolean dim, hot, onDown, busy, ambient = true; long last; Runnable tap;
    final Ui.Spring press = new Ui.Spring(0, 700, .6f), off = new Ui.Spring(0, 120, 1), hs = new Ui.Spring(0, 120, 1); final RectF r = new RectF(); final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG | Paint.DITHER_FLAG); final Path clip = new Path();
    DeckButton(Context c, int kind, String icon, String text) { super(c); this.kind = kind; this.icon = icon; this.text = text; setClickable(true); setFocusable(true); setContentDescription(text); }
    void set(String ic, String tx, int a, int b, boolean dimmed) { f1 = Ui.mix(f1, c1, ct); f2 = Ui.mix(f2, c2, ct); if (a != c1 || b != c2) ct = 0; c1 = a; c2 = b; if (!tx.equals(text)) { oldText = text; oldIcon = icon; text = tx; icon = ic; tt = 0; } dim = dimmed; off.to = dim ? 1 : 0; setContentDescription(tx); invalidate(); }
    void hot(boolean h) { hot = h; hs.to = h ? 1 : 0; invalidate(); }
    void spin() { spin = 1; invalidate(); }
    public boolean onTouchEvent(MotionEvent e) {
        if (!isEnabled()) return false; int a = e.getActionMasked();
        if (a == MotionEvent.ACTION_DOWN) { press.to = 1; tx = e.getX(); ty = e.getY(); wave = 0; if (onDown) performClick(); else getParent().requestDisallowInterceptTouchEvent(false); }
        else if (a == MotionEvent.ACTION_UP) { boolean in = e.getX() > -20 && e.getY() > -20 && e.getX() < getWidth() + 20 && e.getY() < getHeight() + 20; if (!onDown && press.to == 1 && in) performClick(); press.to = 0; } else if (a == MotionEvent.ACTION_CANCEL) press.to = 0;
        invalidate(); return true;
    }
    public boolean performClick() { super.performClick(); if (tap != null) tap.run(); return true; }
    protected void onDraw(Canvas c) {
        long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.min(.05f, (now - last) / 1000f); last = now; boolean m = press.step(dt) | off.step(dt) | hs.step(dt); ct = Math.min(1, ct + dt / .4f); tt = Math.min(1, tt + dt / .42f); wave = Math.min(1, wave + dt / .55f); spin = Math.max(0, spin - dt / .6f);
        float w = getWidth(), h = getHeight(), pad = kind == PRIMARY ? Ui.dp(4) : Ui.dp(1), k = press.v; r.set(pad, pad, w - pad, h - pad); float rad = kind == ICON ? r.height() / 2 : kind == SOFT ? Ui.dp(16) : Ui.dp(Ui.R_CTRL); int a = Ui.mix(f1, c1, ct), b = Ui.mix(f2, c2, ct); float d = Ui.cl(off.v), z = 1 - (kind == ICON ? .08f : .035f) * k; boolean en = isEnabled(); float al = en ? 1 : .38f;
        c.save(); c.scale(z, z, w / 2, h / 2);
        if (kind == PRIMARY) {
            float pulse = ambient ? .5f + .5f * (Ui.noise(now / 900f, 5) - .5f) * 2 : .5f; if (d < 1) { c.save(); c.translate(0, Ui.dp(6)); RectF g = new RectF(r.left + Ui.dp(10), r.top + Ui.dp(8), r.right - Ui.dp(10), r.bottom); Ui.glow(c, g, rad, Ui.mix(a, b, .5f), Ui.dp(26), (.42f + .16f * pulse + .3f * k) * (1 - d)); c.restore(); }
            fill(new LinearGradient(r.left, r.top, r.right, r.bottom, Ui.mix(a, Ui.PANEL_HI, d), Ui.mix(b, Ui.PANEL, d), Shader.TileMode.CLAMP)); c.drawRoundRect(r, rad, rad, p);
            fill(new LinearGradient(0, r.top, 0, r.bottom, new int[]{Ui.al(-1, .34f - .28f * d), Ui.al(-1, .04f), Ui.al(0xFF000000, .20f)}, new float[]{0, .5f, 1}, Shader.TileMode.CLAMP)); c.drawRoundRect(r, rad, rad, p);
            p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(Ui.dp(1.2f)); p.setShader(new LinearGradient(0, r.top, 0, r.bottom, Ui.al(-1, .65f - .5f * d), Ui.al(-1, .05f), Shader.TileMode.CLAMP)); c.drawRoundRect(r.left + Ui.dp(.6f), r.top + Ui.dp(.6f), r.right - Ui.dp(.6f), r.bottom - Ui.dp(.6f), rad, rad, p);
        } else if (kind == SOFT) { fill(new LinearGradient(0, r.top, 0, r.bottom, Ui.al(0xFF273248, al), Ui.al(0xFF1A2232, al), Shader.TileMode.CLAMP)); c.drawRoundRect(r, rad, rad, p); Ui.edge(c, r, rad, al, a, 0); if (hs.v > .01f) { p.setShader(null); p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(Ui.dp(1.8f)); p.setColor(Ui.al(Ui.GREEN, hs.v)); c.drawRoundRect(r, rad, rad, p); } }
        else { if (hs.v > .01f) Ui.glow(c, r, rad, Ui.AMBER, Ui.dp(14), .5f * hs.v * (.6f + .4f * (float) Math.sin(now / 260f))); fill(new LinearGradient(0, r.top, 0, r.bottom, Ui.mix(0xFF1D2639, Ui.AMBER, .16f * hs.v), 0xFF0E131E, Shader.TileMode.CLAMP)); c.drawRoundRect(r, rad, rad, p); Ui.edge(c, r, rad, 1, Ui.AMBER, hs.v); if (hs.v > .01f) Ui.edge(c, r, rad, hs.v, Ui.AMBER, 1); }
        if (wave < 1) { clip.reset(); clip.addRoundRect(r, rad, rad, Path.Direction.CW); c.save(); c.clipPath(clip); float R = Math.max(w, h) * Ui.out(wave) * 1.1f + 1; fill(new RadialGradient(tx, ty, R, new int[]{Ui.al(-1, 0), Ui.al(-1, .26f * (1 - wave)), Ui.al(-1, 0)}, new float[]{0, .8f, 1}, Shader.TileMode.CLAMP)); c.drawCircle(tx, ty, R, p); c.restore(); }
        float e = Ui.ENTER.getInterpolation(tt);
        if (kind == PRIMARY) { if (tt < 1) content(c, oldIcon, oldText, w, h, -e, 1 - Ui.cl(e * 1.8f), d); content(c, icon, text, w, h, 1 - e, e, d); }
        else if (kind == GLASS && w > h * 1.6f) { int col = Ui.mix(Ui.TXT, Ui.AMBER, hs.v); Paint q = Ui.text(Ui.bold, 17, Ui.al(col, dim ? .55f : 1), Paint.Align.LEFT); q.setLetterSpacing(.10f); float tw = q.measureText(text), x0 = (w - tw - Ui.dp(34)) / 2; c.save(); c.rotate(-360 * Ui.MOVE.getInterpolation(spin), x0 + Ui.dp(12), h / 2); Ui.icon(c, icon, x0 + Ui.dp(12), h / 2, Ui.dp(24), Ui.al(col, dim ? .55f : 1)); c.restore(); c.drawText(text, x0 + Ui.dp(34), Ui.cap(q, h / 2), q); }
        else if (kind == GLASS) { int col = Ui.mix(Ui.TXT, Ui.AMBER, hs.v); c.save(); float iy = h / 2 - Math.min(h * .09f, Ui.dp(9)); c.rotate(-360 * Ui.MOVE.getInterpolation(spin), w / 2, iy); Ui.icon(c, icon, w / 2, iy, Ui.dp(26), Ui.al(col, dim ? .55f : 1)); c.restore(); Paint q = Ui.text(Ui.bold, 11, Ui.al(col, dim ? .5f : .85f), Paint.Align.CENTER); q.setLetterSpacing(.12f); c.drawText(text, w / 2 + Ui.dp(.6f), Ui.cap(q, h / 2 + Math.min(h * .23f, Ui.dp(20))), q); }
        else if (kind == ICON) Ui.icon(c, icon, w / 2, h / 2, Ui.dp(22), Ui.TXT);
        else { Paint q = Ui.text(Ui.medium, 15, Ui.al(Ui.TXT, al), Paint.Align.LEFT); if (text.length() == 0) { Ui.icon(c, icon, w / 2, h / 2, Ui.dp(22), Ui.al(Ui.TXT, al)); c.restore(); if (m || wave < 1) postInvalidateOnAnimation(); else last = 0; return; } float is = icon.length() > 0 ? Ui.dp(28) : 0; Ui.fit(q, text, w - is - Ui.dp(24)); float tw = q.measureText(text), x = (w - tw - is) / 2; if (is > 0) { if (busy) eq(c, x + Ui.dp(10), h / 2, now); else Ui.icon(c, icon, x + Ui.dp(10), h / 2, Ui.dp(19), Ui.al(Ui.TXT2, al)); } c.drawText(text, x + is, Ui.cap(q, h / 2), q); }
        c.restore(); if (m || ct < 1 || tt < 1 || wave < 1 || spin > 0 || busy || hs.v > .01f && kind != SOFT || kind == PRIMARY && ambient && !dim) postInvalidateOnAnimation(); else last = 0;
    }
    void content(Canvas c, String ic, String s, float w, float h, float slide, float a, float d) { if (a <= 0) return; int col = Ui.al(Ui.mix(Ui.ON_ACCENT, Ui.TXT3, d), a); Paint q = Ui.text(Ui.bold, 25, col, Paint.Align.LEFT); q.setLetterSpacing(.05f); Ui.fit(q, s, w - Ui.dp(38 + 44)); float tw = q.measureText(s), is = Ui.dp(38), x = (w - tw - is) / 2, y = h / 2 + slide * Ui.dp(16); float z = .7f + .3f * a; c.save(); c.scale(z, z, x + Ui.dp(12), y); Ui.icon(c, ic, x + Ui.dp(12), y, Ui.dp(27), col); c.restore(); c.drawText(s, x + is, Ui.cap(q, y), q); }
    void eq(Canvas c, float x, float y, long now) { p.setShader(null); p.setStyle(Paint.Style.FILL); p.setColor(Ui.GREEN); for (int i = 0; i < 4; i++) { float hh = Ui.dp(3 + 6 * Ui.noise(now / 130f, i * 9)), l = x - Ui.dp(9) + i * Ui.dp(5); c.drawRoundRect(l, y - hh, l + Ui.dp(3), y + hh, Ui.dp(1.5f), Ui.dp(1.5f), p); } }
    void fill(Shader s) { p.setStyle(Paint.Style.FILL); p.setColor(-1); p.setShader(s); }
}
