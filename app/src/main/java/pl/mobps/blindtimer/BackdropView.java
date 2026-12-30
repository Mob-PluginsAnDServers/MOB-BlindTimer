package pl.mobps.blindtimer;

import android.content.Context;
import android.graphics.*;
import android.os.SystemClock;
import android.view.View;
import java.util.Random;

/** Tło: grafit, dwa miękkie światła z ekranu ładowania, pył w świetle. Światło bierze kolor stanu timera i lekko podąża za przechyleniem telefonu. */
final class BackdropView extends View {
    final Paint p = new Paint(Paint.DITHER_FLAG), bp = new Paint(Paint.FILTER_BITMAP_FLAG | Paint.DITHER_FLAG), g = new Paint(); final float[][] m = new float[22][5]; final Bitmap dot, beam;
    int from = Ui.CYAN, accent = Ui.CYAN; float mixT = 1, tx, ty, sx, sy, energy; boolean live = true; long last;
    BackdropView(Context c) {
        super(c); Random r = new Random(11); for (float[] q : m) { q[0] = r.nextFloat(); q[1] = r.nextFloat(); q[2] = .5f + r.nextFloat(); q[3] = r.nextFloat() * 9; q[4] = r.nextFloat(); }
        dot = Bitmap.createBitmap(48, 48, Bitmap.Config.ARGB_8888); Paint d = new Paint(Paint.ANTI_ALIAS_FLAG); d.setShader(new RadialGradient(24, 24, 24, new int[]{0xFFFFFFFF, 0x66FFFFFF, 0x00FFFFFF}, new float[]{0, .28f, 1}, Shader.TileMode.CLAMP)); new Canvas(dot).drawRect(0, 0, 48, 48, d);
        // miękki snop światła, taki jak na ekranie ładowania
        beam = Bitmap.createBitmap(64, 128, Bitmap.Config.ARGB_8888); int[] bpx = new int[64 * 128]; for (int y = 0; y < 128; y++) for (int x = 0; x < 64; x++) { float u = Math.abs(x - 31.5f) / 31.5f, v = y / 127f, k = (float) Math.pow(1 - u * u, 2.4) * (1 - v) * (1 - v * .4f) * Ui.ss(0, .06f, v); bpx[y * 64 + x] = Color.argb((int) (255 * Ui.cl(k)), 255, 255, 255); } beam.setPixels(bpx, 0, 64, 0, 0, 64, 128);
        // drobne ziarno: usuwa pasy w ciemnych gradientach
        Bitmap n = Bitmap.createBitmap(128, 128, Bitmap.Config.ARGB_8888); int[] px = new int[128 * 128]; for (int i = 0; i < px.length; i++) { int v = r.nextInt(2) * 255; px[i] = Color.argb(r.nextInt(7), v, v, v); } n.setPixels(px, 0, 128, 0, 0, 128, 128); g.setShader(new BitmapShader(n, Shader.TileMode.REPEAT, Shader.TileMode.REPEAT));
    }
    void accent(int c) { if (c == accent) return; from = Ui.mix(from, accent, mixT); accent = c; mixT = 0; invalidate(); }
    protected void onDraw(Canvas c) {
        long now = SystemClock.uptimeMillis(); float dt = last == 0 ? .016f : Math.min(.05f, (now - last) / 1000f); last = now; float w = getWidth(), h = getHeight(), t = now / 1000f;
        mixT = Math.min(1, mixT + dt / .7f); energy = Math.max(0, energy - dt * .9f); sx += (tx - sx) * Math.min(1, dt * 4); sy += (ty - sy) * Math.min(1, dt * 4); int a = Ui.mix(from, accent, mixT);
        c.drawColor(Ui.INK); light(c, w * .5f + sx * Ui.dp(26), h * .33f + sy * Ui.dp(20), w * 1.0f, a, .20f + energy * .18f); light(c, w * .02f - sx * Ui.dp(14), h * .98f, w * .9f, 0xFF2348B8, .15f); light(c, w * 1.02f, h * .02f, w * .7f, 0xFF17307A, .16f);
        for (int i = 0; i < 3; i++) { float sw = (float) Math.sin(t * (.11f + .04f * i) + i * 2) * 2.5f + sx * 3, bw = w * (.62f - .1f * i), bh = h * (.74f - .08f * i); c.save(); c.translate(w * (i == 0 ? .10f : i == 1 ? .92f : .52f), -h * .05f); c.rotate((i == 0 ? -17 : i == 1 ? 19 : 1) + sw); bp.setColorFilter(new PorterDuffColorFilter(Ui.mix(i == 1 ? 0xFF2F74FF : a, 0xFF3F7DFF, i == 0 ? .35f : 0), PorterDuff.Mode.SRC_IN)); bp.setAlpha((int) (255 * Ui.cl((i == 2 ? .10f : .17f) + energy * .12f))); c.drawBitmap(beam, null, new RectF(-bw / 2, 0, bw / 2, bh), bp); c.restore(); }
        // blask na "podłodze" pod tarczą
        c.save(); c.translate(w / 2, h * .655f); c.scale(1, .16f); p.setShader(new RadialGradient(0, 0, w * .52f, new int[]{Ui.al(a, .30f + energy * .2f), Ui.al(a, .07f), Ui.al(a, 0)}, new float[]{0, .5f, 1}, Shader.TileMode.CLAMP)); c.drawCircle(0, 0, w * .52f, p); c.restore();
        for (float[] q : m) {
            float y = ((q[1] - t * .008f * q[2]) % 1f + 1f) % 1f, x = q[0] + .02f * (float) Math.sin(t * .3f + q[3]), depth = q[2]; float al = (.10f + .26f * Ui.noise(t * .5f, q[3])) * Ui.ss(0, .1f, y) * Ui.ss(1, .85f, y) * (1 + energy);
            bp.setColorFilter(null); float r = Ui.dp(1.6f + 2.6f * q[4]); bp.setColor(-1); bp.setAlpha((int) (255 * Ui.cl(al))); float X = x * w + sx * Ui.dp(30) * depth, Y = y * h + sy * Ui.dp(24) * depth; c.drawBitmap(dot, null, new RectF(X - r, Y - r, X + r, Y + r), bp);
        }
        c.drawRect(0, 0, w, h, g); if (!live) last = 0; else if (energy > 0 || mixT < 1) postInvalidateOnAnimation(); else postInvalidateDelayed(33);
    }
    void light(Canvas c, float x, float y, float r, int col, float a) { p.setShader(new RadialGradient(x, y, r, new int[]{Ui.al(col, a), Ui.al(col, a * .34f), Ui.al(col, 0)}, new float[]{0, .45f, 1}, Shader.TileMode.CLAMP)); c.drawRect(0, 0, getWidth(), getHeight(), p); }
}
