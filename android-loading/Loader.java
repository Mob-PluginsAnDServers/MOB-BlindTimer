package pl.mobps.blindtimer;

import android.animation.ValueAnimator;
import android.app.Activity;
import android.content.res.AssetFileDescriptor;
import android.graphics.*;
import android.media.MediaPlayer;
import android.os.Build;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.view.*;
import android.view.animation.DecelerateInterpolator;
import android.view.animation.PathInterpolator;
import android.widget.FrameLayout;
import java.lang.reflect.Field;
import java.lang.reflect.Method;
import java.util.Random;

/** Filmowy ekran ładowania: scena 3D (wideo) + interfejs rysowany na żywo + prawdziwe zadania startowe. */
public final class Loader extends FrameLayout implements TextureView.SurfaceTextureListener {
    static final float UI_IN = 3.35f, BAR_A = 3.75f, BAR_B = 6.15f, HARD_LIMIT = 15f;
    static final int TASKS = 5;

    final Activity act; final View main, footer; final TextureView tex; final Ui ui;
    MediaPlayer mp; Surface surface; int vw = 1080, vh = 1920; boolean videoOk = true, playing;
    long t0 = -1, created = -1, lastSync; static final long FILM_WAIT = 4000;
    volatile int done; volatile boolean songAsked; boolean songDone, leaving, skip; float shown; long lastTick;
    final Handler h = new Handler(Looper.getMainLooper());

    /** Wołane z MainActivity zamiast starego runSplash(). */
    public static void start(Activity a, View splash, View main, View footer) {
        ViewGroup p = (ViewGroup) splash.getParent(); splash.setVisibility(GONE);
        p.addView(new Loader(a, main, footer), new FrameLayout.LayoutParams(-1, -1));
    }

    Loader(Activity a, View main, View footer) {
        super(a); act = a; this.main = main; this.footer = footer;
        setBackgroundColor(0xFF010206); setClickable(true); setElevation(50f);
        tex = new TextureView(a); tex.setOpaque(false); tex.setSurfaceTextureListener(this); addView(tex, new LayoutParams(-1, -1));
        ui = new Ui(); addView(ui, new LayoutParams(-1, -1));
        setOnClickListener(new OnClickListener() { public void onClick(View v) { if (time() > .4f || !videoOk) skip = true; } });
        // zadanie 1: interfejs aplikacji zbudowany i narysowany pierwszy raz
        getViewTreeObserver().addOnPreDrawListener(new ViewTreeObserver.OnPreDrawListener() {
            public boolean onPreDraw() { getViewTreeObserver().removeOnPreDrawListener(this); taskDone(); h.post(new Runnable() { public void run() { prepareSong(); } }); return true; } });
        new Thread(new Runnable() { public void run() { warmUp(); } }, "loader").start();
    }
    synchronized void taskDone() { done++; }

