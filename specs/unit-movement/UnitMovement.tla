---------------------------- MODULE UnitMovement ----------------------------
(***************************************************************************)
(* Model of SPEC-unit-movement. Each order is identified by the click that *)
(* made it and the entity it went to. Clicks, the command system, the path *)
(* finder, the path-finding system, arrival and removal interleave freely. *)
(* Frames are abstracted away: SPEC-world-loop already guarantees each     *)
(* command is processed once, at most one frame late. One ordering fact is *)
(* kept: a found path is reported as an event that walking handles before  *)
(* path finding reads the unit's next result, because movement resolution  *)
(* runs before path finding in each frame.                                 *)
(***************************************************************************)
EXTENDS Naturals, Sequences, FiniteSets

CONSTANTS Units,          \* entities that can move
          Buildings,      \* selectable entities that cannot move
          MaxClicks       \* bound on the number of clicks

Entities == Units \cup Buildings
Clicks   == 1..MaxClicks
Orders   == Clicks \X Entities
NoOrder  == <<0, "none">>

Dests     == {"reach", "unreach"}
Active    == {"waiting", "walking"}
Ended     == {"arrived", "ignored", "replaced", "removed"}
OrderStates == {"none"} \cup Active \cup Ended
\* Path finder query states. "cancelled" drops any answer that comes later.
QueryStates == {"none", "pending", "found", "failed", "cancelled", "read"}

VARIABLES cmds,      \* move commands not yet processed, oldest first
          clicks,    \* clicks made so far
          cdest,     \* destination of each click
          alive,     \* units not removed
          cur,       \* each unit's latest order, or NoOrder
          ostate,    \* state of every order
          query,     \* path finder query state, per order
          target,    \* unit has a movement target component
          path,      \* unit has a path component
          request,   \* unit has a path request component
          moving,    \* unit's velocity is not zero
          found      \* order whose PathFoundEvent for the unit is not handled yet, or NoOrder

vars == <<cmds, clicks, cdest, alive, cur, ostate, query, target, path, request, moving, found>>

TypeOK ==
    /\ clicks \in 0..MaxClicks
    /\ cdest \in [Clicks -> Dests \cup {"none"}]
    /\ alive \subseteq Units
    /\ cur \in [Units -> Orders \cup {NoOrder}]
    /\ ostate \in [Orders -> OrderStates]
    /\ query \in [Orders -> QueryStates]
    /\ \A f \in {target, path, request, moving} : f \in [Units -> BOOLEAN]
    /\ found \in [Units -> Orders \cup {NoOrder}]

Init ==
    /\ cmds = <<>>
    /\ clicks = 0
    /\ cdest = [c \in Clicks |-> "none"]
    /\ alive = Units
    /\ cur = [u \in Units |-> NoOrder]
    /\ ostate = [o \in Orders |-> "none"]
    /\ query = [o \in Orders |-> "none"]
    /\ target = [u \in Units |-> FALSE]
    /\ path = [u \in Units |-> FALSE]
    /\ request = [u \in Units |-> FALSE]
    /\ moving = [u \in Units |-> FALSE]
    /\ found = [u \in Units |-> NoOrder]

\* A query still in the path finder or waiting to be read.
Live(q) == q \in {"pending", "found", "failed"}

\* Models: PlayerInputHandler click -> MoveCommand with a copy of the selection (R-1).
Click(sel, d) ==
    /\ clicks < MaxClicks
    /\ clicks' = clicks + 1
    /\ cdest' = [cdest EXCEPT ![clicks + 1] = d]
    /\ cmds' = Append(cmds, [c |-> clicks + 1, targets |-> sel])
    /\ UNCHANGED <<alive, cur, ostate, query, target, path, request, moving, found>>

\* Models: MovementCommandProcessingSystem.Update for one command (R-2, R-3, R-4).
ProcessCommand ==
    /\ cmds # <<>>
    /\ LET cmd == Head(cmds)
           T   == cmd.targets \cap alive          \* buildings and removed units ignore it
           New == {<<cmd.c, u>> : u \in T}
           Old == {cur[u] : u \in T} \ {NoOrder}
       IN /\ cmds' = Tail(cmds)
          /\ ostate' = [o \in Orders |->
                           IF o \in New THEN "waiting"
                           ELSE IF o \in Old /\ ostate[o] \in Active THEN "replaced"
                           ELSE ostate[o]]
          /\ query' = [o \in Orders |->
                           IF o \in New THEN "pending"
                           ELSE IF o \in Old /\ Live(query[o]) THEN "cancelled"
                           ELSE query[o]]
          /\ cur' = [u \in Units |-> IF u \in T THEN <<cmd.c, u>> ELSE cur[u]]
          /\ target' = [u \in Units |-> IF u \in T THEN FALSE ELSE target[u]]
          /\ path' = [u \in Units |-> IF u \in T THEN FALSE ELSE path[u]]
          /\ request' = [u \in Units |-> IF u \in T THEN TRUE ELSE request[u]]
          /\ moving' = [u \in Units |-> IF u \in T THEN FALSE ELSE moving[u]]
    /\ UNCHANGED <<clicks, cdest, alive, found>>

