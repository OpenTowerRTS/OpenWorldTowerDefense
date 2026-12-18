------------------------------ MODULE Template ------------------------------
(***************************************************************************)
(* Template for a tier 2 model. Copy it to specs/<feature>/<Module>.tla,   *)
(* rename the module to match the file, and replace the example.           *)
(*                                                                         *)
(* Example: a one-slot mailbox. A producer sends numbered messages and a   *)
(* consumer receives them. It shows the parts every model needs: bounded   *)
(* constants, a type invariant, one action per interleavable step, spec    *)
(* invariants named INV_n_*, and a liveness property.                      *)
(***************************************************************************)
EXTENDS Naturals

CONSTANT MaxMessages      \* bound that keeps the state space small

VARIABLES slot,           \* message waiting in the mailbox, 0 when empty
          sent,           \* messages sent so far
          received        \* messages received so far

vars == <<slot, sent, received>>

TypeOK ==
    /\ slot \in 0..MaxMessages
    /\ sent \in 0..MaxMessages
    /\ received \in 0..MaxMessages

Init ==
    /\ slot = 0
    /\ sent = 0
    /\ received = 0

\* Models: Producer.Send()
Send ==
    /\ slot = 0
    /\ sent < MaxMessages
    /\ sent' = sent + 1
    /\ slot' = sent + 1
    /\ UNCHANGED received

\* Models: Consumer.Receive()
Receive ==
    /\ slot # 0
    /\ slot' = 0
    /\ received' = received + 1
    /\ UNCHANGED sent

\* All messages delivered: allow the system to idle instead of reporting a deadlock.
Finished ==
    /\ sent = MaxMessages
    /\ slot = 0
    /\ UNCHANGED vars

Next == Send \/ Receive \/ Finished

Spec == Init /\ [][Next]_vars /\ WF_vars(Send) /\ WF_vars(Receive)

\* Spec INV-1: no message is lost or duplicated.
INV_1_NoLoss == received + (IF slot = 0 THEN 0 ELSE 1) = sent

\* Spec R-2 (liveness): every message sent is eventually received.
PROP_2_EventuallyReceived ==
    \A n \in 1..MaxMessages : [](sent >= n => <>(received >= n))

=============================================================================
