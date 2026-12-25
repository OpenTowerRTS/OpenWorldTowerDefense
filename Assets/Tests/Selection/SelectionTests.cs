using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.PlayerControl;
using NUnit.Framework;

namespace Game.Tests.Selection
{
    // Design: DES-unit-selection. Selection belongs to player control, not to the World (ADR-008).
    public class SelectionTests
    {
        private World _world;
        private PlayerSelection _selection;
        private HighlightRecorder _highlights;
        private EntityID _a;
        private EntityID _b;

        private sealed class HighlightRecorder : IUpdatableSystem
        {
            private readonly World _world;
            public List<List<EntityID>> Received { get; } = new();

            public HighlightRecorder(World world) => _world = world;

            public void Update(float deltaTime)
            {
                _world.Events.GetEvents(out List<HighlightEntitiesEvent> events);
                Received.AddRange(events.Select(e => e.EntityIDs.ToList()));
            }
        }

        [SetUp]
        public void SetUp()
        {
            _world = new World();
            _world.Initialize();
            _selection = new PlayerSelection();
            _highlights = new HighlightRecorder(_world);

            SelectSystem select = new(_selection);
            select.Initialize(_world);
            _world.AddSystem(World.EWorldPhase.Command, select);
            _world.AddSystem(World.EWorldPhase.Presentation, _highlights);

            _a = _world.RegisterEntity();
            _b = _world.RegisterEntity();
        }

        private void Click(EntityID? target) => _world.Commands.AddCommand(new SelectCommand(target));

        private void RunFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                _world.Update(0.016f);
            }
        }

        [Test]
        public void ADR008_WorldHoldsNoSelectionState()
        {
            string[] offenders = typeof(World)
                .GetMembers(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(m => m is FieldInfo or PropertyInfo)
                .Select(m => m.Name)
                .Where(n => n.ToLowerInvariant().Contains("select") || n.ToLowerInvariant().Contains("highlight"))
                .ToArray();

            Assert.That(offenders, Is.Empty, "selection belongs to player control: " + string.Join(", ", offenders));
        }

        [Test]
        public void Select_ClickingAnEntitySelectsIt()
        {
            Click(_a);
            RunFrames(1);

            Assert.That(_selection.Selected, Is.EqualTo(new[] { _a }));
        }

        [Test]
        public void Select_ClickingAnotherEntityReplacesTheSelection()
        {
            Click(_a);
            RunFrames(1);
            Click(_b);
            RunFrames(1);

            Assert.That(_selection.Selected, Is.EqualTo(new[] { _b }));
        }

        [Test]
        public void Select_ClickingNothingClearsTheSelection()
        {
            Click(_a);
            RunFrames(1);
            Click(null);
            RunFrames(1);

            Assert.That(_selection.Selected, Is.Empty);
        }

        // Spec: SPEC-unit-selection INV-1
        [Test]
        public void INV1_RemovingTheSelectedEntityEmptiesTheSelectionAtOnce()
        {
            Click(_a);
            RunFrames(1);

            _world.UnregisterEntity(_a);

            Assert.That(_selection.Selected, Is.Empty);
        }

        // Spec: SPEC-unit-selection INV-1
        [Test]
        public void INV1_RemovingAnotherEntityKeepsTheSelection()
        {
            Click(_a);
            RunFrames(1);

            _world.UnregisterEntity(_b);

            Assert.That(_selection.Selected, Is.EqualTo(new[] { _a }));
        }

        // Spec: SPEC-unit-selection R-1
        [Test]
        public void R1_ClickedEntityRemovedBeforeTheClickTakesEffectKeepsTheSelection()
        {
            Click(_a);
            RunFrames(1);
            Click(_b);

            _world.UnregisterEntity(_b);
            RunFrames(1);

            Assert.That(_selection.Selected, Is.EqualTo(new[] { _a }));
        }

        [Test]
        public void Highlight_EachClickHighlightsWhatWasSelectedThen()
        {
            Click(_a);
            Click(_b);
            Click(null);
            RunFrames(2);

            Assert.That(_highlights.Received, Is.EqualTo(new[]
            {
                new List<EntityID> { _a },
                new List<EntityID> { _b },
                new List<EntityID>(),
            }));
        }
    }
}
