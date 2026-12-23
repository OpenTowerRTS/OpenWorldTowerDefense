using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.Architecture
{
    // Rules enforced here instead of only in docs: agents copy the code around them.
    public class SystemDependencyTests
    {
        private static readonly Regex SystemDeclaration =
            new(@"class\s+\w+\s*:[^{]*\b(IGameSystem|IUpdatableSystem|IFixedUpdatableSystem|IBaseGameSystem)\b");

        private static readonly Regex LineComment = new(@"//[^\n]*");

        private static IEnumerable<string> ScriptSourceFiles()
            => Directory.EnumerateFiles(Path.Combine(Application.dataPath, "Scripts"), "*.cs", SearchOption.AllDirectories);

        private static IEnumerable<string> SystemSourceFiles()
            => ScriptSourceFiles().Where(path => SystemDeclaration.IsMatch(File.ReadAllText(path)));

        private static string CodeOf(string path) => LineComment.Replace(File.ReadAllText(path), "");

        // Removing names the type; adding passes a value, so a file that builds one and adds a component counts.
        private static bool AddsOrRemoves(string code, string component)
            => code.Contains($"RemoveComponentFromEntity<{component}>") ||
               (code.Contains("AddComponentToEntity") &&
                Regex.IsMatch(code, $@"new\s+{component}\s*\(|\b{component}\s+\w+\s*=\s*new\s*\("));

        // Spec: SPEC-unit-movement R-4 R-11
        // A path found for an order replaced since then is only dropped if movement resolution reads it
        // before path finding reads the new order's result.
        [Test]
        public void R4_R11_GameBootstrapRunsMovementResolutionBeforePathFinding()
        {
            string bootstrap = CodeOf(Path.Combine(Application.dataPath, "Scripts", "WorldState", "GameBootstrap.cs"));
            int resolution = bootstrap.IndexOf("AddSystem(movementResolutionSystem)");
            int pathFinding = bootstrap.IndexOf("AddSystem(pathFindingSystem)");

            Assert.That(resolution, Is.GreaterThanOrEqualTo(0), "movement resolution is not added to a phase");
            Assert.That(pathFinding, Is.GreaterThan(resolution), "path finding must run after movement resolution");
        }

        [TestCase("PathFindingRequest", "PathFindingSystem.cs")]
        [TestCase("MovementTargetComponent", "MovementResolutionSystem.cs")]
        [TestCase("PathComponent", "MovementResolutionSystem.cs")]
        public void ADR004_OnlyTheOwningSystemAddsOrRemovesMovementState(string component, string owner)
        {
            List<string> changers = ScriptSourceFiles()
                .Where(path => AddsOrRemoves(CodeOf(path), component))
                .Select(Path.GetFileName)
                .ToList();

            Assert.That(changers, Is.EqualTo(new[] { owner }),
                $"{component} must be added and removed only by {owner} (ADR-004); others ask through its interface");
        }

        [Test]
        public void ADR005_SystemSourcesAreFound()
            => Assert.That(SystemSourceFiles(), Is.Not.Empty, "the scan found no systems, so the rule below checks nothing");

        [Test]
        public void ADR005_NoSystemReadsGameBootstrap()
        {
            List<string> offenders = SystemSourceFiles()
                .Where(path => CodeOf(path).Contains("GameBootstrap."))
                .Select(Path.GetFileName)
                .ToList();

            Assert.That(offenders, Is.Empty,
                "systems must receive services when created (ADR-005), not read GameBootstrap: " + string.Join(", ", offenders));
        }

        // The composition root alone decides which phase a system runs in; a system that also added
        // itself would run twice a frame.
        [Test]
        public void ADR005_NoSystemRegistersItself()
        {
            List<string> offenders = SystemSourceFiles()
                .Where(path => LineComment.Replace(File.ReadAllText(path), "").Contains("AddSystem("))
                .Select(Path.GetFileName)
                .ToList();

            Assert.That(offenders, Is.Empty,
                "only the composition root adds systems to a phase: " + string.Join(", ", offenders));
        }
    }
}
