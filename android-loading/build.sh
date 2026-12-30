set -e; cd /home/claude/and; unset JAVA_TOOL_OPTIONS; rm -rf cls dex; mkdir cls dex
javac -nowarn --release 8 -cp android-34/android.jar -d cls stub/pl/mobps/blindtimer/MainActivity.java src/pl/mobps/blindtimer/Loader.java 2>&1 | grep -v "^warning\|^Note\|warning" || true
rm cls/pl/mobps/blindtimer/MainActivity*.class
java -cp r8.jar com.android.tools.r8.D8 --release --min-api 24 --lib android-34/android.jar --output dex cls/pl/mobps/blindtimer/*.class
rm -rf dec; cp -r /home/claude/work/dec dec; rm -rf dec/build
cp $1 dec/res/raw/intro.mp4
python3 - <<'PY'
import re
p='dec/smali_classes3/pl/mobps/blindtimer/MainActivity.smali'; s=open(p,encoding='utf-8').read()
m=re.search(r'\.method private final runSplash\(Landroid/view/View;Landroid/view/View;Landroid/view/View;\)V.*?\.end method',s,re.S); assert m
s=s[:m.start()]+'''.method private final runSplash(Landroid/view/View;Landroid/view/View;Landroid/view/View;)V
    .locals 0

    invoke-static {p0, p1, p2, p3}, Lpl/mobps/blindtimer/Loader;->start(Landroid/app/Activity;Landroid/view/View;Landroid/view/View;Landroid/view/View;)V

    return-void
.end method'''+s[m.end():]
old="""    if-eqz v1, :cond_0

    invoke-virtual {v1}, Landroid/media/MediaPlayer;->pause()V
"""
assert s.count(old)==1
s=s.replace(old,"""    if-eqz v1, :cond_1

    invoke-virtual {v1}, Landroid/media/MediaPlayer;->isPlaying()Z

    move-result v1

    if-eqz v1, :cond_1

    iget-object v1, p0, Lpl/mobps/blindtimer/MainActivity;->player:Landroid/media/MediaPlayer;

    invoke-virtual {v1}, Landroid/media/MediaPlayer;->pause()V
""")
open(p,'w',encoding='utf-8').write(s)
p='dec/apktool.yml'; s=open(p).read(); s=s.replace('versionCode: 17','versionCode: 18').replace('versionName: 1.7','versionName: 1.8').replace('doNotCompress:\n','doNotCompress:\n- mp4\n'); open(p,'w').write(s)
PY
java -jar /home/claude/tools/apktool.jar b -o u.apk dec 2>&1 | tail -1
cp dex/classes.dex classes4.dex; zip -q u.apk classes4.dex
rm -rf signed; java -jar /home/claude/tools/uber.jar -a u.apk --allowResign -o signed 2>&1 | grep -i "verified\|Successfully\|SHA256"
unzip -v u.apk | grep -E "mp4|classes"; ls -la signed/*.apk