    // ---------- prawdziwe ładowanie ----------
    void warmUp() {
        try {   // zadanie 2: dźwięki aplikacji wczytane do pamięci podręcznej systemu
            for (String n : new String[]{"fail_buzzer", "hit_song"}) {
                java.io.InputStream in = getResources().openRawResource(id(n)); byte[] b = new byte[65536]; while (in.read(b) > 0) { } in.close(); }
        } catch (Exception e) { }
        taskDone();
        try {   // zadanie 3: czcionka szeryfowa i symbole wzorów, żeby animacja po trafieniu nie zacięła się
            Paint p = new Paint(Paint.ANTI_ALIAS_FLAG); p.setTypeface(Typeface.SERIF); Canvas c = new Canvas(Bitmap.createBitmap(900, 260, Bitmap.Config.ARGB_8888));
            for (int s : new int[]{66, 90, 330}) { p.setTextSize(s); c.drawText("∫√∞πΠΣθϑδ∂ΣΠ", 0, 220, p); c.drawText("sinx²+cosx³ⁿ₀ᵢ≈−=()!/", 0, 220, p); }
        } catch (Exception e) { }
        taskDone();
    }
    void prepareSong() {    // zadanie 4: odtwarzacz piosenki gotowy do grania bez opóźnienia
        songAsked = true;
        try {
            Field f = MainActivity.class.getDeclaredField("player"); f.setAccessible(true);
            if (f.get(act) == null) { Method m = MainActivity.class.getDeclaredMethod("preparePlayer"); m.setAccessible(true); m.invoke(act); }
            if (f.get(act) == null) { songDone = true; taskDone(); }     // brak pliku: aplikacja radzi sobie sama
        } catch (Exception e) { songDone = true; taskDone(); }
    }
    void pollSong() {
        if (songDone || !songAsked) return;
        try { Field f = MainActivity.class.getDeclaredField("playerReady"); f.setAccessible(true); if (f.getBoolean(act)) { songDone = true; taskDone(); } }
        catch (Exception e) { songDone = true; taskDone(); }
    }
    int id(String n) { return getResources().getIdentifier(n, "raw", act.getPackageName()); }

    // ---------- wideo ----------
    public void onSurfaceTextureAvailable(SurfaceTexture st, int w, int hh) {
        try {
            surface = new Surface(st); mp = new MediaPlayer(); mp.setSurface(surface);
            AssetFileDescriptor a = getResources().openRawResourceFd(id("intro")); mp.setDataSource(a.getFileDescriptor(), a.getStartOffset(), a.getLength()); a.close();
            mp.setOnVideoSizeChangedListener(new MediaPlayer.OnVideoSizeChangedListener() { public void onVideoSizeChanged(MediaPlayer m, int x, int y) { if (x > 0 && y > 0) { vw = x; vh = y; crop(); } } });
            mp.setOnPreparedListener(new MediaPlayer.OnPreparedListener() { public void onPrepared(MediaPlayer m) { if (leaving) return; taskDone(); playing = true; m.start(); } });   // zadanie 5
            mp.setOnErrorListener(new MediaPlayer.OnErrorListener() { public boolean onError(MediaPlayer m, int x, int y) { noVideo(); return true; } });
            mp.prepareAsync(); crop();
        } catch (Exception e) { noVideo(); }
    }
    void noVideo() { if (!videoOk) return; videoOk = false; if (!playing) taskDone(); if (t0 < 0) t0 = SystemClock.uptimeMillis() - (long) (UI_IN * 1000); tex.setVisibility(INVISIBLE); }
    void crop() {
        float w = tex.getWidth(), hh = tex.getHeight(); if (w < 1 || hh < 1) return;
        float k = Math.max(w / vw, hh / vh); Matrix m = new Matrix(); m.setScale(vw * k / w, vh * k / hh, w / 2, hh * .42f); tex.setTransform(m);
    }
    public void onSurfaceTextureSizeChanged(SurfaceTexture s, int w, int hh) { crop(); }
    public void onSurfaceTextureUpdated(SurfaceTexture s) { if (t0 < 0) { t0 = SystemClock.uptimeMillis(); ui.postInvalidateOnAnimation(); } }
    public boolean onSurfaceTextureDestroyed(SurfaceTexture s) { free(); return true; }
    void free() { try { if (mp != null) mp.release(); } catch (Exception e) { } mp = null; if (surface != null) surface.release(); surface = null; }
    protected void onDetachedFromWindow() { free(); super.onDetachedFromWindow(); }
    protected void onWindowVisibilityChanged(int v) {
        super.onWindowVisibilityChanged(v);
        try { if (mp != null && playing) { if (v == VISIBLE) mp.start(); else mp.pause(); } } catch (Exception e) { }
    }
    /** Interfejs idzie razem z filmem: gdy dekoder się spóźni, tytuł i pasek czekają na obraz. */
    void sync(long now) {
        if (t0 < 0 || !videoOk || !playing || mp == null || leaving || now - lastSync < 250) return; lastSync = now;
        try { int pos = mp.getCurrentPosition(); if (pos > 0 && pos < 6700) { long d = now - pos - t0; if (Math.abs(d) > 100) t0 += Math.abs(d) > 600 ? d : d / 3; } } catch (Exception e) { }
    }
    float time() { return t0 < 0 ? 0 : (SystemClock.uptimeMillis() - t0) / 1000f; }

