# Budowa bez Gradle: aapt2 + javac + d8 + podpis. Uzycie: build.sh wynik.apk
set -e; cd /home/claude/v9; unset JAVA_TOOL_OPTIONS; export _JAVA_OPTIONS=; S=/home/claude/and/android-34/android.jar; M=app/src/main; rm -rf b; mkdir -p b/gen b/cls b/dex
./aapt2 compile --dir $M/res -o b/res.zip; ./aapt2 link -o b/u.apk -I $S --manifest $M/AndroidManifest.xml --java b/gen -A $M/assets --min-sdk-version 24 --target-sdk-version 34 --version-code ${VC:-23} --version-name ${VN:-2.3} -0 mp4 -0 mp3 -0 wav b/res.zip
javac -nowarn -Xlint:-options --release 8 -cp $S -d b/cls b/gen/pl/mobps/blindtimer/R.java $M/java/pl/mobps/blindtimer/*.java 2>&1 | grep -v "^Note\|^warning\|^Picked" || true
java -cp /home/claude/and/r8.jar com.android.tools.r8.D8 --release --min-api 24 --lib $S --output b/dex $(find b/cls -name '*.class') 2>&1 | grep -v Picked || true
(cd b/dex && zip -q ../u.apk classes.dex); java -jar /home/claude/tools/uber.jar -a b/u.apk --allowResign -o b/s 2>&1 | grep -iE "error|Successfully|SHA256:"; cp b/s/*.apk $1; ls -la $1
