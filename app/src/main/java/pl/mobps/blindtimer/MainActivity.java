package pl.mobps.blindtimer;

import android.app.Activity;
import android.content.*;
import android.content.res.AssetFileDescriptor;
import android.database.Cursor;
import android.hardware.*;
import android.media.*;
import android.net.Uri;
import android.os.*;
import android.provider.OpenableColumns;
import android.view.*;
import android.view.inputmethod.InputMethodManager;
import android.widget.FrameLayout;
import java.util.Locale;

/** Logika timera przeniesiona 1:1 z v8: stany, edit mode, safe mode, piosenka, buzzer i te same ustawienia w pamięci. */
public class MainActivity extends Activity implements SensorEventListener {
    static final int ZERO = 0, RUNNING = 1, STOPPED = 2, REQ_SONG = 42;
    SharedPreferences prefs; boolean editMode, animEnabled = true, animFull = true, safeMode; long targetMs = 1000, tolMs = 10; String songUri, songName; boolean uiLed = true, uiBig = true, rec, duelLed = true, clicks = true, resumed, newBest; int uiColor; SoundPool pool; int sDown, sUp; DuelView duel;
    int state = ZERO; long startTime, stoppedElapsed; boolean first = true;
    MediaPlayer player, failPlayer; boolean playerReady, playAfterPrepare, testing;
    FrameLayout root; BackdropView back; HomeView home; SettingsView settings; FxView fx; TexView tex; Loader loader; boolean open; SensorManager sensors; float gx, gy; boolean gInit; final Handler h = new Handler(Looper.getMainLooper());

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b); Ui.init(this); prefs = getSharedPreferences("blindtimer", MODE_PRIVATE); loadPrefs(); Window w = getWindow(); w.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON); w.setStatusBarColor(0); w.setNavigationBarColor(0); w.getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_LAYOUT_STABLE | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION); if (Build.VERSION.SDK_INT >= 29) w.setNavigationBarContrastEnforced(false); if (Build.VERSION.SDK_INT >= 28) w.getAttributes().layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES;
        setVolumeControlStream(AudioManager.STREAM_MUSIC); if (editMode) preparePlayer();
        root = new FrameLayout(this); back = new BackdropView(this); home = new HomeView(this); settings = new SettingsView(this); fx = new FxView(this); for (View v : new View[]{back, home, settings, fx}) root.addView(v, new FrameLayout.LayoutParams(-1, -1));
        root.setOnApplyWindowInsetsListener(new View.OnApplyWindowInsetsListener() { public WindowInsets onApplyWindowInsets(View v, WindowInsets i) { int t = i.getSystemWindowInsetTop(), m = i.getSystemWindowInsetBottom(), l = i.getSystemWindowInsetLeft(), rr = i.getSystemWindowInsetRight(); if (m < Ui.px(200)) { home.insets(l, t, rr, m); if (duel != null) duel.insets(l, t, rr, m); } settings.insets(t, m); fx.inset = t; if (loader != null) { loader.ui.insB = m; loader.ui.layoutUi(loader.ui.getWidth(), loader.ui.getHeight()); } return i; } });
        setContentView(root); home.dome.tap = home.deck.tap = new Runnable() { public void run() { press(); } }; home.reset.tap = new Runnable() { public void run() { if (home.busy()) return; home.reset.performHapticFeedback(HapticFeedbackConstants.VIRTUAL_KEY); resetAll(); } }; home.gear.tap = new Runnable() { public void run() { if (!home.busy()) openSettings(); } };
        View.OnLongClickListener lc = new View.OnLongClickListener() { public boolean onLongClick(View v) { openSettings(); return true; } }; home.led.setOnLongClickListener(lc); home.watch.setOnLongClickListener(lc);
        for (int i = 0; i < 4; i++) { final int n = i; home.chip[i].tap = new Runnable() { public void run() { if (home.busy() || state != ZERO) return; home.chip[n].performHapticFeedback(HapticFeedbackConstants.VIRTUAL_KEY); if (n < 3) quick(HomeView.QUICK[n] * 1000L); else openDuel(); } }; }
        pool = new SoundPool.Builder().setMaxStreams(4).setAudioAttributes(new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_GAME).setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION).build()).build(); sDown = pool.load(this, R.raw.click_down, 1); sUp = pool.load(this, R.raw.click_up, 1); sound(home.dome);
        sensors = (SensorManager) getSystemService(SENSOR_SERVICE); style(); motion(); render();
        if (animEnabled) { home.setVisibility(View.INVISIBLE); back.live = false; loader = new Loader(this); root.addView(loader, new FrameLayout.LayoutParams(-1, -1)); } else { home.enter(false); orient(); }
    }
    void loaded() { loader = null; back.live = animEnabled; back.invalidate(); home.enter(true); orient(); }
    /** Obrót działa jak w systemie, ale nigdy w trakcie liczenia ani w pojedynku. */
    void orient() { if (loader == null) setRequestedOrientation(state == RUNNING || duel != null ? android.content.pm.ActivityInfo.SCREEN_ORIENTATION_LOCKED : android.content.pm.ActivityInfo.SCREEN_ORIENTATION_USER); }
    void bars() { boolean hide = rec && !open || duel != null; int f = View.SYSTEM_UI_FLAG_LAYOUT_STABLE | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION; if (hide) f |= View.SYSTEM_UI_FLAG_FULLSCREEN | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION | View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY; getWindow().getDecorView().setSystemUiVisibility(f); }
    @Override public void onWindowFocusChanged(boolean f) { super.onWindowFocusChanged(f); if (f) bars(); }
    void click(int id, float v) { if (clicks && pool != null) pool.play(id, v, v, 1, 0, 1); }
    void sound(DomeView d) { d.down = new Runnable() { public void run() { click(sDown, 1); } }; d.up = new Runnable() { public void run() { click(sUp, .5f); } }; }

    // ---------- szybki cel, pojedynek, wyniki ----------
    void quick(long ms) { boolean on = !editMode && !safeMode; targetMs = ms; if (on) { editMode = true; preparePlayer(); fx.note("Edit mode włączony, cel " + formatSec(ms), true); } prefs.edit().putLong("target_ms", ms).putBoolean("edit_mode", editMode).apply(); render(); }
    void openDuel() { if (duel != null || open) return; clearFx(); stopSong(); duel = new DuelView(this, editMode || safeMode ? targetMs : 10000); duel.insets(home.il, home.it, home.ir, home.ib); root.addView(duel, root.indexOfChild(settings), new FrameLayout.LayoutParams(-1, -1)); orient(); bars(); back.accent(Ui.mix(Ui.THEMES[uiColor][0], 0xFF000000, .3f)); duel.setAlpha(0); duel.setScaleX(1.08f); duel.setScaleY(1.08f); duel.animate().alpha(1).scaleX(1).scaleY(1).setDuration(420).setInterpolator(Ui.ENTER).start(); hideHome(true); }
    void duelStyle(boolean led) { duelLed = led; prefs.edit().putBoolean("duel_led", led).apply(); if (duel != null) duel.style(led); }
    void closeDuel() { if (duel == null) return; final DuelView d = duel; duel = null; d.removeCallbacks(d.reveal); fx.clear(); d.animate().alpha(0).scaleX(1.06f).scaleY(1.06f).setDuration(240).withEndAction(new Runnable() { public void run() { root.removeView(d); } }).start(); orient(); bars(); hideHome(false); render(); }
    void hideHome(boolean hide) { home.animate().cancel(); if (hide) home.animate().scaleX(.92f).scaleY(.92f).alpha(0).setStartDelay(0).setDuration(320).setInterpolator(Ui.MOVE).withEndAction(new Runnable() { public void run() { if (open || duel != null) home.setVisibility(View.INVISIBLE); } }).start(); else { home.setVisibility(View.VISIBLE); home.animate().scaleX(1).scaleY(1).alpha(1).setStartDelay(60).setDuration(460).setInterpolator(Ui.ENTER).withEndAction(null).start(); } }
    static String signed(long d) { return (d > 0 ? "+" : d < 0 ? "−" : "") + Math.abs(d) + " ms"; }
    Long best(long t) { return prefs.contains("best_" + t) ? prefs.getLong("best_" + t, 0) : null; }
    /** Zapis próby. W safe mode nic nie zapisujemy, bo lista zdradzałaby ukryty czas. Po DALEJ też nie, bo to już nie jest czysta próba. */
    void record(long ms) {
        newBest = false; if (safeMode || resumed) return; long t = editMode ? targetMs : 0; StringBuilder b = new StringBuilder(t + ":" + ms / 10 * 10); String[] o = history(); for (int i = 0; i < Math.min(9, o.length); i++) b.append(';').append(o[i]); SharedPreferences.Editor e = prefs.edit().putString("history", b.toString());
        if (editMode) { long d = truncDiff(ms, t); Long was = best(t); if (Math.abs(d) <= 1000 && (was == null || Math.abs(d) < Math.abs(was))) { e.putLong("best_" + t, d); newBest = was != null; } } e.apply();
    }
    String[] history() { String s = prefs.getString("history", ""); return s.length() == 0 ? new String[0] : s.split(";"); }
    void clearResults() { SharedPreferences.Editor e = prefs.edit().remove("history"); for (String k : prefs.getAll().keySet()) if (k.startsWith("best_")) e.remove(k); e.apply(); if (state == ZERO) render(); }
    void motion() { home.led.animated = home.watch.animated = home.dome.ambient = home.deck.ambient = settings.save.ambient = animEnabled; back.live = animEnabled && loader == null; home.dial.invalidate(); home.dome.invalidate(); home.deck.invalidate(); back.invalidate(); }

    /** Wygląd z ustawień. Tarcza stopera działa też jako przycisk, ale tylko w układzie klasycznym, żeby dłoń na kopule nie kliknęła dwa razy. */
    void style() { home.style(uiLed, uiBig, uiColor); home.watch.tap = uiBig || rec ? null : home.deck.tap; home.rec(rec); for (View v : new View[]{home.led, home.watch}) { v.setLongClickable(rec); v.setClickable(rec || v == home.watch && !uiBig); } bars(); }

    void loadPrefs() { rec = prefs.getBoolean("rec_mode", false); duelLed = prefs.getBoolean("duel_led", prefs.getBoolean("ui_led", true)); clicks = prefs.getBoolean("click_sound", true); uiLed = prefs.getBoolean("ui_led", true); uiBig = prefs.getBoolean("ui_big", true); uiColor = Math.max(0, Math.min(Ui.THEMES.length - 1, prefs.getInt("ui_color", 0))); editMode = prefs.getBoolean("edit_mode", false); targetMs = prefs.getLong("target_ms", 1000); tolMs = prefs.getLong("tol_ms", 10); songUri = prefs.getString("song_uri", null); songName = prefs.getString("song_name", null); animEnabled = prefs.getBoolean("anim_enabled", true); animFull = prefs.getBoolean("anim_full", true); safeMode = prefs.getBoolean("safe_mode", false); }
    static long truncDiff(long a, long b) { return (a / 10 - b / 10) * 10; }
    boolean isOver(long ms) { return safeMode && ms / 10 > targetMs / 10; }
    boolean isHit(long ms) { return editMode && Math.abs(truncDiff(ms, targetMs)) <= tolMs; }
    static String format(long ms) { long cs = ms / 10, s = cs / 100, m = s / 60; return m > 0 ? String.format(Locale.US, "%d:%02d.%02d", m, s % 60, cs % 100) : String.format(Locale.US, "%d.%02d", s, cs % 100); }
    static String formatSec(long ms) { return String.format(Locale.US, "%d.%02d s", ms / 1000, ms % 1000 / 10); }

    // ---------- timer ----------
    void press() {
        long now = SystemClock.elapsedRealtime(); if (!uiBig) { home.deck.performHapticFeedback(HapticFeedbackConstants.VIRTUAL_KEY); click(sDown, 1); }
        switch (state) {
            case ZERO: resumed = newBest = false; stopSong(); startTime = now; state = RUNNING; first = false; render(); break;
            case RUNNING: stoppedElapsed = now - startTime; state = STOPPED; record(stoppedElapsed); render(); home.dial.kick.vel = 6;
                if (isOver(stoppedElapsed)) { if (animEnabled) { fx.by = dialY(); fx.fx0 = home.dial.getLeft() + home.dial.getWidth() / 2f; fx.fail(); home.dial.nudge(); } back.energy = animEnabled ? 1 : 0; playFail(); }
                else if (isHit(stoppedElapsed)) { if (animEnabled && !safeMode) celebrate(); else if (animEnabled) back.energy = 1; playSong(); } break;
            default: if (isOver(stoppedElapsed)) { home.dial.nudge(); home.reset.hot(true); return; } clearFx(); stopSong(); resumed = true; newBest = false; startTime = now - stoppedElapsed; state = RUNNING; render();
        }
    }
    void resetAll() { stopSong(); state = ZERO; home.reset.spin(); clearFx(); render(); if (failPlayer != null) { failPlayer.release(); failPlayer = null; } }
    float dialY() { return home.dial.getTop() + home.dial.cy(); }
    /** Czas jak na wyświetlaczu LED: minuty, sekundy, setne. */
    static String led(long ms) { long cs = ms / 10, s = cs / 100; return String.format(Locale.US, "%02d:%02d:%02d", s / 60 % 100, s % 60, cs % 100); }

    void render() {
        InfoCard.Data d = new InfoCard.Data(); int[] th = Ui.THEMES[uiColor]; String hitIt = uiBig ? "Uderz w START, czas zniknie." : "Naciśnij START, czas zniknie."; boolean goal = editMode || safeMode, over = state == STOPPED && isOver(stoppedElapsed), hit = state == STOPPED && isHit(stoppedElapsed);
        String[] cel = {editMode ? (safeMode ? "Cel i limit" : "Cel") : "Limit", formatSec(targetMs)}, tl = {"Tolerancja", "±" + tolMs + " ms"}; int ds = DialView.IDLE; String lb = editMode ? safeMode ? "EDIT + SAFE" : "EDIT MODE" : safeMode ? "SAFE MODE" : "GOTOWY", tm = home.dial.fmt(0); boolean hide = false;
        Long bst = editMode && !safeMode ? best(targetMs) : null; String[] hs = history(); home.zero(state == ZERO); for (int i = 0; i < 3; i++) home.chip[i].hot(goal && targetMs == HomeView.QUICK[i] * 1000L); if (goal) d.metrics = editMode ? state == ZERO && bst != null ? new String[][]{cel, tl, {"Rekord", signed(bst)}} : new String[][]{cel, tl} : new String[][]{cel};
        if (state == ZERO) { d.chips = true; if (!goal) { d.title = first ? uiBig ? "Uderz w przycisk" : "Naciśnij START" : "Jeszcze raz?"; d.lines = new String[][]{{"", first ? "Wybierz cel albo graj bez celu." : hs.length > 0 && !safeMode && hs[0].startsWith("0:") ? "Ostatnio: " + formatSec(Long.parseLong(hs[0].substring(2))) : hitIt}}; } home.main("play", "START", th[1], th[2], false); }
        else if (state == RUNNING) { ds = DialView.RUN; lb = "LICZYSZ…"; hide = true; d.tint = Ui.CORAL; if (goal) d.lines = new String[][]{{"eyeoff", "Czas jest ukryty."}}; else { d.title = "Czas jest ukryty"; d.lines = new String[][]{{"", uiBig ? "Licz w głowie i uderz w STOP." : "Licz w głowie i naciśnij STOP."}}; } home.main("stop", "STOP", Ui.CORAL, Ui.CORAL2, false); }
        else {
            ds = DialView.STOP; lb = "TWÓJ CZAS"; tm = home.dial.fmt(stoppedElapsed); d.tint = Ui.AMBER; String[] go = {"resume", "DALEJ: czas znika i liczy dalej"}, re = {"reset", "RESET: wyzeruj do 0"}; home.main("resume", "DALEJ", Ui.AMBER, Ui.AMBER2, false);
            if (over) { ds = DialView.OVER; lb = "PRZEKROCZONO!"; d.tint = d.metricCol = Ui.CORAL; d.metrics = new String[][]{{"Limit", formatSec(targetMs)}, {"Przekroczono o", formatSec(truncDiff(stoppedElapsed, targetMs))}}; d.lines = new String[][]{{"reset", "Dotknij RESET, aby zagrać od nowa."}}; home.main("end", "KONIEC", Ui.CORAL, Ui.CORAL2, true); }
            else if (safeMode) { ds = DialView.SAFE; lb = "BEZPIECZNIE"; hide = true; d.tint = Ui.GREEN; d.metrics = new String[][]{{"Limit", formatSec(targetMs)}}; d.lines = new String[][]{go}; }
            else if (editMode) { long df = truncDiff(stoppedElapsed, targetMs); if (hit) { ds = DialView.HIT; lb = "TRAFIONE!"; d.tint = Ui.GREEN; } else if (newBest) lb = "NOWY REKORD!"; d.metricCol = hit ? Ui.GREEN : Ui.AMBER; d.metrics = new String[][]{cel, {"Różnica", signed(df)}}; d.gauge = true; d.diff = df; d.tol = tolMs; }
            else { d.title = ""; d.lines = new String[][]{go, re}; }
        }
        orient(); home.dial.show(ds, lb, tm, hide); home.card.show(d); home.reset.dim = state == ZERO; home.reset.hot(over); back.accent(over ? Ui.CORAL : uiBig || uiLed ? Ui.mix(th[0], 0xFF000000, .2f) : state == RUNNING ? Ui.CORAL : state == STOPPED && !hit && !safeMode ? Ui.AMBER : hit ? th[1] : th[2]);
    }

    // ---------- efekty ----------
    void celebrate() {
        clearFx(); back.energy = 1; tex = new TexView(this, animFull); FrameLayout.LayoutParams lp; if (animFull) lp = new FrameLayout.LayoutParams(-1, -1); else { float R = home.fxR(); int top = home.it + Ui.px(8), z = (int) Math.max(Ui.dp(96), Math.min(Ui.dp(190), home.dial.getTop() + home.dial.topEdge() - Ui.dp(6) - top)); lp = new FrameLayout.LayoutParams(z, z, Gravity.TOP | Gravity.START); lp.leftMargin = home.dial.getLeft() + (home.dial.getWidth() - z) / 2; lp.topMargin = top; fx.burst(home.fxX(), home.fxY(), R, Ui.THEMES[uiColor][uiBig ? 0 : 1], Ui.THEMES[uiColor][2]); }
        root.addView(tex, root.indexOfChild(settings), lp); final TexView me = tex; me.gone = new Runnable() { public void run() { closeTex(me); } }; me.setOnClickListener(new View.OnClickListener() { public void onClick(View v) { closeTex(me); } }); me.start();
        if (animFull) me.addOnLayoutChangeListener(new View.OnLayoutChangeListener() { public void onLayoutChange(View v, int a, int b, int c, int d, int e, int f, int g, int i) { v.removeOnLayoutChangeListener(this); try { android.animation.Animator r = ViewAnimationUtils.createCircularReveal(v, (int) home.fxX(), (int) home.fxY(), home.fxR() * .8f, (float) Math.hypot(v.getWidth(), v.getHeight())); r.setDuration(320); r.setInterpolator(Ui.MOVE); r.start(); } catch (Exception x) { } } });
        else { me.setScaleX(.5f); me.setScaleY(.5f); me.setAlpha(0); me.animate().alpha(1).scaleX(1).scaleY(1).setDuration(420).setInterpolator(Ui.ENTER).start(); }
    }
    void closeTex(final TexView v) { if (tex != v) return; tex = null; v.setClickable(false); v.gone = null; if (animFull) fx.burst(home.fxX(), home.fxY(), home.fxR(), Ui.THEMES[uiColor][uiBig ? 0 : 1], Ui.THEMES[uiColor][2]); v.animate().alpha(0).scaleX(animFull ? 1.06f : .8f).scaleY(animFull ? 1.06f : .8f).setDuration(260).withEndAction(new Runnable() { public void run() { root.removeView(v); } }).start(); }
    void clearFx() { fx.clear(); if (tex != null) { tex.gone = null; root.removeView(tex); tex = null; } }

    // ---------- ustawienia ----------
    void openSettings() { if (open || duel != null) return; open = true; bars(); clearFx(); String nm = songName != null ? songName : "Math edit (domyślna)"; settings.load(editMode, safeMode, animEnabled, animFull, targetMs, tolMs, nm); settings.look(uiLed, uiBig, uiColor); settings.rec.init(rec); settings.click.init(clicks); settings.results(); settings.enter(true, null); hideHome(true); }
    void closeSettings() { if (!open) return; open = false; bars(); hideKeyboard(); if (testing) { stopSong(); endTest(); } settings.enter(false, null); hideHome(false); }
    void hideKeyboard() { ((InputMethodManager) getSystemService(INPUT_METHOD_SERVICE)).hideSoftInputFromWindow(settings.getWindowToken(), 0); settings.requestFocus(); }
    boolean saveSettings(boolean close) {
        Double s = settings.sec(); if (s == null) { fx.note("Wpisz poprawny czas, np. 1.00"); settings.performHapticFeedback(HapticFeedbackConstants.LONG_PRESS); return false; }
        targetMs = Math.round(s * 1000); tolMs = settings.tolMs(); editMode = settings.edit.on; safeMode = settings.safe.on; animEnabled = settings.anim.on; animFull = settings.full.on; boolean toRec = settings.rec.on && !rec, restyle = rec != settings.rec.on || uiLed != settings.uiLed || uiBig != settings.uiBig || uiColor != settings.uiColor; uiLed = settings.uiLed; uiBig = settings.uiBig; uiColor = settings.uiColor; rec = settings.rec.on; clicks = settings.click.on;
        prefs.edit().putBoolean("edit_mode", editMode).putLong("target_ms", targetMs).putLong("tol_ms", tolMs).putBoolean("anim_enabled", animEnabled).putBoolean("anim_full", animFull).putBoolean("safe_mode", safeMode).putBoolean("ui_led", uiLed).putBoolean("ui_big", uiBig).putInt("ui_color", uiColor).putBoolean("rec_mode", rec).putBoolean("click_sound", clicks).apply();
        if (editMode && player == null) preparePlayer(); motion(); if (restyle) { style(); render(); } if (close) { closeSettings(); if (state != RUNNING) render(); if (toRec) fx.note("Przytrzymaj wyświetlacz: ustawienia", true); } return true;
    }
    void testSong() { if (testing) { stopSong(); endTest(); return; } if (saveSettings(false)) { testing = true; settings.playing(true); playSong(); } }
    void endTest() { testing = false; settings.playing(false); }
    void pickSong() { Intent i = new Intent(Intent.ACTION_OPEN_DOCUMENT); i.addCategory(Intent.CATEGORY_OPENABLE); i.setType("audio/*"); i.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION | Intent.FLAG_GRANT_PERSISTABLE_URI_PERMISSION); try { startActivityForResult(i, REQ_SONG); } catch (Exception e) { fx.note("Brak aplikacji do wyboru pliku"); } }
    @Override protected void onActivityResult(int rq, int rs, Intent d) {
        super.onActivityResult(rq, rs, d); if (rq != REQ_SONG || rs != RESULT_OK || d == null || d.getData() == null) return; Uri u = d.getData(); try { getContentResolver().takePersistableUriPermission(u, Intent.FLAG_GRANT_READ_URI_PERMISSION); } catch (Exception e) { }
        songUri = u.toString(); songName = queryName(u); prefs.edit().putString("song_uri", songUri).putString("song_name", songName).apply(); settings.song.setText(songName != null ? songName : "wybrano"); if (testing) endTest(); releasePlayer(); preparePlayer();
    }
    String queryName(Uri u) { try (Cursor c = getContentResolver().query(u, new String[]{OpenableColumns.DISPLAY_NAME}, null, null, null)) { return c != null && c.moveToFirst() ? c.getString(0) : null; } catch (Exception e) { return null; } }

    // ---------- dźwięk ----------
    void preparePlayer() {
        releasePlayer(); try { MediaPlayer m = new MediaPlayer(); m.setAudioAttributes(new AudioAttributes.Builder().setContentType(AudioAttributes.CONTENT_TYPE_MUSIC).setUsage(AudioAttributes.USAGE_MEDIA).build()); if (songUri != null) m.setDataSource(this, Uri.parse(songUri)); else { AssetFileDescriptor a = getResources().openRawResourceFd(R.raw.hit_song); m.setDataSource(a.getFileDescriptor(), a.getStartOffset(), a.getLength()); a.close(); }
            m.setOnPreparedListener(new MediaPlayer.OnPreparedListener() { public void onPrepared(MediaPlayer p) { playerReady = true; if (playAfterPrepare) { playAfterPrepare = false; p.start(); } } }); m.setOnErrorListener(new MediaPlayer.OnErrorListener() { public boolean onError(MediaPlayer p, int a, int b) { releasePlayer(); if (testing) endTest(); return true; } }); m.setOnCompletionListener(new MediaPlayer.OnCompletionListener() { public void onCompletion(MediaPlayer p) { if (testing) endTest(); } }); m.prepareAsync(); player = m;
        } catch (Exception e) { player = null; playerReady = false; }
    }
    void playSong() { if (player == null) preparePlayer(); if (player == null) { fx.note("Nie można odtworzyć piosenki"); if (testing) endTest(); return; } if (playerReady) { try { player.seekTo(0); player.start(); } catch (Exception e) { } } else playAfterPrepare = true; }
    void stopSong() { playAfterPrepare = false; try { if (playerReady && player != null && player.isPlaying()) { player.pause(); player.seekTo(0); } } catch (Exception e) { } }
    void releasePlayer() { playerReady = playAfterPrepare = false; try { if (player != null) player.release(); } catch (Exception e) { } player = null; }
    void playFail() { if (failPlayer != null) failPlayer.release(); failPlayer = MediaPlayer.create(this, R.raw.fail_buzzer); if (failPlayer != null) failPlayer.start(); }

    // ---------- cykl życia ----------
    @Override public void onBackPressed() { if (tex != null) closeTex(tex); else if (duel != null) closeDuel(); else if (open) closeSettings(); else if (rec && loader == null) openSettings(); else super.onBackPressed(); }
    @Override protected void onResume() { super.onResume(); Sensor s = sensors == null ? null : sensors.getDefaultSensor(Sensor.TYPE_ACCELEROMETER); if (s != null) sensors.registerListener(this, s, SensorManager.SENSOR_DELAY_UI); }
    @Override protected void onPause() { super.onPause(); if (sensors != null) sensors.unregisterListener(this); }
    @Override protected void onStop() { super.onStop(); stopSong(); if (testing) endTest(); }
    @Override protected void onDestroy() { releasePlayer(); if (pool != null) pool.release(); if (failPlayer != null) failPlayer.release(); super.onDestroy(); }
    @Override public void onAccuracyChanged(Sensor s, int a) { }
    @Override public void onSensorChanged(SensorEvent e) { if (!animEnabled || loader != null) return; float x = e.values[0], y = e.values[1]; if (!gInit) { gx = x; gy = y; gInit = true; } gx += (x - gx) * .02f; gy += (y - gy) * .02f; float tx = Math.max(-1, Math.min(1, (gx - x) / 3.5f)), ty = Math.max(-1, Math.min(1, (y - gy) / 3.5f)); back.tx = home.dial.tiltX = home.dome.tiltX = tx; back.ty = home.dial.tiltY = home.dome.tiltY = ty; }
}