\* Models: DefaultPathFinder finishing a query. A reachable destination may
\* still fail (invalid result), which counts as unreachable (R-8).
PathFinderAnswer(o) ==
    /\ query[o] = "pending"
    /\ query' = [query EXCEPT ![o] =
                    IF cdest[o[1]] = "reach" THEN "found" ELSE "failed"]
    /\ UNCHANGED <<cmds, clicks, cdest, alive, cur, ostate, target, path, request, moving, found>>

PathFinderFail(o) ==
    /\ query[o] = "pending"
    /\ cdest[o[1]] = "reach"
    /\ query' = [query EXCEPT ![o] = "failed"]
    /\ UNCHANGED <<cmds, clicks, cdest, alive, cur, ostate, target, path, request, moving, found>>

\* Models: PathFindingSystem.Update reading the unit's own query (R-5, R-7).
\* A found path is reported as a PathFoundEvent; the order keeps waiting until
\* walking handles it. Movement resolution runs first in the frame, so no
\* earlier event for the unit is still unhandled here.
ReadPath(u) ==
    /\ u \in alive
    /\ request[u]
    /\ found[u] = NoOrder
    /\ query[cur[u]] \in {"found", "failed"}
    /\ LET o == cur[u]
           ok == query[o] = "found"
       IN /\ query' = [query EXCEPT ![o] = "read"]
          /\ ostate' = IF ok THEN ostate ELSE [ostate EXCEPT ![o] = "ignored"]
          /\ request' = [request EXCEPT ![u] = FALSE]
          /\ found' = IF ok THEN [found EXCEPT ![u] = o] ELSE found
    /\ UNCHANGED <<cmds, clicks, cdest, alive, cur, target, path, moving>>

\* Models: MovementResolutionSystem.Update handling a PathFoundEvent (R-4, R-6, R-13).
\* The event carries no order: walking drops it when the unit was removed or
\* has a path request again (a newer order).
StartWalk(u) ==
    /\ found[u] # NoOrder
    /\ found' = [found EXCEPT ![u] = NoOrder]
    /\ IF u \in alive /\ ~request[u]
          THEN /\ ostate' = [ostate EXCEPT ![found[u]] = "walking"]
               /\ target' = [target EXCEPT ![u] = TRUE]
               /\ path' = [path EXCEPT ![u] = TRUE]
               /\ moving' = [moving EXCEPT ![u] = TRUE]
          ELSE UNCHANGED <<ostate, target, path, moving>>
    /\ UNCHANGED <<cmds, clicks, cdest, alive, cur, query, request>>

\* Models: MovementResolutionSystem.Update stopping an arrived unit (R-11).
Arrive(u) ==
    /\ u \in alive
    /\ path[u]
    /\ ostate' = [ostate EXCEPT ![cur[u]] = "arrived"]
    /\ target' = [target EXCEPT ![u] = FALSE]
    /\ path' = [path EXCEPT ![u] = FALSE]
    /\ moving' = [moving EXCEPT ![u] = FALSE]
    /\ UNCHANGED <<cmds, clicks, cdest, alive, cur, query, request, found>>

