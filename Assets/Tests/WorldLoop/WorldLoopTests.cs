using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Tests.WorldLoop
{
    public class WorldLoopTests
    {
        private World _world;
        private FrameClock _clock;
        private List<string> _log;

        [SetUp]
        public void SetUp()
        {
            _world = new World();
            _world.Initialize();
            _clock = new FrameClock();
            _log = new List<string>();
        }

        private void AddTo(World.EWorldPhase phase, IGameSystem system) => _world.Phases[phase].AddSystem(system);

        private void RunFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                _clock.Advance(_world);
            }
        }

        private void PhysicsTicks(int count)
        {
            for (int i = 0; i < count; i++)
            {
                _world.FixedUpdate(0.02f);
            }
        }

        private static List<int> FramesProcessed(List<(int Frame, int Id)> processed, int id)
            => processed.Where(p => p.Id == id).Select(p => p.Frame).ToList();

        private static void AssertProcessedOnce(List<(int Frame, int Id)> processed, int id)
        {
            List<int> frames = FramesProcessed(processed, id);
            Assert.That(frames, Has.Count.EqualTo(1), $"id {id} processed in frames [{string.Join(", ", frames)}]");
        }

        private static void AssertProcessedWithinOneFrame(List<(int Frame, int Id)> processed, int id, int arrivedInFrame)
        {
            List<int> frames = FramesProcessed(processed, id);
            Assert.That(frames, Is.Not.Empty, $"id {id} never processed");
            Assert.That(frames, Is.All.InRange(arrivedInFrame, arrivedInFrame + 1));
        }

        // Scenarios shared by the exactly-once and latency tests. Each returns what the reader processed.

        private List<(int Frame, int Id)> CommandFromOutsideInFrame1()
        {
            CommandReader reader = new(_world, _clock);
            AddTo(World.EWorldPhase.Command, reader);
            RunFrames(1);
            _world.Commands.AddCommand(new TestCommand(7));
            RunFrames(3);
            return reader.Processed;
        }

        private List<(int Frame, int Id)> CommandSentBySystemInFrame1()
        {
            CommandReader reader = new(_world, _clock);
            AddTo(World.EWorldPhase.Command, reader);
            AddTo(World.EWorldPhase.EventProcessing, new ActInFrame(_clock, 1, () => _world.Commands.AddCommand(new TestCommand(7))));
            RunFrames(4);
            return reader.Processed;
        }

        private List<(int Frame, int Id)> EventFromCommandPhaseReadByPresentation()
        {
            EventReader reader = new(_world, _clock);
            AddTo(World.EWorldPhase.Command, new ActInFrame(_clock, 1, () => _world.Events.AddEvent(new TestEvent(7))));
            AddTo(World.EWorldPhase.Presentation, reader);
            RunFrames(4);
            return reader.Processed;
        }

        private List<(int Frame, int Id)> EventFromOutsideInFrame1()
        {
            EventReader reader = new(_world, _clock);
            AddTo(World.EWorldPhase.EventProcessing, reader);
            RunFrames(1);
            _world.Events.AddEvent(new TestEvent(7));
            RunFrames(3);
            return reader.Processed;
        }

        private List<(int Frame, int Id)> CommandWithThreePhysicsTicksInFrame1()
        {
            CommandReader reader = new(_world, _clock);
            AddTo(World.EWorldPhase.Command, reader);
            RunFrames(1);
            _world.Commands.AddCommand(new TestCommand(7));
            PhysicsTicks(3);
            RunFrames(3);
            return reader.Processed;
        }

        private List<(int Frame, int Id)> CommandsInFrames1To5WithSomePhysicsTicks()
        {
            CommandReader reader = new(_world, _clock);
            AddTo(World.EWorldPhase.Command, reader);
            for (int id = 1; id <= 5; id++)
            {
                RunFrames(1);
                _world.Commands.AddCommand(new TestCommand(id));
                PhysicsTicks(id % 3);
            }
            RunFrames(2);
            return reader.Processed;
        }

        [Test]
        public void R1_FramePhasesRunInOrder_CommandThenEventThenPresentation()
        {
            AddTo(World.EWorldPhase.Presentation, new CallRecorder("Presentation", _log));
            AddTo(World.EWorldPhase.EventProcessing, new CallRecorder("Event", _log));
            AddTo(World.EWorldPhase.Command, new CallRecorder("Command", _log));

            RunFrames(1);

            Assert.That(_log, Is.EqualTo(new[] { "Command.Update", "Event.Update", "Presentation.Update" }));
        }

        [Test]
        public void R2_PhysicsTickRunsOnlySimulation()
        {
            AddTo(World.EWorldPhase.Command, new CallRecorder("Command", _log));
            AddTo(World.EWorldPhase.EventProcessing, new CallRecorder("Event", _log));
            AddTo(World.EWorldPhase.Presentation, new CallRecorder("Presentation", _log));
            AddTo(World.EWorldPhase.Simulation, new CallRecorder("Simulation", _log));

            PhysicsTicks(1);

            Assert.That(_log, Is.EqualTo(new[] { "Simulation.FixedUpdate" }));
        }

        [Test]
        public void R2_FrameDoesNotRunSimulation()
        {
            AddTo(World.EWorldPhase.Simulation, new CallRecorder("Simulation", _log));

            RunFrames(1);

            Assert.That(_log, Is.Empty);
        }

        [Test]
        public void R3_EveryFrameRunsAllPhases_WithoutPhysicsTicks()
        {
            AddTo(World.EWorldPhase.Command, new CallRecorder("Command", _log));
            AddTo(World.EWorldPhase.EventProcessing, new CallRecorder("Event", _log));
            AddTo(World.EWorldPhase.Presentation, new CallRecorder("Presentation", _log));

            RunFrames(2);

            Assert.That(_log.Count(e => e == "Command.Update"), Is.EqualTo(2));
            Assert.That(_log.Count(e => e == "Event.Update"), Is.EqualTo(2));
            Assert.That(_log.Count(e => e == "Presentation.Update"), Is.EqualTo(2));
        }

        [Test]
        public void R3_EveryFrameRunsAllPhases_AfterPhysicsTicks()
        {
            AddTo(World.EWorldPhase.Command, new CallRecorder("Command", _log));

            RunFrames(1);
            PhysicsTicks(2);
            RunFrames(2);

            Assert.That(_log.Count(e => e == "Command.Update"), Is.EqualTo(3));
        }

        [Test]
        public void R4_WorldHasExactlyFourPhases()
        {
            Assert.That(Enum.GetValues(typeof(World.EWorldPhase)), Has.Length.EqualTo(4));
            Assert.That(_world.Phases, Has.Count.EqualTo(4));
        }

        [Test]
        public void INV1_CommandFromOutsideTheWorld_ProcessedOnce()
            => AssertProcessedOnce(CommandFromOutsideInFrame1(), 7);

        [Test]
        public void INV1_CommandSentBySystem_ProcessedOnce()
            => AssertProcessedOnce(CommandSentBySystemInFrame1(), 7);

        [Test]
        public void INV1_EventFromCommandPhase_ProcessedOnceByPresentation()
            => AssertProcessedOnce(EventFromCommandPhaseReadByPresentation(), 7);

        [Test]
        public void INV1_EventFromOutsideTheWorld_ProcessedOnce()
            => AssertProcessedOnce(EventFromOutsideInFrame1(), 7);

        [Test]
        public void INV1_PhysicsTicksDuringFrame_CommandProcessedOnce()
            => AssertProcessedOnce(CommandWithThreePhysicsTicksInFrame1(), 7);

        [Test]
        public void INV1_CommandsInConsecutiveFrames_EachProcessedOnce()
        {
            List<(int Frame, int Id)> processed = CommandsInFrames1To5WithSomePhysicsTicks();
            for (int id = 1; id <= 5; id++)
            {
                AssertProcessedOnce(processed, id);
            }
        }

        [Test]
        public void INV2_CommandFromOutsideTheWorld_ProcessedWithinOneFrame()
            => AssertProcessedWithinOneFrame(CommandFromOutsideInFrame1(), 7, arrivedInFrame: 1);

        [Test]
        public void INV2_CommandSentBySystem_ProcessedWithinOneFrame()
            => AssertProcessedWithinOneFrame(CommandSentBySystemInFrame1(), 7, arrivedInFrame: 1);

        [Test]
        public void INV2_EventFromCommandPhase_ProcessedByPresentationWithinOneFrame()
            => AssertProcessedWithinOneFrame(EventFromCommandPhaseReadByPresentation(), 7, arrivedInFrame: 1);

        [Test]
        public void INV2_EventFromOutsideTheWorld_ProcessedWithinOneFrame()
            => AssertProcessedWithinOneFrame(EventFromOutsideInFrame1(), 7, arrivedInFrame: 1);

        [Test]
        public void INV2_PhysicsTicksDuringFrame_CommandProcessedWithinOneFrame()
            => AssertProcessedWithinOneFrame(CommandWithThreePhysicsTicksInFrame1(), 7, arrivedInFrame: 1);

        [Test]
        public void INV2_CommandsInConsecutiveFrames_EachProcessedWithinOneFrame()
        {
            List<(int Frame, int Id)> processed = CommandsInFrames1To5WithSomePhysicsTicks();
            for (int id = 1; id <= 5; id++)
            {
                AssertProcessedWithinOneFrame(processed, id, arrivedInFrame: id);
            }
        }
    }
}
