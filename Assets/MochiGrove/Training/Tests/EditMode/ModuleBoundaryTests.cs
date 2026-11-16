using System.Linq;
using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Training.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace MochiGrove.Training.Tests.EditMode
{
    public sealed class ModuleBoundaryTests
    {
        [Test]
        public void ReusableGameplayAssemblyDoesNotReferenceWorldTrainingOrOpening()
        {
            var references = typeof(ActionCoordinator).Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name).ToArray();
            Assert.That(references.Any(name => name.StartsWith("MochiGrove.World") || name.StartsWith("MochiGrove.Training") || name.Contains("Opening")), Is.False);
        }
        [Test]
        public void TrainingBootstrapDoesNotDirectlyPullInTerrainData()
        {
            var dependencies = AssetDatabase.GetDependencies("Assets/MochiGrove/Training/Scenes/MeadowTraining.unity", true);
            Assert.That(dependencies.Where(path => AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(TerrainData)), Is.Empty);
        }
        [Test]
        public void BothAuthoredContentVariantsMeetTheSameRuntimeContracts()
        {
            foreach (string name in new[] { "MeadowTraining", "MeadowTrainingAlternate" })
            {
                var definition = AssetDatabase.LoadAssetAtPath<TrainingDefinition>("Assets/MochiGrove/Training/Authoring/" + name + ".asset");
                Assert.That(definition, Is.Not.Null);
                Assert.DoesNotThrow(definition.Validate);
            }
        }
    }
}
