// Play-test recorder. Run with `unity command script eval --file tools/playtest/recorder_install.cs`
// while the Editor is in Play mode. It adds a step at the end of each frame's player loop that records
// every unit's state, so motion is sampled every frame rather than whenever the CLI happens to poll.
// Rows stay in memory until recorder_dump.cs writes them out. Running it again replaces the step and
// starts a fresh list, so a step left over from an earlier session never records twice.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

const string StepName = "PlaytestRecorder";
AppDomain.CurrentDomain.SetData("playtest.rows", new List<string>());

string F(float v) => v.ToString("0.#####", CultureInfo.InvariantCulture);

void Record()
{
    // Setting playtest.rows to null stops recording; the step itself stays until the next install.
    var rows = (List<string>)AppDomain.CurrentDomain.GetData("playtest.rows");
    World world = GameBootstrap.World;
    if (rows == null || world == null)
    {
        return;
    }

    Mouse mouse = Mouse.current;
    int clicked = mouse == null ? 0 : mouse.leftButton.wasPressedThisFrame ? 1 : mouse.rightButton.wasPressedThisFrame ? 2 : 0;
    foreach (EntityID id in world.GetEntitiesWithComponent<MovementComponent>().ToList())
    {
        if (!world.GetEntityObject(id, out GameObject go) || go == null)
        {
            continue;
        }

        world.TryGetComponentFromEntity(id, out MovementComponent move);
        bool hasTarget = world.TryGetComponentFromEntity(id, out MovementTargetComponent target);
        bool hasPath = world.TryGetComponentFromEntity(id, out PathComponent path);
        bool hasRequest = world.TryGetComponentFromEntity(id, out PathFindingRequest _);
        Vector2 rbVel = go.TryGetComponent(out Rigidbody2D rb) ? rb.linearVelocity : Vector2.zero;
        Vector3 p = go.transform.position;
        rows.Add(string.Join(",",
            Time.frameCount, F(Time.realtimeSinceStartup), F(Time.unscaledDeltaTime), F(Time.time),
            id.Id, F(p.x), F(p.y), F(p.z), F(move.CurrSpeed.x), F(move.CurrSpeed.y), F(rbVel.x), F(rbVel.y),
            F(move.MaxSpeed), F(move.ArrivalRadius),
            hasTarget ? 1 : 0, hasPath ? 1 : 0, hasRequest ? 1 : 0,
            hasPath ? path.CurrentPathIndex : -1, hasPath ? path.PathPoints.Length : -1,
            hasTarget ? F(target.TargetPosition.x) : "", hasTarget ? F(target.TargetPosition.y) : "",
            GameBootstrap.PlayerSelection.Selected.Contains(id) ? 1 : 0, clicked));
    }
}

PlayerLoopSystem loop = PlayerLoop.GetCurrentPlayerLoop();
for (int i = 0; i < loop.subSystemList.Length; i++)
{
    if (loop.subSystemList[i].type != typeof(PostLateUpdate))
    {
        continue;
    }

    List<PlayerLoopSystem> subs = loop.subSystemList[i].subSystemList
        .Where(s => s.type == null || s.type.Name != StepName).ToList();
    subs.Add(new PlayerLoopSystem { type = typeof(PlaytestRecorder), updateDelegate = Record });
    loop.subSystemList[i].subSystemList = subs.ToArray();
}
PlayerLoop.SetPlayerLoop(loop);

class PlaytestRecorder { }

return "recorder installed";
