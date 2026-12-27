"""Drives the app through adb. Texts are English, the language of the emulator."""
from datetime import datetime, timedelta
import os
import re
import subprocess
import sys
import time

APP = "com.agredoapplication.unifit"
OUT = "smoke"
os.makedirs(OUT, exist_ok=True)
shots = 0


def adb(*args, binary=False):
    result = subprocess.run(["adb", *args], capture_output=True, timeout=120)
    return result.stdout if binary else result.stdout.decode(errors="replace")


def nodes():
    adb("shell", "uiautomator", "dump", "/sdcard/ui.xml")
    xml = adb("shell", "cat", "/sdcard/ui.xml")
    found = []
    for tag in re.findall(r"<node [^>]*>", xml):
        get = lambda name: (re.search(rf' {name}="([^"]*)"', tag) or [None, ""])[1]
        box = list(map(int, re.findall(r"\d+", get("bounds"))))
        if len(box) == 4:
            found.append((get("text"), get("content-desc"), box))
    return found


def find(text):
    matches = [box for label, description, box in nodes() if text in (label, description) and box[3] > box[1]]
    return matches[-1] if matches else None


def shot(name):
    global shots
    time.sleep(4)  # The emulator needs a while to draw a new page.
    shots += 1
    with open(f"{OUT}/{shots:02}-{name}.png", "wb") as file:
        file.write(adb("exec-out", "screencap", "-p", binary=True))


def check():
    if not adb("shell", "pidof", APP).strip():
        log = adb("logcat", "-d", "-b", "crash,main", "-t", "400")
        open(f"{OUT}/crash.txt", "w").write(log)
        shot("crash")
        sys.exit("The app is not running any more.\n" + log[-6000:])


