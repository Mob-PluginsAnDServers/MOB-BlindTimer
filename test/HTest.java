package pl.mobps.blindtimer;
import android.graphics.*; import android.os.*; import android.view.*; import java.io.*; import java.time.Duration; import java.util.*; import org.junit.*; import org.junit.runner.RunWith; import org.robolectric.*; import org.robolectric.android.controller.ActivityController; import org.robolectric.annotation.*; import org.robolectric.shadows.*;
@RunWith(RobolectricTestRunner.class) @Config(sdk=34) @GraphicsMode(GraphicsMode.Mode.NATIVE) @LooperMode(LooperMode.Mode.PAUSED)
public class HTest {
 MainActivity a; int W,H; String pre;
 void run(int ms){ for(int i=0;i<ms;i+=40){ ShadowLooper.idleMainLooper(40, java.util.concurrent.TimeUnit.MILLISECONDS); if(i%80==0) a.root.draw(new Canvas(sc)); } }
 Bitmap sc;
 void shot(String n) throws Exception { Bitmap b=Bitmap.createBitmap(W,H,Bitmap.Config.ARGB_8888); a.root.draw(new Canvas(b)); try(FileOutputStream o=new FileOutputStream("/tmp/h/"+pre+n+".png")){b.compress(Bitmap.CompressFormat.PNG,100,o);} }
 void start(String q,int w,int h,int ti,int bi,boolean anim){ RuntimeEnvironment.setQualifiers(q); W=w;H=h; sc=Bitmap.createBitmap(w,h,Bitmap.Config.ARGB_8888); Ui.display=null; ActivityController<MainActivity> c=Robolectric.buildActivity(MainActivity.class); RuntimeEnvironment.getApplication().getSharedPreferences("blindtimer",0).edit().clear().putBoolean("anim_enabled",false).commit(); c.setup(); a=c.get(); a.root.measure(View.MeasureSpec.makeMeasureSpec(w,View.MeasureSpec.EXACTLY),View.MeasureSpec.makeMeasureSpec(h,View.MeasureSpec.EXACTLY)); a.home.insets(ti,bi); a.settings.insets(ti,bi); a.fx.inset=ti; lay(); a.animEnabled=true; a.motion(); a.home.enter(true); }
 void lay(){ a.root.measure(View.MeasureSpec.makeMeasureSpec(W,View.MeasureSpec.EXACTLY),View.MeasureSpec.makeMeasureSpec(H,View.MeasureSpec.EXACTLY)); a.root.layout(0,0,W,H); }
 void go(int ms){ a.resetAll(); run(300); a.press(); run(200); a.startTime=SystemClock.elapsedRealtime()-ms; a.press(); lay(); }
 void states(String p) throws Exception { pre=p; run(240); shot("00enter"); run(1500); lay(); shot("01idle"); a.press(); run(160); shot("02cover"); run(900); shot("03run"); a.startTime=SystemClock.elapsedRealtime()-12340; a.press(); run(240); shot("04reveal"); run(1500); shot("05stop"); go(65430); run(1500); shot("06long");
  a.editMode=true; a.targetMs=5000; a.tolMs=10; a.render(); a.resetAll(); run(900); shot("07edit"); go(5130); run(1700); shot("08miss"); a.animFull=false; go(5000); run(200); lay(); run(350); shot("09hit"); run(2500); shot("10square"); a.closeTex(a.tex); run(700); shot("11hitdone"); a.animFull=true; go(5000); lay(); run(300); shot("12full"); a.closeTex(a.tex); run(500);
  a.safeMode=true; a.editMode=false; a.resetAll(); run(900); shot("13safeidle"); go(4200); run(1200); shot("14safe"); go(5230); run(280); shot("15over"); run(2200); shot("16over2"); a.editMode=true; a.resetAll(); run(800); shot("17both");
  a.openSettings(); lay(); run(160); shot("20setin"); run(1200); lay(); shot("21set"); a.settings.scroll.scrollTo(0,99999); run(200); shot("22setend"); a.settings.scroll.scrollTo(0,0); a.settings.target.ed.setText(""); a.saveSettings(true); run(600); shot("23error"); a.closeSettings(); run(120); shot("24setout"); run(900); }
 @Test public void phone() throws Exception { new File("/tmp/h").mkdirs(); start("w411dp-h914dp-port-420dpi",1080,2400,80,63,false); states("p"); }
 @Test public void small() throws Exception { start("w320dp-h568dp-port-xhdpi",640,1136,48,96,false); states("s"); }
 @Test public void tablet() throws Exception { start("w800dp-h1280dp-port-xhdpi",1600,2560,48,96,false); states("t"); }
}
