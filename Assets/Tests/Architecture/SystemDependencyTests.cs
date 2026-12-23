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

        private static IEnumerable<string> SystemSourceFiles()
            => Directory.EnumerateFiles(Path.Combine(Application.dataPath, "Scripts"), "*.cs", SearchOption.AllDirectories)
                .Where(path => SystemDeclaration.IsMatch(File.ReadAllText(path)));

        [Test]
        public void ADR005_SystemSourcesAreFound()
            => Assert.That(SystemSourceFiles(), Is.Not.Empty, "the scan found no systems, so the rule below checks nothing");

        [Test]
        public void ADR005_NoSystemReadsGameBootstrap()
        {
            List<string> offenders = SystemSourceFiles()
                .Where(path => LineComment.Replace(File.ReadAllText(path), "").Contains("GameBootstrap."))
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
