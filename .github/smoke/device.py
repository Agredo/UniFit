"""Helpers that drive the app through adb."""
import html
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
    # The moving figure can delay the list of elements. An old list would be misleading, so ask again.
    for _ in range(5):
        adb("shell", "rm", "-f", "/sdcard/ui.xml")
        adb("shell", "uiautomator", "dump", "/sdcard/ui.xml")
        xml = adb("shell", "cat", "/sdcard/ui.xml")
        if "<node " in xml:
            break
        time.sleep(1)
    found = []
    for tag in re.findall(r"<node [^>]*>", xml):
        get = lambda name: (re.search(rf' {name}="([^"]*)"', tag) or [None, ""])[1]
        box = list(map(int, re.findall(r"\d+", get("bounds"))))
        if len(box) == 4:
            found.append((html.unescape(get("text")), html.unescape(get("content-desc")), box))
    failure = next((label for label, _, _ in found if label.startswith("3D: ")), None)
    if failure:
        sys.exit(f"The 3D figure failed. {failure}")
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
        # An emulator that hangs gives no answer either, that is not a crash of the app.
        try:
            if adb("shell", "echo", "alive").strip() != "alive":
                sys.exit("The emulator does not answer any more.")
            everything = adb("logcat", "-d", "-t", "5000")
        except subprocess.TimeoutExpired:
            sys.exit("The emulator does not answer any more.")
        open(f"{OUT}/crash.txt", "w").write(everything)
        # The system logs far more than the app, so pick what belongs to the crash.
        words = ("AndroidRuntime", "DOTNET", "monodroid", "mono-rt", "DEBUG   :", "libc    :", "stride", "Stride", "vulkan", APP)
        log = "\n".join(line for line in everything.splitlines() if any(word in line for word in words))
        shot("crash")
        sys.exit("The app is not running any more.\n" + log[-12000:])


def tap(text, scroll=True, instead=None):
    """instead: takes this one while the first text is missing, for pages that change on their own."""
    for attempt in range(16):
        box = find(text) or (instead and find(instead))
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


def begin(go, steps):
    """A workout with weights starts with a page to get ready, and the first one in rounds with a short tour."""
    if find(go):
        shot("workout-prepare")
        tap(go, scroll=False)
    for text in steps:
        if find(text):
            tap(text, scroll=False)


def finish(done, buttons):
    """Presses whatever the running workout offers until it is over. Timed sets and breaks can end by themselves."""
    for _ in range(150):
        seen = {text for label, description, _ in nodes() for text in (label, description)}
        if done in seen:
            return
        button = next((text for text in buttons if text in seen), None)
        box = button and find(button)
        if box:
            adb("shell", "input", "tap", str((box[0] + box[2]) // 2), str((box[1] + box[3]) // 2))
        time.sleep(1)
        check()
    sys.exit("The workout does not end.")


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


def swipe(start, end, duration=400):
    adb("shell", "input", "swipe", "540", str(start), "540", str(end), str(duration))


def menu(text):
    """Opens a page of the flyout menu. Only pages at the start of a tab show the menu button."""
    adb("shell", "input", "tap", "70", "200")
    time.sleep(2)
    tap(text, scroll=False)