    void leave() {
        if (leaving) return; leaving = true; setClickable(false);
        ui.animate().alpha(0f).translationY(ui.dp(14)).setDuration(260).start();
        animate().alpha(0f).scaleX(1.16f).scaleY(1.16f).setDuration(520).setInterpolator(new PathInterpolator(.5f, 0f, .2f, 1f)).withEndAction(new Runnable() { public void run() {
            free(); ViewGroup p = (ViewGroup) getParent(); if (p != null) p.removeView(Loader.this); } }).start();
        main.setScaleX(.93f); main.setScaleY(.93f);
        main.animate().alpha(1f).scaleX(1f).scaleY(1f).setStartDelay(120).setDuration(520).setInterpolator(new DecelerateInterpolator(2f)).start();
        footer.animate().alpha(1f).setStartDelay(260).setDuration(420).start();
        try { Field f = MainActivity.class.getDeclaredField("gear"); f.setAccessible(true); ((View) f.get(act)).animate().alpha(1f).setStartDelay(260).setDuration(420).start(); } catch (Exception e) { }
    }

    static float cl(float x) { return x < 0 ? 0 : x > 1 ? 1 : x; }
    static float ss(float a, float b, float x) { x = cl((x - a) / (b - a)); return x * x * (3 - 2 * x); }
    static float out(float x) { x = cl(x); return x >= 1 ? 1 : 1 - (float) Math.pow(2, -10 * x); }
    static int mix(int a, int b, float k) { return Color.rgb((int) (Color.red(a) + (Color.red(b) - Color.red(a)) * k), (int) (Color.green(a) + (Color.green(b) - Color.green(a)) * k), (int) (Color.blue(a) + (Color.blue(b) - Color.blue(a)) * k)); }
    static int al(int c, float a) { return (c & 0xFFFFFF) | ((int) (255 * cl(a)) << 24); }

