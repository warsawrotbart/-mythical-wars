using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace MythicalWars.Engine.Tests
{
    public sealed class EngineAssemblyTests
    {
        [Test]
        public void EngineDoesNotReferenceUnity()
        {
            var unityReferences = Assembly.Load("MythicalWars.Engine")
                .GetReferencedAssemblies()
                .Select(reference => reference.Name)
                .Where(name => name.StartsWith("UnityEngine") || name.StartsWith("UnityEditor"))
                .ToArray();

            Assert.That(unityReferences, Is.Empty);
        }
    }
}