\* Models: World removing an entity (R-13).
Remove(u) ==
    /\ u \in alive
    /\ alive' = alive \ {u}
    /\ ostate' = IF cur[u] # NoOrder /\ ostate[cur[u]] \in Active
                    THEN [ostate EXCEPT ![cur[u]] = "removed"] ELSE ostate
    /\ query' = IF cur[u] # NoOrder /\ Live(query[cur[u]])
                   THEN [query EXCEPT ![cur[u]] = "cancelled"] ELSE query
    /\ target' = [target EXCEPT ![u] = FALSE]
    /\ path' = [path EXCEPT ![u] = FALSE]
    /\ request' = [request EXCEPT ![u] = FALSE]
    /\ moving' = [moving EXCEPT ![u] = FALSE]
    /\ UNCHANGED <<cmds, clicks, cdest, cur, found>>

\* Nothing left to do: idle instead of reporting a deadlock.
Finished ==
    /\ clicks = MaxClicks
    /\ cmds = <<>>
    /\ UNCHANGED vars

Next ==
    \/ \E sel \in (SUBSET Entities) \ {{}}, d \in Dests : Click(sel, d)
    \/ ProcessCommand
    \/ \E o \in Orders : PathFinderAnswer(o) \/ PathFinderFail(o)
    \/ \E u \in Units : ReadPath(u) \/ StartWalk(u) \/ Arrive(u) \/ Remove(u)
    \/ Finished

\* The path finder always answers and the systems keep running; the player
\* and removal are not forced to act.
Spec == Init /\ [][Next]_vars
        /\ WF_vars(ProcessCommand)
        /\ \A o \in Orders : WF_vars(PathFinderAnswer(o))
        /\ \A u \in Units : WF_vars(ReadPath(u)) /\ WF_vars(StartWalk(u))

Walking(u) == target[u] /\ path[u]

\* Spec INV-1: a unit that is not walking is stopped.
INV_1_StoppedUnlessWalking == \A u \in Units : ~Walking(u) => ~moving[u]

\* Spec INV-2 and the allowed combinations: at most one order per unit, and
\* the components match that order's state.
Allowed == {<<FALSE, FALSE, FALSE>>, <<FALSE, FALSE, TRUE>>, <<TRUE, TRUE, FALSE>>}
INV_2_OneOrder ==
    \A u \in Units :
        /\ <<target[u], path[u], request[u]>> \in Allowed
        /\ Cardinality({o \in Orders : o[2] = u /\ ostate[o] \in Active}) <= 1
        /\ (request[u] \/ (u \in alive /\ found[u] # NoOrder /\ found[u] = cur[u]))
               <=> (cur[u] # NoOrder /\ ostate[cur[u]] = "waiting")
        /\ Walking(u) <=> (cur[u] # NoOrder /\ ostate[cur[u]] = "walking")

\* Spec INV-4: an entity that cannot move never has an order.
INV_4_NoOrderForBuildings == \A o \in Orders : o[2] \in Buildings => ostate[o] = "none"

\* Spec INV-5: nothing is left for a removed unit to act on, so no late
\* result or system can touch it.
INV_5_NothingForRemoved ==
    \A u \in Units \ alive :
        /\ ~target[u] /\ ~path[u] /\ ~request[u] /\ ~moving[u]
        /\ \A o \in Orders : o[2] = u => ~Live(query[o])

\* Spec INV-3 (safety): an order that ended never changes again, so it ends one way only.
PROP_3_EndsOnce == [][\A o \in Orders : ostate[o] \in Ended => ostate'[o] = ostate[o]]_vars

\* Spec INV-3 (liveness): no order waits forever.
PROP_3_NoWaitForever == \A o \in Orders : (ostate[o] = "waiting") ~> (ostate[o] # "waiting")

=============================================================================