    // ---------- interfejs ----------
    final class Ui extends View {
        static final int GREEN = 0xFF00FFA3, CYAN = 0xFF00C2FF, SEG = 24;
        final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG), tp = new Paint(Paint.ANTI_ALIAS_FLAG), bp = new Paint(Paint.FILTER_BITMAP_FLAG);
        final String[] msg = {"Inicjalizacja systemów…", "Przygotowywanie środowiska…", "Ładowanie zasobów…", "Synchronizacja danych…", "Już prawie gotowe…", "Gotowe"};
        Bitmap barGlow, titleGlow, dot; float s; int cur = -1, prev = -1; float curT; final RectF rc = new RectF(), bar = new RectF(); final Path clip = new Path();
        final float[][] sp = new float[26][6]; final Random rnd = new Random(5); float insB;
        Ui() { super(act); for (float[] q : sp) q[5] = -1; }
        float dp(float v) { return v * getResources().getDisplayMetrics().density; }
        public WindowInsets onApplyWindowInsets(WindowInsets i) { insB = i.getSystemWindowInsetBottom(); layoutUi(getWidth(), getHeight()); return super.onApplyWindowInsets(i); }
        protected void onSizeChanged(int w, int hh, int a, int b) { layoutUi(w, hh); crop(); }
        void layoutUi(int w, int hh) {
            if (w < 1 || hh < 1) return; s = Math.min(w / 400f, hh / 760f);
            float pw = Math.min(w - 40 * s, 420 * s), ph = 104 * s, bot = hh - insB - 54 * s; rc.set((w - pw) / 2, bot - ph, (w + pw) / 2, bot);
            bar.set(rc.left + 20 * s, rc.top + 66 * s, rc.right - 20 * s, rc.top + 78 * s);
            dot = glow(24 * s, new Drawer() { public void d(Canvas c, Paint q, float o) { q.setColor(-1); c.drawCircle(o, o, 5 * s, q); } }, 10 * s, 0);
            barGlow = Bitmap.createBitmap((int) (bar.width() + 60 * s), (int) (bar.height() + 60 * s), Bitmap.Config.ARGB_8888);
            Paint q = new Paint(Paint.ANTI_ALIAS_FLAG); q.setMaskFilter(new BlurMaskFilter(13 * s, BlurMaskFilter.Blur.NORMAL)); q.setShader(new LinearGradient(30 * s, 0, 30 * s + bar.width(), 0, GREEN, CYAN, Shader.TileMode.CLAMP));
            for (int i = 0; i < 2; i++) new Canvas(barGlow).drawRect(30 * s, 30 * s, 30 * s + bar.width(), 30 * s + bar.height(), q);
            font(40 * s, true); tp.setLetterSpacing(.2f); float tw = tp.measureText("BLIND TIMER"); tp.setTextSize(Math.min(40 * s, 40 * s * (w * .88f) / tw));
            tw = tp.measureText("BLIND TIMER"); titleGlow = Bitmap.createBitmap((int) (tw + 80 * s), (int) (110 * s), Bitmap.Config.ARGB_8888);
            Paint g = new Paint(tp); g.setMaskFilter(new BlurMaskFilter(15 * s, BlurMaskFilter.Blur.NORMAL)); g.setShader(new LinearGradient(40 * s, 0, 40 * s + tw, 0, GREEN, CYAN, Shader.TileMode.CLAMP));
            new Canvas(titleGlow).drawText("BLIND TIMER", 40 * s, 70 * s, g);
        }
        void font(float z, boolean b) { tp.setTypeface(Build.VERSION.SDK_INT >= 28 ? Typeface.create(Typeface.SANS_SERIF, b ? 800 : 500, false) : b ? Typeface.DEFAULT_BOLD : Typeface.DEFAULT); tp.setTextSize(z); tp.setLetterSpacing(0); tp.setShader(null); tp.setTextAlign(Paint.Align.LEFT); }
        Bitmap glow(float r, Drawer d, float blur, int x) { Bitmap b = Bitmap.createBitmap((int) (r * 2), (int) (r * 2), Bitmap.Config.ARGB_8888); Paint q = new Paint(Paint.ANTI_ALIAS_FLAG); q.setMaskFilter(new BlurMaskFilter(blur, BlurMaskFilter.Blur.NORMAL)); d.d(new Canvas(b), q, r); return b; }

