"""Move-and-watch play-test for unit movement (specs/unit-movement/spec.md).

Drives the open Editor through the Unity CLI: real Input System clicks, real frame rates, and a
per-frame recorder (recorder_install.cs) instead of CLI polling. The Editor must already be in Play mode
on the Sandbox scene. Prints one summary per frame rate and writes the raw CSV and a JSON report.

    python tools/playtest/move_playtest.py --out <folder> [--fps 60 0]
"""

import argparse
import csv
import json
import math
import shutil
import subprocess
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
UNITY = shutil.which("unity") or "unity"

# Sandbox scene layout: the unit starts east of three vertical obstacles.
CAMERA = (-0.21, -0.21, -10.0)  # the Sandbox camera's position in the scene
START = (2.59, 0.34)
BEHIND_WALL = (-3.0, -1.0)  # reached by walking around the top of the first obstacle
FAR_WEST = (-5.8, -3.0)  # long path, so an order can interrupt it mid-walk
EAST = (4.0, -3.0)
FAR_EAST = (8.0, 3.0)  # long path back around the first obstacle, so the next order lands mid-walk
INSIDE_OBSTACLE = (-1.77, -3.0)  # inside the first obstacle: unreachable

UNIT_ID = None  # set by find_unit: entity ids depend on registration order, so they change between runs
EDGE_PAN_PX = 25  # PlayerInputHandler pans the camera when the pointer is this close to an edge
NO_PROGRESS_S = 0.5
MOVED_EPS = 0.01


def cli(*args, timeout=60):
    out = subprocess.run([UNITY, "command", *args], capture_output=True, text=True, timeout=timeout)
    if out.returncode != 0:
        sys.exit(f"unity {' '.join(args[:2])} failed: {(out.stderr or out.stdout).strip()[:400]}")
    return out.stdout.strip()


def ev(code):
    return cli("script", "eval", "--code", code)


def screen_of(world):
    xy = ev(f"var s = Camera.main.WorldToScreenPoint(new Vector3({world[0]}f,{world[1]}f,0)); "
            "var c = System.Globalization.CultureInfo.InvariantCulture; "
            "return s.x.ToString(\"0.#\", c) + \";\" + s.y.ToString(\"0.#\", c) + \";\" + Screen.width + \";\" + Screen.height;")
    x, y, w, h = (float(v) for v in xy.split(";"))
    if not (EDGE_PAN_PX < x < w - EDGE_PAN_PX and EDGE_PAN_PX < y < h - EDGE_PAN_PX):
        sys.exit(f"{world} is at screen ({x}, {y}), off screen or close enough to an edge to pan the camera")
    return x, y


def click(screen, button="left"):
    """One CLI call per click: each call costs about a second, and a mid-walk order must land mid-walk."""
    cli("runtime", "simulate_pointer", "--x", str(screen[0]), "--y", str(screen[1]), "--action", "click",
        "--button", button)


def path_length(frm, to):
    """Length of the navigation mesh path, the distance the unit should walk (0 when no path)."""
    return float(ev(
        "var p = new UnityEngine.AI.NavMeshPath(); "
        f"UnityEngine.AI.NavMesh.CalculatePath(new Vector3({frm[0]}f,{frm[1]}f,0), "
        f"new Vector3({to[0]}f,{to[1]}f,0), UnityEngine.AI.NavMesh.AllAreas, p); "
        "if (p.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) return 0f; float d = 0; "
        "for (int i = 1; i < p.corners.Length; i++) d += Vector2.Distance(p.corners[i-1], p.corners[i]); "
        "return d.ToString(System.Globalization.CultureInfo.InvariantCulture);"))


def walking():
    return ev(f"return GameBootstrap.World.TryGetComponentFromEntity(new EntityID({UNIT_ID}), out MovementTargetComponent _);").lower() == "true"


def wait_for(check, limit_s):
    end = time.time() + limit_s
    while time.time() < end:
        if check():
            return True
        time.sleep(0.05)
    return False


