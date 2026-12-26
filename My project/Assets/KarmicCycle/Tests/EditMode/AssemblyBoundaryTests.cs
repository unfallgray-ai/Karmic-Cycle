using NUnit.Framework;

namespace KarmicCycle.Core.Tests
{
    public class AssemblyBoundaryTests
    {
        [Test]
        public void CoreIsIndependentOfUnityAndSceneScripts()
        {
            var core = typeof(CoreAssemblyMarker).Assembly;
            Assert.That(core.GetName().Name, Is.EqualTo("KarmicCycle.Core"));
            foreach (var dependency in core.GetReferencedAssemblies())
            {
                Assert.That(dependency.Name, Does.Not.StartWith("UnityEngine"));
                Assert.That(dependency.Name, Does.Not.StartWith("UnityEditor"));
                Assert.That(dependency.Name, Does.Not.StartWith("Assembly-CSharp"));
            }
        }
    }
}