def tap(text, scroll=True):
    for attempt in range(10):
        box = find(text)
        if box:
            adb("shell", "input", "tap", str((box[0] + box[2]) // 2), str((box[1] + box[3]) // 2))
            time.sleep(3)
            check()
            return
        if scroll and attempt > 1:
            adb("shell", "input", "swipe", "540", "1700", "540", "900", "300")
        time.sleep(1.5)
    shot("missing")
    sys.exit(f"'{text}' is not on the screen. Visible: {[n[0] or n[1] for n in nodes() if n[0] or n[1]]}")


def enter(label, value):
    """Types into the field named by its description."""
    for _ in range(8):
        boxes = [box for text, description, box in nodes() if label in description and box[3] > box[1] and box[3] < 1500]
        if boxes:
            box = boxes[-1]
            adb("shell", "input", "tap", str((box[0] + box[2]) // 2), str((box[1] + box[3]) // 2))
            time.sleep(1)
            adb("shell", "input", "text", value)
            time.sleep(1)
            if "mInputShown=true" in adb("shell", "dumpsys", "input_method"):
                adb("shell", "input", "keyevent", "4")  # Closes the keyboard.
                time.sleep(1)
            return
        adb("shell", "input", "swipe", "540", "1500", "540", "900", "300")
        time.sleep(1)
    sys.exit(f"No field '{label}'. Visible: {[n[0] or n[1] for n in nodes() if n[0] or n[1]]}")


def back():
    adb("shell", "input", "keyevent", "4")
    time.sleep(2)
    check()


adb("install", "-r", "-g" if "--grant" in sys.argv else "-t", sys.argv[1])
adb("shell", "am", "start", "-n", adb("shell", "cmd", "package", "resolve-activity", "--brief", APP).split()[-1])
time.sleep(25)
check()
shot("today")

# A goal and its first workout
tap("Add target")
shot("goal-editor")
tap("Save target")
shot("today-with-goal")
tap("Start")
shot("workout")
tap("Set done")
shot("rest")
# On a slow emulator a rest can be over before it is skipped, so press whatever is there.
for _ in range(20):
    if find("Just right"):
        break
    tap("Skip rest" if find("Skip rest") else "Set done")
shot("finished")
tap("Just right")
shot("reward")
tap("Keep going")
shot("today-done")

# Exercise details
tap("Exercises")
shot("exercises")
tap("Push-up")
shot("exercise-detail")
back()

# An own plan
tap("Plans")
shot("plans")
tap("Create your own plan")
shot("new-plan")
tap("Suggest a plan")
shot("plan-editor")
tap("Add exercise")
shot("picker")
tap("Push-up")
tap("Save plan")
shot("plans-with-own")
tap("My plan: Strength")
shot("own-plan")
tap("Start this plan")
back()
tap("Progress")
shot("progress")
for part in ("load", "week", "bests"):
    adb("shell", "input", "swipe", "540", "1700", "540", "500", "400")
    shot(f"progress-{part}")
for _ in range(4):
    adb("shell", "input", "swipe", "540", "1700", "540", "500", "400")
time.sleep(1)
tap("Delete", scroll=False)
shot("delete-workout")
if not find("Delete workout?"):
    sys.exit("The question before deleting is missing.")
tap("Cancel", scroll=False)
for _ in range(9):
    adb("shell", "input", "swipe", "540", "500", "540", "1900", "200")
tap("Badges")
shot("badges")
back()

# Weights at home, then an exercise that uses them
adb("shell", "input", "tap", "70", "200")
time.sleep(2)
tap("Equipment", scroll=False)
enter("Weight in kg", "10")
tap("Add")
for _ in range(4):
    adb("shell", "input", "swipe", "540", "500", "540", "1900", "200")
shot("equipment")
adb("shell", "input", "swipe", "540", "1700", "540", "500", "400")
time.sleep(1)
shot("equipment-weights")
adb("shell", "input", "tap", "70", "200")
time.sleep(2)
tap("Exercises", scroll=False)
tap("With weights", scroll=False)
shot("exercises-weights")
tap("Goblet squat")
shot("goblet-squat")
tap("Train now: 3 sets")
shot("workout-weight")
for _ in range(8):  # The moving figure can delay the list of elements.
    seen = nodes()
    if any("10 kg" in label or "10 kg" in description for label, description, _ in seen):
        break
    time.sleep(2)
else:
    sys.exit(f"The workout has no weight. Visible: {[n[0] or n[1] for n in seen if n[0] or n[1]]}")
tap("Close", scroll=False)
tap("Stop workout", scroll=False)
back()

# Details about the user
adb("shell", "input", "tap", "70", "200")
time.sleep(2)
tap("About me", scroll=False)
shot("profile-empty")
for label, value in (("Year of birth", "1986"), ("Height in cm", "180"), ("Weight in kg", "80")):
    enter(label, value)
tap("Save and calculate")
adb("shell", "input", "swipe", "540", "1700", "540", "700", "300")
time.sleep(1)
shot("profile")
if not find("About 1,580 kcal per day") and not any("kcal per day" in n[0] for n in nodes()):
    sys.exit("The profile gives no estimate.")

# Reminders live in the flyout menu
adb("shell", "input", "tap", "70", "200")
time.sleep(2)
shot("menu")
tap("Reminders", scroll=False)
tap("Add reminder")
shot("permission")
if find("Allow"):
    tap("Allow", scroll=False)
shot("reminders")
alarms = adb("shell", "dumpsys", "alarm")
if "ReminderReceiver" not in alarms and f"{APP}" not in alarms:
    sys.exit("No alarm is set for the reminder.")

# Let the reminder come due
# After 18:00 the next reminder is tomorrow's.
now = datetime.strptime(adb("shell", "date", "+%Y%m%d%H%M").strip(), "%Y%m%d%H%M")
stamp = (now + timedelta(days=1 if now.hour >= 18 else 0)).strftime("%Y%m%d")
adb("root")
time.sleep(3)
print(adb("shell", "settings", "put", "global", "auto_time", "0"), adb("shell", "date", f"{stamp[4:]}1759{stamp[:4]}.50"))
adb("shell", "am", "broadcast", "-a", "android.intent.action.TIME_SET")
time.sleep(150)
adb("shell", "cmd", "statusbar", "expand-notifications")
time.sleep(3)
shot("notification")
if "Time for your workout" not in adb("shell", "dumpsys", "notification", "--noredact"):
    sys.exit("The reminder did not show up.")
print("Everything works.")
