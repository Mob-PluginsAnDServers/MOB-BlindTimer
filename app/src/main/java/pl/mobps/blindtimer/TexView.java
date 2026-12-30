package pl.mobps.blindtimer;

import android.content.Context;
import android.graphics.*;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.view.View;
import java.util.*;

/** Animacja po trafieniu: te same wzory i czasy co wcześniej, teraz składane jak w druku matematycznym i zawsze ostre. */
final class TexView extends View {
    static final class Frame { final String tex; final int bg, fg, ms; final float size; final boolean glitch; Frame(String t, int b, int f, float s, int m, boolean g) { tex = t; bg = b; fg = f; size = s; ms = m; glitch = g; } }
    static final List<Frame> ALL = new ArrayList<>(); static final Map<String, Path> CACHE = new HashMap<>();
    private static void f(String t, int bg, int fg, float z, int ms, int n, boolean g) { for (int i = 0; i < n; i++) ALL.add(new Frame(t, bg, fg, z, ms, g)); }
    static {
        final int W = 0xFFFAFAFA, D = 0xFF111111, K = 0xFF000000, L = 0xFFFFFFFF, P = 0xFFFFB3C1, Y = 0xFFF4D35E, R = 0xFFFF6B6B;
        String eu = "\\text{Euler's formula}\n \ne^{j\\theta} = \\cos \\theta + j \\, \\sin \\theta", ta = "\\text{Taylor Series for sin(x)}\n \n\\sin(x) = \\sum_{n=0}^{\\infty} \\frac{(-1)^n x^{2n+1}}{(2n+1)!}", t3 = "\\sin(x) \\approx x - \\frac{x^3}{3!}", t5 = t3 + " + \\frac{x^5}{5!}", re = "\\Re(e^{j\\theta}) = \\cos \\theta";
        f("\\text{sech} \\, x \\, d x = \\pi", W, D, 30, 360, 1, false); f("\\int \\frac{d x}{\\sqrt{1-x^2}} = \\pi", W, D, 30, 360, 1, false); f("A = \\pi r^2", W, D, 34, 320, 1, false); f("\\Pi", K, L, 110, 220, 1, false); f("\\pi", K, L, 110, 220, 1, false); f("\\Pi", K, L, 110, 220, 1, false);
        f("\\int_0^{\\pi/2} \\cos^n \\, x \\, d x", W, D, 28, 400, 1, false); f("\\int_0^{\\infty} x^2 e^{-a x^2} \\, d x", W, D, 28, 360, 1, false); f("\\int", K, L, 120, 240, 3, false); f("\\delta(x) = \\dots", W, D, 34, 330, 1, false); f("\\int \\delta(x) \\, d x = 1", W, D, 32, 360, 1, false); f("\\partial", K, L, 110, 240, 1, false); f("\\delta", K, L, 110, 240, 1, false);
        f("\\sin^2 \\, \\theta + \\cos^2 \\, \\theta = 1", W, D, 30, 400, 1, false); f("x_i = \\tan \\theta_i", W, D, 32, 360, 1, false); f("\\sum \\theta_i \\text{ converges}", W, D, 28, 330, 1, false); f("\\theta", K, L, 110, 240, 2, false); f("\\vartheta", K, L, 110, 240, 1, false);
        f(eu, K, L, 24, 250, 4, false); f(eu, K, P, 24, 190, 3, true); f(ta, K, L, 22, 760, 1, false); f(ta, K, P, 22, 210, 1, true); f(t3, K, Y, 30, 670, 1, false); f(t5, K, Y, 28, 620, 1, false); f(t5, K, P, 28, 220, 6, true); f("E = m c^2", K, L, 48, 290, 1, false); f("F = m a", K, L, 48, 430, 1, false);
        f(re, K, R, 34, 290, 3, false); f(re, K, P, 34, 210, 3, true); f(re, K, R, 34, 290, 2, false); f(re, K, R, 34, 280, 1, false);
    }
    static void warm() { for (Frame f : ALL) path(f.tex); }
    static synchronized Path path(String s) { Path p = CACHE.get(s); if (p == null) { p = new Tex(s).parse().path; CACHE.put(s, p); } return p; }

