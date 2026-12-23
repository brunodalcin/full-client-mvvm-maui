#!/usr/bin/env python3
"""Uses the installed Android app the way a person would and checks what is on the screen.

Needs a running emulator with the app installed and the demo API (docker compose up) with fresh data.

    python3 tests/ui/android_smoke.py screenshots
"""
import pathlib
import re
import shlex
import subprocess
import sys
import time
import xml.etree.ElementTree as ET

APP = "dev.clienthub.app"
WAIT = 90  # seconds; software-emulated devices are slow
SHOTS = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else "screenshots")


def adb(*args, binary=False):
    result = subprocess.run(["adb", *args], capture_output=True, timeout=120)
    return result.stdout if binary else result.stdout.decode(errors="replace")


def shell(command):
    return adb("shell", command)


def nodes():
    """Every visible element as (texts, bounds, attributes)."""
    shell("uiautomator dump /sdcard/ui.xml")
    try:
        root = ET.fromstring(shell("cat /sdcard/ui.xml"))
    except ET.ParseError:
        return []
    found = []
    for node in root.iter("node"):
        left, top, right, bottom = map(int, re.findall(r"-?\d+", node.get("bounds")))
        if right > left and bottom > top and node.get("package") in (APP, "android"):
            found.append(((node.get("text"), node.get("content-desc")), (left, top, right, bottom), node.attrib))
    return found


def find(text, exact=True, field=False):
    for texts, bounds, attributes in nodes():
        if field and not attributes["class"].endswith(("EditText", "AutoCompleteTextView")):
            continue
        if any(value.lower() == text.lower() if exact else text.lower() in value.lower() for value in texts if value):
            return bounds
    return None


def see(text, exact=False):
    """Waits until the text is on the screen."""
    deadline = time.time() + WAIT
    while time.time() < deadline:
        if bounds := find(text, exact):
            return bounds
        time.sleep(0.5)
    fail(f"never saw {text!r}")


def scroll_to(text, exact=False, field=False):
    for _ in range(14):
        if bounds := find(text, exact, field):
            if bounds[3] < HEIGHT * 0.9:
                return bounds
        shell(f"input swipe {WIDTH // 2} {HEIGHT * 6 // 10} {WIDTH // 2} {HEIGHT * 4 // 10} 400")
        time.sleep(0.7)
    fail(f"scrolled without finding {text!r}")


def tap_at(bounds):
    left, top, right, bottom = bounds
    shell(f"input tap {(left + right) // 2} {(top + bottom) // 2}")
    time.sleep(0.7)


def tap(text):
    see(text, exact=True)
    tap_at(find(text) or see(text, exact=True))


def write(field, text):
    tap_at(scroll_to(field, exact=True, field=True))
    shell("input text " + shlex.quote(text.replace(" ", "%s")))
    if "mInputShown=true" in shell("dumpsys input_method"):
        shell("input keyevent KEYCODE_BACK")  # closes the keyboard
    time.sleep(0.7)


def shot(name):
    time.sleep(1.5)
    SHOTS.mkdir(parents=True, exist_ok=True)
    (SHOTS / f"{name}.png").write_bytes(adb("exec-out", "screencap", "-p", binary=True))


def done(step):
    print(f"ok   {step}", flush=True)


def fail(reason):
    shot("failure")
    print(f"FAIL {reason}\non screen: {[t for texts, _, _ in nodes() for t in texts if t]}")
    print(adb("logcat", "-d", "-t", "400", "AndroidRuntime:E", "DOTNET:E", "mono-rt:E", "*:S"))
    sys.exit(1)


def launch():
    shell(f"monkey -p {APP} -c android.intent.category.LAUNCHER 1")


def sign_in(email, password="ClientHub#2026"):
    see("Sign in to continue")
    write("Email", email)
    write("Password", password)
    tap("Sign in")


WIDTH, HEIGHT = map(int, re.findall(r"(\d+)x(\d+)", shell("wm size"))[-1])
for scale in ("window_animation_scale", "transition_animation_scale", "animator_duration_scale"):
    shell(f"settings put global {scale} 0")
shell("cmd uimode night no")
shell(f"pm clear {APP}")

launch()
see("Sign in to continue")
shot("01-login")
sign_in("admin@clienthub.dev", "wrong")
see("Email or password is incorrect")
done("a wrong password is refused with a message")

shell(f"pm clear {APP}")
launch()
sign_in("admin@clienthub.dev")
see("Hello, Alice Admin")
see("Overdue follow-ups")
shot("02-dashboard")
done("admin signs in and sees the dashboard")

tap("Clients")
see("40 clients")
see("Import", exact=True)
shot("03-clients")
done("the list shows the demo clients")

tap("Add")
scroll_to("Save", exact=True)
tap("Save")
see("First name is required")
shot("04-form-errors")
done("an empty form shows the error of each field")
shell("input keyevent KEYCODE_BACK")

see("40 clients")
write("Name or email", "client01")
see("1 client", exact=True)
tap_at(see("client01@example.com", exact=True))
see("Follow-ups")
shot("05-client")
done("searching and opening a client")

write("New interaction", "Called from the UI test")
tap_at(scroll_to("Log", exact=True))
see("Call ·")  # the kind and author only appear once the server accepted it
scroll_to("Called from the UI test")
shot("06-timeline")
done("an interaction lands in the timeline")
shell("input keyevent KEYCODE_BACK")

tap("Import")
see("Import from CSV")
shot("07-import")
done("the import screen opens for an admin")
shell("input keyevent KEYCODE_BACK")

shell(f"am force-stop {APP}")
shell("cmd uimode night yes")
launch()
see("Hello, Alice Admin")
shot("08-dashboard-dark")
done("the session survives a restart, in the dark theme")

tap("Sign out")
sign_in("agent@clienthub.dev")
see("Hello, Diego Agent")
tap("Clients")
see("40 clients")
if find("Import"):
    fail("an agent can see the import button")
done("after signing out, an agent gets no import button")