def idle_frame():
    """The frame number if the unit has no target and no request, else -1."""
    return int(ev(f"var w = GameBootstrap.World; var id = new EntityID({UNIT_ID}); "
                  "return (!w.TryGetComponentFromEntity(id, out MovementTargetComponent _) && "
                  "!w.TryGetComponentFromEntity(id, out PathFindingRequest _) ? Time.frameCount : -1).ToString();"))


def make_idle_check():
    """True once the unit is idle on two polls at least 2 frames apart.

    For one frame after a path is found the unit has no request and no target yet (spec, allowed
    combinations), so one idle poll can be that gap. The gap lasts one frame, so a second idle poll two
    or more frames later is past it, and an ignored order (the unit never walks) still finishes.
    """
    first = []

    def check():
        frame = idle_frame()
        if frame < 0:
            first.clear()
        elif not first:
            first.append(frame)
        else:
            return frame - first[0] >= 2
        return False
    return check


def find_unit():
    """The Sandbox scene has exactly one unit (an entity with movement); return its entity id."""
    ids = ev("return string.Join(\";\", System.Linq.Enumerable.Select("
             "GameBootstrap.World.GetEntitiesWithComponent<MovementComponent>(), e => e.Id));").split(";")
    if len(ids) != 1 or not ids[0]:
        sys.exit(f"expected exactly one unit in the scene, found {ids}")
    return int(ids[0])