    final boolean full; final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG); final Path clip = new Path(); final Random rnd = new Random(); final Handler h = new Handler(Looper.getMainLooper()); long t0; int idx = -1; float shift; Runnable gone;
    TexView(Context c, boolean full) { super(c); this.full = full; setClickable(true); setContentDescription("Animacja po trafieniu, dotknij, aby zamknąć"); }
    void start() { t0 = SystemClock.uptimeMillis(); invalidate(); }
    protected void onDraw(Canvas c) {
        long t = SystemClock.uptimeMillis() - t0; int i = 0, a = 0; while (i < ALL.size() && (a += ALL.get(i).ms) <= t) i++; if (i >= ALL.size()) { if (gone != null) h.post(gone); gone = null; return; }
        Frame f = ALL.get(i); if (i != idx) { idx = i; shift = f.glitch ? (rnd.nextFloat() - .5f) * .24f : 0; } draw(c, f); postInvalidateOnAnimation();
    }
    void draw(Canvas c, Frame f) {
        float w = getWidth(), hh = getHeight(); if (!full) { clip.reset(); clip.addRoundRect(0, 0, w, hh, Ui.dp(20), Ui.dp(20), Path.Direction.CW); c.clipPath(clip); } c.drawColor(f.bg); Path q = path(f.tex); RectF b = new RectF(); q.computeBounds(b, true); if (b.isEmpty()) return;
        float k = Math.min(Ui.dp(f.size) * (full ? 1.35f : .62f), Math.min(w * .84f / b.width(), hh * .78f / b.height())); c.save(); c.translate(w * (.5f + shift), hh / 2); c.scale(k, k); c.translate(-b.centerX(), -b.centerY()); p.setColor(f.fg); c.drawPath(q, p); c.restore();
    }

    // ---------- mały skład wzorów (składnia TeX) ----------
    static final class Box { float w, a, d; final Path path = new Path(); void add(Box o, float x, float y, float s) { Matrix m = new Matrix(); m.setScale(s, s); m.postTranslate(x, y); path.addPath(o.path, m); w = Math.max(w, x + o.w * s); a = Math.max(a, o.a * s - y); d = Math.max(d, o.d * s + y); } void next(Box o) { add(o, w, 0, 1); } void rule(float x, float y, float ww, float h) { path.addRect(x, y, x + ww, y + h, Path.Direction.CW); } }
    static final class Tex {
        final String s; int i; boolean lim; Tex(String s) { this.s = s; }
        static Box glyph(String t, Typeface f) { Paint p = new Paint(); p.setTypeface(f); p.setTextSize(100); Path g = new Path(); p.getTextPath(t, 0, t.length(), 0, 0, g); RectF r = new RectF(); g.computeBounds(r, true); Matrix m = new Matrix(); m.setScale(.01f, .01f); g.transform(m); Box b = new Box(); b.path.addPath(g); b.w = p.measureText(t) / 100; b.a = Math.max(0, -r.top / 100); b.d = Math.max(0, r.bottom / 100); return b; }
        static Box center(Box g) { Box b = new Box(); b.add(g, 0, -.25f - (g.d - g.a) / 2, 1); return b; }
        static Box op(Box g, float s) { Box b = new Box(); b.w = s; b.next(g); b.w += s; return b; }
        Box parse() { String[] l = s.split("\n"); if (l.length == 1) return row(false); Box[] b = new Box[l.length]; float w = 0, y = 0; for (int k = 0; k < l.length; k++) { b[k] = new Tex(l[k]).row(false); w = Math.max(w, b[k].w); } Box r = new Box(); for (Box q : b) { y += q.a; r.add(q, (w - q.w) / 2, y, 1); y += q.d + .75f; } return r; }
        String raw() { int a = ++i; while (s.charAt(i) != '}') i++; return s.substring(a, i++); }
        Box arg() { if (s.charAt(i) == '{') { i++; return row(true); } return atom(); }
        Box row(boolean grp) {
            Box r = new Box(); while (i < s.length()) { char c = s.charAt(i); if (grp && c == '}') { i++; break; } if (c == ' ') { i++; continue; } Box a = atom(); boolean li = lim; Box up = null, dn = null; while (i < s.length() && (s.charAt(i) == '^' || s.charAt(i) == '_')) { boolean u = s.charAt(i++) == '^'; if (u) up = arg(); else dn = arg(); } final float k = .7f;
                if (li) { float w = Math.max(a.w, Math.max(up == null ? 0 : up.w, dn == null ? 0 : dn.w) * k); Box b = new Box(); b.add(a, (w - a.w) / 2, 0, 1); if (up != null) b.add(up, (w - up.w * k) / 2, -a.a - .12f - up.d * k, k); if (dn != null) b.add(dn, (w - dn.w * k) / 2, a.d + .12f + dn.a * k, k); b.w += .17f; r.next(b); lim = false; continue; }
                float x = r.w + a.w; r.next(a); boolean in = a.a > 1.2f; if (dn != null) r.add(dn, in ? x - .44f : x, in ? a.d + .02f : Math.max(.17f, a.d > .5f ? a.d - .1f : .17f), k); if (up != null) r.add(up, x + .03f, in ? -a.a + up.a * k * .75f : -Math.max(.41f, a.a - .32f), k); if (up != null || dn != null) r.w += in ? .12f : .05f; } lim = false; return r; }
        Box atom() {
            lim = false; char c = s.charAt(i);
            if (c == '\\') { i++; if (!Character.isLetter(s.charAt(i))) { i++; Box b = new Box(); b.w = .2f; return b; } int st = i; while (i < s.length() && Character.isLetter(s.charAt(i))) i++; String w = s.substring(st, i);
                switch (w) {
                    case "text": return glyph(raw(), Ui.texMain); case "sin": case "cos": case "tan": case "Re": { Box b = glyph(w, Ui.texMain); int j = i; while (j < s.length() && s.charAt(j) == ' ') j++; if (j > i && j < s.length() && s.charAt(j) != '(') b.w += .17f; return b; }
                    case "int": { Box b = center(glyph("∫", Ui.texBig)); b.w += .44f; return b; } case "sum": { Box b = center(glyph("∑", Ui.texBig)); lim = true; return b; }
                    case "frac": { Box n = arg(), d = arg(); float fw = Math.max(n.w, d.w) + .12f; Box b = new Box(); b.add(n, .06f + (fw - n.w) / 2, -.41f - n.d, 1); b.add(d, .06f + (fw - d.w) / 2, -.05f + d.a, 1); b.rule(.06f, -.27f, fw, .045f); b.w = fw + .12f; lim = false; return b; }
                    case "sqrt": { Box a = arg(), g = glyph("√", Ui.texMain); float k = Math.max(1, (a.a + a.d + .2f) / (g.a + g.d)); Box b = new Box(); float y = a.d + .06f - g.d * k; b.add(g, 0, y, k); b.rule(g.w * k - .03f, y - g.a * k, a.w + .1f, .045f); b.add(a, g.w * k + .03f, 0, 1); lim = false; return b; }
                    case "pi": return glyph("π", Ui.texItal); case "theta": return glyph("θ", Ui.texItal); case "vartheta": return glyph("ϑ", Ui.texItal); case "delta": return glyph("δ", Ui.texItal); case "partial": return glyph("∂", Ui.texMain); case "Pi": return glyph("Π", Ui.texMain); case "infty": return glyph("∞", Ui.texMain); case "dots": return glyph("…", Ui.texMain); default: return op(glyph("≈", Ui.texMain), .25f);
                } }
            if (c == '{') { i++; return row(true); } i++; if (c == '-') { int j = i - 2; while (j >= 0 && s.charAt(j) == ' ') j--; boolean un = j < 0 || "{(=".indexOf(s.charAt(j)) >= 0; return un ? glyph("−", Ui.texMain) : op(glyph("−", Ui.texMain), .25f); } if (c == '+') return op(glyph("+", Ui.texMain), .25f); if (c == '=') return op(glyph("=", Ui.texMain), .28f); return glyph(String.valueOf(c), Character.isLetter(c) ? Ui.texItal : Ui.texMain);
        }
    }
}
