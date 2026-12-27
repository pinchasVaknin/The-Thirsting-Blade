using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public sealed class SceneryTests
    {
        /// <summary>A thing that is swapped for a finer version must do it far away and by dissolving, or it sharpens before the eyes of the player.</summary>
        [Test]
        public void VersionsOfAModel_ChangeFarAwayAndSlowly()
        {
            int seen = 0;
            foreach (string id in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game/Prefabs" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id));
                if (!prefab.TryGetComponent(out LODGroup group) || group.lodCount < 2) continue;
                seen++;
                Assert.That(group.fadeMode, Is.EqualTo(LODFadeMode.CrossFade), prefab.name);
                LOD[] lods = group.GetLODs();
                float metres = group.size / (2f * Mathf.Tan(29f * Mathf.Deg2Rad) * lods[0].screenRelativeTransitionHeight);
                Assert.That(metres, Is.GreaterThan(20f), $"{prefab.name} changes {metres:0} m away");
                for (int i = 1; i < lods.Length; i++) Assert.That(lods[i].screenRelativeTransitionHeight, Is.LessThan(lods[i - 1].screenRelativeTransitionHeight), prefab.name);
                foreach (LOD lod in lods)
                    foreach (Renderer part in lod.renderers)
                        foreach (Material material in part.sharedMaterials)
                            Assert.That(material.shader.keywordSpace.FindKeyword("LOD_FADE_CROSSFADE").isValid, $"{prefab.name}: {material.shader.name} cannot dissolve");
            }
            Assert.That(seen, Is.GreaterThan(20));
        }
    }
}