def reset_camera():
    """Parks the pointer mid-screen so edge panning stops, then puts the camera back where the scene has it.

    A fresh Play session can start with the pointer near an edge, which scrolls the camera every frame.
    """
    size = ev("return Screen.width + \";\" + Screen.height;").split(";")
    cli("runtime", "simulate_pointer", "--x", str(int(size[0]) // 2), "--y", str(int(size[1]) // 2), "--action", "move")
    time.sleep(0.2)
    ev(f"Camera.main.transform.position = new Vector3({CAMERA[0]}f,{CAMERA[1]}f,{CAMERA[2]}f); return 0;")
    time.sleep(0.2)


def reset_unit(screens):
    """Puts the unit back at its start with nothing selected, so every frame rate runs the same test."""
    click(screens["deselect"], button="right")
    ev(f"GameBootstrap.World.GetEntityObject(new EntityID({UNIT_ID}), out GameObject go); go.transform.position = new Vector3({START[0]}f,{START[1]}f,0); "
       "var rb = go.GetComponent<Rigidbody2D>(); rb.position = go.transform.position; rb.linearVelocity = Vector2.zero; "
       "return 0;")
    time.sleep(0.3)


def run_scenarios(screens, speed):
    """Gives the orders. Which frame each one landed on is read from the recording, not timed here."""
    orders = []

    def order(label, dest, expect):
        orders.append({"label": label, "dest": dest, "expect": expect})
        click(screens[dest])

    click(screens[START])  # select the unit through the same click path the player uses
    time.sleep(0.3)

    def wait(check, limit_s, what):
        if not wait_for(check, limit_s):
            timeouts.append(f"after '{orders[-1]['label']}': timed out waiting for the unit to {what}")

    timeouts = []
    order("reachable", BEHIND_WALL, "arrive")
    wait(make_idle_check(), 4 * 9 / speed + 3, "stop")
    time.sleep(0.5)

    order("long walk (gets replaced)", FAR_EAST, "replaced")
    wait(walking, 3, "walk")
    order("new order mid-walk", EAST, "arrive")
    wait(make_idle_check(), 4 * 16 / speed + 3, "stop")
    time.sleep(0.5)

    order("long walk (gets replaced)", FAR_WEST, "replaced")
    wait(walking, 3, "walk")
    order("unreachable mid-walk", INSIDE_OBSTACLE, "ignored")
    time.sleep(1.5)
    order("unreachable while stopped", INSIDE_OBSTACLE, "ignored")
    time.sleep(1.5)
    return orders, timeouts


def load(csv_path):
    rows = []
    with open(csv_path, newline="") as f:
        for r in csv.DictReader(f):
            row = {k: (float(v) if v != "" else None) for k, v in r.items()}
            if row["entity"] == UNIT_ID:
                rows.append(row)
    return rows


def attach_click_frames(rows, orders):
    """The first left click selects the unit; each later one is the next order."""
    clicks = [r for r in rows if r["click"] == 1]
    if len(clicks) != len(orders) + 1:
        sys.exit(f"expected {len(orders) + 1} left clicks in the recording, found {len(clicks)}")
    if not any(r["selected"] for r in rows if clicks[0]["frame"] <= r["frame"] <= clicks[1]["frame"]):
        sys.exit("the selection click did not select the unit")
    by_frame = {r["frame"]: r for r in rows}
    for o, c in zip(orders, clicks[1:]):
        before = by_frame.get(c["frame"] - 1, c)  # the order is taken on the click frame, so look one frame back
        o["frame"] = int(c["frame"])
        o["from"] = (c["x"], c["y"])
        o["path_length"] = path_length(o["from"], o["dest"])
        o["was_walking"] = bool(before["has_target"])


def analyse(rows, orders, speed, fixed_dt, target_fps):
    findings = []
    step = speed * fixed_dt  # how far one physics step moves the unit
    frames = [r["frame"] for r in rows]
    dts = sorted(r["unscaled_dt"] for r in rows)
    span = rows[-1]["realtime"] - rows[0]["realtime"]
    fps = {"mean": round((len(rows) - 1) / span, 1) if span else None,
           "median": round(1 / dts[len(dts) // 2], 1), "worst_frame_ms": round(dts[-1] * 1000, 1)}

    # The run only means something at the frame rate it claims (testing conventions, item 12).
    if target_fps > 0 and fps["mean"] and abs(fps["mean"] - target_fps) > 0.1 * target_fps:
        findings.append(f"measured {fps['mean']} fps, not within 10% of the {target_fps} fps target")

    # Every frame must be recorded, or the motion checks below could miss something.
    gaps = [(a, b) for a, b in zip(frames, frames[1:]) if b - a != 1]
    if gaps:
        findings.append(f"recorder missed frames: {gaps[:5]}")

    def moving(r):
        return math.hypot(r["speed_x"], r["speed_y"]) > 1e-6

    # The rule that a unit that is not walking is stopped (INV-1), and the allowed component combinations.
    for r in rows:
        combo = (int(r["has_target"]), int(r["has_path"]), int(r["has_request"]))
        if combo not in {(0, 0, 0), (0, 0, 1), (1, 1, 0)}:
            findings.append(f"frame {int(r['frame'])}: forbidden component combination target/path/request={combo}")
            break
    for r in rows:
        if not r["has_target"] and moving(r):
            findings.append(f"frame {int(r['frame'])}: not walking but speed=({r['speed_x']},{r['speed_y']})")
            break

    results = []
    for i, o in enumerate(orders):
        start = o["frame"]
        end = orders[i + 1]["frame"] if i + 1 < len(orders) else frames[-1] + 1
        seg = [r for r in rows if start <= r["frame"] < end]
        res = {"label": o["label"], "dest": o["dest"], "path_length": round(o["path_length"], 3),
               "click_frame": start, "was_walking": o["was_walking"]}
        if "mid-walk" in o["label"] and not o["was_walking"]:
            findings.append(f"{o['label']}: the unit was not walking when the click landed; scenario not exercised")
        req = next((r for r in seg if r["has_request"]), None)
        res["order_taken_after_frames"] = int(req["frame"] - start) if req else None
        if o["path_length"] == 0 and o["expect"] == "arrive":
            findings.append(f"{o['label']}: no navigation mesh path to the destination; the scenario is broken")
        # Rows from before the order is taken still hold the previous order's walk.
        taken = req["frame"] if req else start
        walk = [r for r in seg if r["has_target"] and r["frame"] > taken]
        first_walk = walk[0] if walk else None
        if first_walk and math.hypot(first_walk["target_x"] - o["dest"][0], first_walk["target_y"] - o["dest"][1]) > 0.05:
            findings.append(f"{o['label']}: the click landed at ({first_walk['target_x']}, {first_walk['target_y']}), not at {o['dest']}")

        if o["expect"] == "arrive":
            done = next((r for r in seg if first_walk and r["frame"] > first_walk["frame"]
                         and not r["has_target"] and not r["has_request"]), None)
            if done is None:
                findings.append(f"{o['label']}: never arrived")
            else:
                took = done["realtime"] - seg[0]["realtime"]
                budget = 2 * o["path_length"] / speed
                miss = math.hypot(done["x"] - o["dest"][0], done["y"] - o["dest"][1])
                res.update(took_s=round(took, 3), budget_s=round(budget, 3), stop_distance=round(miss, 4),
                           path_wait_s=round(first_walk["realtime"] - seg[0]["realtime"], 3))
                if took > budget:
                    findings.append(f"{o['label']}: arrival took {took:.2f} s, more than twice distance/speed ({budget:.2f} s)")
                # Physics moves the unit in steps of speed x physics step, so it can stop up to one step past.
                if miss > done["arrival_radius"] + step:
                    findings.append(f"{o['label']}: stopped {miss:.3f} from the destination, more than one physics step")
                after = [r for r in seg if r["frame"] > done["frame"]]
                drift = max((math.hypot(r["x"] - done["x"], r["y"] - done["y"]) for r in after), default=0)
                res["drift_after_stop"] = round(drift, 4)
                if drift > MOVED_EPS:
                    findings.append(f"{o['label']}: moved {drift:.3f} after stopping")
        # A new order stops the unit at once and it waits stopped for the path (R-4, R-5); an unreachable
        # one leaves it stopped (R-7). Physics may still finish the step it started, so allow one step.
        walks = first_walk["frame"] if first_walk and o["expect"] != "ignored" else end
        waiting = [r for r in seg if taken <= r["frame"] < walks]
        bad = [r for r in waiting if moving(r)]
        if bad:
            findings.append(f"{o['label']}: unit had speed while it should be stopped, frame {int(bad[0]['frame'])}")
        if waiting:
            moved = max(math.hypot(r["x"] - waiting[0]["x"], r["y"] - waiting[0]["y"]) for r in waiting)
            res["moved_while_stopped"] = round(moved, 4)
            if moved > step + MOVED_EPS:
                findings.append(f"{o['label']}: unit moved {moved:.3f} while it should be stopped")
        if o["expect"] == "ignored":
            settled = [r for r in seg if r["realtime"] > seg[0]["realtime"] + 0.3]
            if settled:
                drift = max(math.hypot(r["x"] - settled[0]["x"], r["y"] - settled[0]["y"]) for r in settled)
                res["drift_while_ignored"] = round(drift, 4)
                if drift > MOVED_EPS:
                    findings.append(f"{o['label']}: unit moved {drift:.3f} after an unreachable order")
            if any(r["has_target"] or r["has_request"] for r in seg[-5:]):
                findings.append(f"{o['label']}: order still active at the end, it should be ignored")

        # Oscillation: the commanded velocity flips between frames while heading for the same point.
        # The rigidbody velocity is not used: it follows on physics steps, so it flips after a turn
        # on frames that already share the new path index.
        flips = [int(b["frame"]) for a, b in zip(walk, walk[1:])
                 if a["speed_x"] * b["speed_x"] + a["speed_y"] * b["speed_y"] < 0
                 and a["path_index"] == b["path_index"]]
        # Points are reached in order (R-9): the path index only ever steps forward by one.
        skips = [int(b["frame"]) for a, b in zip(walk, walk[1:])
                 if b["path_index"] - a["path_index"] not in (0, 1)]
        if skips:
            findings.append(f"{o['label']}: path index jumped or went back at frames {skips[:3]}")
        res["direction_flips"] = len(flips)
        if flips:
            findings.append(f"{o['label']}: velocity flipped direction {len(flips)} times, first at {flips[:3]}")

        # No progress: walking for 0.5 s without moving.
        for j, a in enumerate(walk):
            k = j
            while k + 1 < len(walk) and walk[k + 1]["realtime"] - a["realtime"] < NO_PROGRESS_S:
                k += 1
            if k + 1 < len(walk) and walk[k + 1]["frame"] - a["frame"] == k + 1 - j:
                b = walk[k + 1]
                if math.hypot(b["x"] - a["x"], b["y"] - a["y"]) < MOVED_EPS:
                    findings.append(f"{o['label']}: no progress for 0.5 s from frame {int(a['frame'])}")
                    break
        results.append(res)
    return fps, results, findings


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True, type=Path)
    ap.add_argument("--fps", nargs="+", type=int, default=[60, 0])
    a = ap.parse_args()
    a.out.mkdir(parents=True, exist_ok=True)
    global UNIT_ID
    UNIT_ID = find_unit()
    speed = float(ev(f"GameBootstrap.World.TryGetComponentFromEntity(new EntityID({UNIT_ID}), out MovementComponent m); "
                     "return m.MaxSpeed.ToString(System.Globalization.CultureInfo.InvariantCulture);"))
    fixed_dt = float(ev("return Time.fixedDeltaTime.ToString(System.Globalization.CultureInfo.InvariantCulture);"))
    original_fps = int(ev("return Application.targetFrameRate;"))
    report = {}
    try:
        for target in a.fps:
            report[target or "uncapped"] = run_at(target, a.out, speed, fixed_dt)
    finally:
        cli("runtime", "set_target_frame_rate", "--frame-rate", str(original_fps))
        ev("System.AppDomain.CurrentDomain.SetData(\"playtest.rows\", null); return 0;")  # stops the recorder
    if a.fps.count(0) and any(t > 0 for t in a.fps):
        capped = max(report[t]["fps"]["mean"] for t in a.fps if t > 0)
        if report["uncapped"]["fps"]["mean"] < 2 * capped:
            report["uncapped"]["findings"].append("uncapped ran less than twice as fast as capped; the cap may not apply")
            print("   uncapped ran less than twice as fast as capped; the cap may not apply")
    (a.out / "report.json").write_text(json.dumps(report, indent=2))
    failed = [t for t, r in report.items() if r["findings"]]
    if failed:
        sys.exit(f"play-test found problems at: {', '.join(map(str, failed))}")


def run_at(target, out, speed, fixed_dt):
    cli("runtime", "set_target_frame_rate", "--frame-rate", str(target))
    # The camera can move between runs, so screen points are worked out again each time.
    reset_camera()
    screens = {name: screen_of(world) for name, world in
               {"deselect": (0.0, 3.5), START: START, BEHIND_WALL: BEHIND_WALL, FAR_WEST: FAR_WEST,
                EAST: EAST, FAR_EAST: FAR_EAST, INSIDE_OBSTACLE: INSIDE_OBSTACLE}.items()}
    reset_unit(screens)
    csv_path = (out / f"move_{target or 'uncapped'}.csv").resolve()
    print(cli("script", "eval", "--file", str(HERE / "recorder_install.cs")))
    ev(f"System.AppDomain.CurrentDomain.SetData(\"playtest.out\", @\"{csv_path}\"); return 0;")
    orders, timeouts = run_scenarios(screens, speed)
    csv_path.unlink(missing_ok=True)  # so a dump that writes nothing cannot leave an old recording to read
    print(cli("script", "eval", "--file", str(HERE / "recorder_dump.cs")))
    if not csv_path.exists():
        sys.exit(f"no recording was written to {csv_path}")
    rows = load(csv_path)
    if len(rows) < 2:
        sys.exit(f"the recording has {len(rows)} rows for unit {UNIT_ID}; cannot measure")
    attach_click_frames(rows, orders)
    fps, results, findings = analyse(rows, orders, speed, fixed_dt, target)
    if fps["mean"] is None:
        sys.exit("could not measure the frame rate: the recording spans no time")
    findings = timeouts + findings
    print(f"\n== target {target or 'uncapped'}: measured fps {fps}")
    for r in results:
        print("  ", r)
    print("   findings:", findings or "none")
    return {"fps": fps, "orders": results, "findings": findings}


if __name__ == "__main__":
    main()