        protected void onDraw(Canvas c) {
            long now = SystemClock.uptimeMillis(); float dt = Math.min(.05f, (now - lastTick) / 1000f); lastTick = now;
            if (created < 0) created = now; if (t0 < 0 && now - created > FILM_WAIT) noVideo(); if (now - created < 9000) sync(now);       // dekoder nie ruszył: ładujemy bez filmu
            pollSong(); float t = time(); int n = Math.min(TASKS, done); boolean ready = n >= TASKS;
            // pasek: nigdy przed prawdziwym postępem zadań
            float goal = Math.min(ss(BAR_A, BAR_B, t) * .45f + cl((t - BAR_A) / (BAR_B - BAR_A)) * .55f, n / (float) TASKS); if (!ready) goal = Math.min(goal, .99f);
            if (goal > shown) shown = goal;
            if (!leaving && ((ready && (t > BAR_B + .38f || skip)) || t > HARD_LIMIT || (ready && now - created > 12000))) leave();
            if (t > UI_IN) draw(c, t, dt, ready);
            else if (t > 1.1f) { font(12.5f * s, false); tp.setTextAlign(Paint.Align.CENTER); tp.setColor(al(-1, .42f * ss(1.1f, 1.8f, t) * (1 - ss(2.3f, 2.6f, t)))); c.drawText("Dotknij, aby pominąć", getWidth() / 2f, getHeight() - insB - 34 * s, tp); }
            postInvalidateOnAnimation();
        }
        void draw(Canvas c, float t, float dt, boolean ready) {
            float w = getWidth(), in = out((t - UI_IN) / .8f), breathe = .5f + .5f * (float) Math.sin(t * 2.6f);
            // tytuł: litery wjeżdżają po kolei i łapią przebłysk światła
            font(40 * s, true); tp.setLetterSpacing(.2f); String T = "BLIND TIMER"; float tw = tp.measureText(T); float z = Math.min(40 * s, 40 * s * (w * .88f) / tw); tp.setTextSize(z); tw = tp.measureText(T);
            float x0 = (w - tw + z * .2f) / 2, base = rc.top - 58 * s; bp.setAlpha((int) (255 * in * (.55f + .3f * breathe))); c.drawBitmap(titleGlow, x0 - 40 * s, base - 70 * s, bp);
            float sheen = -tw * .4f + tw * 1.8f * ss(3.9f, 5.1f, t); tp.setLetterSpacing(0);
            float x = x0; for (int i = 0; i < T.length(); i++) {
                float k = out((t - UI_IN - i * .035f) / .7f); String ch = T.substring(i, i + 1); float cw = tp.measureText(ch); c.save(); c.translate(x + cw / 2, base + (1 - k) * 34 * s); c.scale(1.5f - .5f * k, 1.5f - .5f * k);
                float d = Math.abs(x - x0 - sheen) / (tw * .16f); tp.setColor(al(mix(0xFFFFFFFF, mix(GREEN, CYAN, i / 10f), .22f + .6f * cl(1 - d)), k)); c.drawText(ch, -cw / 2, 0, tp); c.restore(); x += cw + z * .2f; }
            font(13 * s, true); tp.setLetterSpacing(.12f); tp.setTextAlign(Paint.Align.CENTER); tp.setColor(al(0xFF8E9AFF, out((t - UI_IN - .35f) / .7f))); c.drawText("by BenioYouTube", w / 2, base + 25 * s, tp);
            // szklany panel
            float pk = out((t - UI_IN - .15f) / .8f); c.save(); c.translate(0, (1 - pk) * 46 * s); float r = 22 * s;
            p.setColor(-1); p.setStyle(Paint.Style.FILL); p.setShader(new LinearGradient(0, rc.top, 0, rc.bottom, new int[]{al(0xFF1B2A52, .62f * pk), al(0xFF0A1022, .72f * pk)}, null, Shader.TileMode.CLAMP)); c.drawRoundRect(rc, r, r, p);
            p.setShader(new LinearGradient(rc.left, rc.top, rc.left + rc.width() * .6f, rc.bottom, new int[]{al(-1, .13f * pk), al(-1, .02f * pk), 0x00FFFFFF}, new float[]{0, .45f, .6f}, Shader.TileMode.CLAMP)); c.drawRoundRect(rc, r, r, p);
            p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(1.2f * s); float o = (t * .25f) % 1f; p.setShader(new LinearGradient(rc.left, rc.top, rc.right, rc.bottom, new int[]{al(-1, .4f * pk), al(GREEN, (.2f + .3f * breathe) * pk), al(CYAN, .5f * pk), al(-1, .1f * pk)}, new float[]{0, .3f, .75f, 1}, Shader.TileMode.CLAMP)); c.drawRoundRect(rc, r, r, p); p.setStyle(Paint.Style.FILL); p.setShader(null);
            // komunikat: stary wyjeżdża w górę, nowy wjeżdża z dołu
            int m = shown >= 1 ? 5 : Math.min(4, (int) (shown * 5)); if (m != cur) { prev = cur; cur = m; curT = t; } float k = out((t - curT) / .5f), ty = rc.top + 42 * s;
            c.save(); c.clipRect(rc.left, rc.top + 16 * s, rc.right, rc.top + 56 * s); font(15 * s, false);
            if (prev >= 0 && k < 1) { tp.setColor(al(0xFFD5DEFF, (1 - k) * pk)); c.drawText(msg[prev], bar.left, ty - k * 24 * s, tp); }
            tp.setColor(al(cur == 5 ? GREEN : 0xFFD5DEFF, k * pk)); c.drawText(msg[cur], bar.left, ty + (1 - k) * 24 * s, tp); c.restore();
            font(27 * s, true); tp.setFontFeatureSettings("tnum"); tp.setTextAlign(Paint.Align.RIGHT); tp.setColor(al(-1, pk)); c.drawText((int) (shown * 100) + "%", bar.right, rc.top + 46 * s, tp); tp.setFontFeatureSettings(null);
            // pasek z bloków
            float gap = 2.6f * s, sw = (bar.width() - gap * (SEG - 1)) / SEG, head = bar.left + bar.width() * shown; float fl = shown >= 1 ? 1 - ss(BAR_B, BAR_B + .5f, t) : 0;
            if (shown > .004f) { bp.setAlpha((int) (255 * pk * (.6f + .25f * breathe + .15f * fl))); c.drawBitmap(barGlow, null, new RectF(bar.left - 30 * s, bar.top - 30 * s, head + 30 * s, bar.bottom + 30 * s), bp); }
            for (int i = 0; i < SEG; i++) {
                float l = bar.left + i * (sw + gap), q = cl(shown * SEG - i); p.setColor(al(0xFF9FB6FF, .13f * pk)); c.drawRoundRect(l, bar.top, l + sw, bar.bottom, 2 * s, 2 * s, p); if (q <= 0) continue;
                int col = mix(GREEN, CYAN, i / (float) (SEG - 1)); float sh = cl(1 - Math.abs(((t * .9f) % 1.5f) * SEG - i) / 3f), pop = 1 + .35f * (1 - cl(q)) ; col = mix(col, -1, Math.max(.55f * sh, Math.max(fl, .5f * (1 - q)))); float gy = (pop - 1) * bar.height() * .5f;
                p.setColor(al(col, pk)); c.drawRoundRect(l, bar.top - gy, l + sw * q, bar.bottom + gy, 2 * s, 2 * s, p); p.setColor(al(-1, .3f * pk)); c.drawRect(l + 1.5f * s, bar.top - gy + 1.5f * s, l + sw * q - 1.5f * s, bar.top - gy + 3.4f * s, p); }
            // iskry z czoła paska
            if (shown > .01f && shown < 1) { bp.setAlpha((int) (235 * pk)); float hr = dot.getWidth() / 2f; c.drawBitmap(dot, head - hr, bar.centerY() - hr, bp); }
            for (float[] q : sp) {
                if (q[5] <= 0) { if (shown > .01f && shown < 1 && rnd.nextFloat() < .3f) { q[0] = head; q[1] = bar.centerY(); q[2] = (-10 - 60 * rnd.nextFloat()) * s; q[3] = (rnd.nextFloat() - .5f) * 80 * s; q[4] = (1 + 1.6f * rnd.nextFloat()) * s; q[5] = .3f + .5f * rnd.nextFloat(); } continue; }
                q[5] -= dt; q[0] += q[2] * dt; q[1] += q[3] * dt; p.setColor(al(mix(GREEN, -1, .4f), q[5] * 1.8f)); c.drawRect(q[0] - q[4], q[1] - q[4], q[0] + q[4], q[1] + q[4], p); }
            c.restore();
        }
    }
    interface Drawer { void d(Canvas c, Paint p, float o); }
}
