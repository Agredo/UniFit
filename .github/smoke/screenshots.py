"""Takes the screenshots of the READMEs, with example data that the app records itself.

Arguments: the package and, if not all are wanted, the languages.
"""
from datetime import datetime, timedelta
import json
import os
import sys
import time
import xml.etree.ElementTree as xml

import device
from device import APP, adb, back, enter, find, finish, menu, nodes, swipe, tap

LANGUAGES = {"en": "en-US", "de": "de-DE"}

# Buttons of the onboarding and of the tips; their texts come from the frameworks.
SKIP = {"en": "Skip intro", "de": "Einführung überspringen"}
HIDE = {"en": "Hide", "de": "Ausblenden"}
UNDERSTOOD = {"en": "Got it", "de": "Verstanden"}
END_TOUR = ["End tour", "Tour beenden"]

# Days before today, the exercise with weights and its repetitions per set
DAYS = [(16, "goblet-squat", 8), (14, "floor-press", 8), (11, "goblet-squat", 10), (9, "floor-press", 9),
        (7, "goblet-squat", 12), (4, "floor-press", 11), (2, "goblet-squat", 12)]


class Texts:
    def __init__(self, language):
        file = "UniFit.Services/Localization/Strings" + ("" if language == "en" else f".{language}") + ".resx"
        self.strings = {node.get("name"): node.findtext("value") for node in xml.parse(file).getroot().iter("data")}
        self.names = {}
        for content in ("exercises", "plans"):
            for entry in json.load(open(f"UniFit.Data/Content/{content}.json", encoding="utf-8")):
                self.names[entry["id"]] = entry["name"][language]

    def __getitem__(self, key):
        return self.names.get(key) or self.strings[key]


def set_day(days_ago):
    adb("shell", "am", "force-stop", APP)
    adb("shell", "date", (TODAY - timedelta(days=days_ago)).strftime("%m%d1000%Y.00"))
    adb("shell", "am", "broadcast", "-a", "android.intent.action.TIME_SET")


def start():
    adb("shell", "am", "start", "-n", adb("shell", "cmd", "package", "resolve-activity", "--brief", APP).split()[-1])
    time.sleep(20)


def shot(name):
    # The clean status bar has to be asked for again after every change of the time.
    for command in (["enter"], ["clock", "-e", "hhmm", "1000"], ["battery", "-e", "level", "100", "-e", "plugged", "false"], ["notifications", "-e", "visible", "false"]):
        adb("shell", "am", "broadcast", "-a", "com.android.systemui.demo", "-e", "command", *command)
    device.shot(name)


def choose(label, value):
    """Picks an entry from a list."""
    boxes = [box for _, description, box in nodes() if label in description and box[3] > box[1]]
    adb("shell", "input", "tap", str((boxes[-1][0] + boxes[-1][2]) // 2), str((boxes[-1][1] + boxes[-1][3]) // 2))
    time.sleep(2)
    tap(value, scroll=False)


def finish_workout(texts):
    finish(texts["Workout_Right"], [texts["Prepare_Start"], *END_TOUR, *(texts[f"Workout_{name}"] for name in ("SkipRest", "SetDone", "FeelRight", "StopTimer", "StartTimer"))])
    tap(texts["Workout_Right"])
    if find(texts["Common_Great"]):  # Only shown when there is something new to celebrate.
        tap(texts["Common_Great"])


def open_exercise(texts, exercise):
    tap(texts["Nav_Exercises"], scroll=False)
    tap(texts["Filter_Weights"], scroll=False)
    tap(texts[exercise])


def record(language):
    texts = Texts(language)
    adb("shell", "pm", "clear", APP)
    adb("shell", "pm", "grant", APP, "android.permission.POST_NOTIFICATIONS")
    adb("shell", "cmd", "locale", "set-app-locales", APP, "--user", "0", "--locales", LANGUAGES[language])

    # The first day: a goal, a plan and the equipment
    set_day(DAYS[0][0])
    start()
    tap(SKIP[language], scroll=False)
    tap(HIDE[language], scroll=False)
    tap(texts["Nav_Exercises"], scroll=False)
    tap(texts["pushup"])
    tap(UNDERSTOOD[language], scroll=False)
    back()
    tap(texts["Nav_Today"], scroll=False)
    tap(texts["Today_AddGoal"])
    tap(texts["GoalEditor_Save"])
    tap(texts["Nav_Plans"], scroll=False)
    tap(texts["dumbbell-start"])
    tap(texts["Plan_Activate"])
    tap(texts["PlanFlow_TakeGoals"], scroll=False)
    adb("shell", "am", "force-stop", APP)
    start()
    menu(texts["Nav_Equipment"])
    for weight in ("5", "7.5", "10"):
        for _ in range(3):
            swipe(500, 1900, 200)
        enter(texts["Equipment_Weight"], weight)
        tap(texts["Equipment_Add"])

    # Some weeks of training
    for days_ago, exercise, repetitions in DAYS:
        set_day(days_ago)
        start()
        tap(texts["Common_Start"])
        finish_workout(texts)
        adb("shell", "am", "force-stop", APP)
        start()
        open_exercise(texts, exercise)
        tap(texts["Exercise_Train"])
        for _ in range(repetitions - 8):
            tap("+", scroll=False)
        finish_workout(texts)

    # Today
    set_day(0)
    start()
    shot(f"{language}-today")
    tap(texts["Nav_Plans"], scroll=False)
    shot(f"{language}-plans")
    tap(texts["Nav_Exercises"], scroll=False)
    tap(texts["pushup"])
    shot(f"{language}-exercise")
    for part in ("steps", "mistakes", "science", "muscles"):
        swipe(1900, 700, 1200)
        shot(f"{language}-exercise-{part}")
    back()
    tap(texts["Nav_Exercises"], scroll=False)
    tap(texts["squat"])
    tap("Kubo, Ikebukuro & Yata, 2019")
    shot(f"{language}-source")
    adb("shell", "am", "force-stop", APP)
    start()
    open_exercise(texts, "goblet-squat")
    tap(texts["Exercise_Train"])
    shot(f"{language}-workout")
    adb("shell", "am", "force-stop", APP)
    start()
    tap(texts["Nav_Progress"], scroll=False)
    shot(f"{language}-progress")
    for part in range(1, 4):
        swipe(1900, 500, 1200)
        shot(f"{language}-progress-{part}")
    for _ in range(9):
        swipe(500, 1900, 200)
    tap(texts["Badges_Title"])
    shot(f"{language}-badges")
    back()
    menu(texts["Nav_Equipment"])
    shot(f"{language}-equipment")
    swipe(1700, 700, 1000)
    shot(f"{language}-equipment-weights")
    menu(texts["Nav_Profile"])
    enter(texts["Profile_BirthYear"], "1990")
    for _ in range(3):
        swipe(500, 1900, 200)
    choose(texts["Profile_Sex"], texts["Sex_Female"])
    enter(texts["Profile_Height"], "170")
    enter(texts["Profile_Weight"], "65")
    tap(texts["Profile_Save"])
    swipe(1700, 700, 1000)
    shot(f"{language}-profile")


adb("install", "-r", "-g", sys.argv[1])
TODAY = datetime.strptime(adb("shell", "date", "+%Y%m%d").strip(), "%Y%m%d")
adb("root")
time.sleep(3)
adb("shell", "settings", "put", "global", "auto_time", "0")
adb("shell", "settings", "put", "global", "sysui_demo_allowed", "1")
os.makedirs(device.OUT, exist_ok=True)
for name in sys.argv[2:] or LANGUAGES:
    record(name)
print("All screenshots taken.")
