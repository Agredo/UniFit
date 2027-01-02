"""Walks through the app. Texts are English, the language of the emulator."""
from datetime import datetime, timedelta
import sys
import time

from device import APP, adb, back, begin, check, enter, find, finish, menu, nodes, shot, swipe, tap

adb("install", "-r", "-g" if "--grant" in sys.argv else "-t", sys.argv[1])
adb("shell", "am", "start", "-n", adb("shell", "cmd", "package", "resolve-activity", "--brief", APP).split()[-1])
time.sleep(25)
check()

# The first start
shot("welcome")
tap("Next")
for step, choice in (("focus", "Get stronger"), ("level", "I train now and then"), ("equipment", "Dumbbells"), ("days", None), ("plan", "Dumbbells at home"), ("reminder", None)):
    if choice:
        tap(choice)
    shot(f"welcome-{step}")
    tap("Next", scroll=False)
shot("welcome-ready")
tap("Get started", scroll=False)
for step in ("week", "plan", "goal"):
    shot(f"tour-{step}")
    tap("Next", scroll=False)
shot("tour-menu")
tap("Done", scroll=False)
shot("today")
if not find("First steps"):
    swipe(600, 1900)
if not find("First steps"):
    sys.exit("The first steps are missing.")

# A goal for the running plan and the first workout
tap("Add goal")
shot("goal-editor")
tap("Save goal")
shot("today-with-goal")
tap("Add goals to the plan")
for _ in range(4):
    swipe(500, 1900)
time.sleep(1)
shot("today-plan")
tap("Start")
begin("Let’s go", ["Next", "Next", "Done"])
shot("workout")
tap("Set done")
shot("rest")
finish("Just right", ["Skip rest", "Set done", "Good", "Stop", "Start timer"])
shot("finished")
tap("Just right")
shot("reward")
tap("Keep going")
shot("today-done")

# Exercise details
tap("Exercises")
shot("exercises")
tap("Push-up")
shot("tip")
tap("Got it", scroll=False)
shot("exercise-detail")
tap("Read aloud")
shot("reading")
tap("Kikuchi & Nakazato, 2017")
shot("source")
back()
back()

# An own plan
tap("Plans")
shot("plans")
tap("Create a plan")
shot("plan-question")
tap("Suggestion by UniFit", scroll=False)
shot("new-plan")
tap("Suggest a plan")
shot("plan-preview")
tap("Adjust")
shot("plan-editor")
tap("Add exercise")
shot("picker")
tap("Push-up")
tap("Save plan", scroll=False)
shot("own-plan")
tap("Start this plan")
shot("plan-change")
tap("End plan", scroll=False)
shot("today-own-plan")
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
tap("Set as goal")
shot("goal-editor-weight")
if not any(" kg" in label or " kg" in description for label, description, _ in nodes()):
    sys.exit("The goal has no weight.")
tap("Save goal")
for _ in range(4):  # The page is still at its end, the button is further up.
    swipe(500, 1900)
time.sleep(1)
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
tap("Today", scroll=False)
if not find("Goblet squat"):
    for _ in range(4):
        swipe(1700, 900)
        time.sleep(1)
        if find("Goblet squat"):
            break
    else:
        sys.exit("The goal with a weight is missing.")
shot("today-weight-goal")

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
