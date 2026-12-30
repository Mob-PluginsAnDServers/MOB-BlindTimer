set -x; mkdir -p o; P=pl.mobps.blindtimer
adb shell settings put global window_animation_scale 0; adb install old.apk; adb install -r new.apk > o/install.txt 2>&1; cat o/install.txt
adb logcat -c; adb shell "screenrecord --time-limit 14 --bit-rate 12000000 /sdcard/r.mp4" & 
sleep 2; adb shell am start -W -n $P/.MainActivity > o/start.txt; sleep 15; adb pull /sdcard/r.mp4 o/r.mp4
adb exec-out screencap -p > o/main.png; S=$(adb shell wm size | grep -o '[0-9]*x[0-9]*' | tail -1); W=${S%x*}; H=${S#*x}
adb shell input tap $((W/2)) $((H/2)); sleep 1; adb exec-out screencap -p > o/running.png; adb shell input tap $((W/2)) $((H/2)); sleep 1; adb exec-out screencap -p > o/stopped.png
adb shell am force-stop $P; adb shell am start -n $P/.MainActivity; sleep 3; adb shell input tap $((W/2)) $((H/3)); sleep 2; adb exec-out screencap -p > o/skipped.png
adb logcat -d | grep -E "AndroidRuntime|FATAL|MediaPlayer|blindtimer" | tail -80 > o/log.txt; adb shell dumpsys gfxinfo $P | head -30 > o/gfx.txt; exit 0
