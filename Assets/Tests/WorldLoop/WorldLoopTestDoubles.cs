using System;
using System.Collections.Generic;

namespace Game.Tests.WorldLoop
{
    public readonly struct TestCommand : ICommand
    {
        public readonly int Id;
        public TestCommand(int id) => Id = id;
    }

    public readonly struct TestEvent : IEvent
    {
        public readonly int Id;
        public TestEvent(int id) => Id = id;
    }

    /// <summary>Counts frames the way the spec defines them: frame N starts with the Nth World.Update.</summary>
    public sealed class FrameClock
    {
        public int Frame { get; private set; }
        public void Advance(World world, float deltaTime = 0.016f)
        {
            Frame++;
            world.Update(deltaTime);
        }
    }

    public sealed class CallRecorder : IUpdatableSystem, IFixedUpdatableSystem
    {
        private readonly string _name;
        private readonly List<string> _log;

        public CallRecorder(string name, List<string> log)
        {
            _name = name;
            _log = log;
        }

        public void Update(float deltaTime) => _log.Add($"{_name}.Update");
        public void FixedUpdate(float fixedDeltaTime) => _log.Add($"{_name}.FixedUpdate");
    }

    public sealed class CommandReader : IUpdatableSystem
    {
        private readonly World _world;
        private readonly FrameClock _clock;
        public List<(int Frame, int Id)> Processed { get; } = new();

        public CommandReader(World world, FrameClock clock)
        {
            _world = world;
            _clock = clock;
        }

        public void Update(float deltaTime)
        {
            _world.Commands.GetCommands(out List<TestCommand> commands);
            foreach (TestCommand command in commands)
            {
                Processed.Add((_clock.Frame, command.Id));
            }
        }
    }

    public sealed class EventReader : IUpdatableSystem
    {
        private readonly World _world;
        private readonly FrameClock _clock;
        public List<(int Frame, int Id)> Processed { get; } = new();

        public EventReader(World world, FrameClock clock)
        {
            _world = world;
            _clock = clock;
        }

        public void Update(float deltaTime)
        {
            _world.Events.GetEvents(out List<TestEvent> events);
            foreach (TestEvent evt in events)
            {
                Processed.Add((_clock.Frame, evt.Id));
            }
        }
    }

    /// <summary>Runs an action once, in the given frame, from inside a phase.</summary>
    public sealed class ActInFrame : IUpdatableSystem
    {
        private readonly FrameClock _clock;
        private readonly int _frame;
        private readonly Action _action;

        public ActInFrame(FrameClock clock, int frame, Action action)
        {
            _clock = clock;
            _frame = frame;
            _action = action;
        }

        public void Update(float deltaTime)
        {
            if (_clock.Frame == _frame)
            {
                _action();
            }
        }
    }
}
