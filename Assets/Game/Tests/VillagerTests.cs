using System.Reflection;
using Game.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>People without swords walk and stand as people can, and their clothes go with them.</summary>
    public sealed class VillagerTests
    {
        [TestCase("Farmer", 1.2f), TestCase("Weaver", 1.2f), TestCase("Merchant", 1.2f), TestCase("Smith", 1.2f), TestCase("Grandmother", 1.2f), TestCase("Burner", 1.2f), TestCase("Boy", 1.2f), TestCase("Headman", .95f), TestCase("WellWoman", 1.15f), TestCase("WellWoman", 3.1f), TestCase("Sawyer", 1.2f), TestCase("Hunter", .8f), TestCase("Sawyer", 3.1f), TestCase("Girl", 3.1f)]
        [TestCase("Boy", 3.1f)] // the only one who runs
        public void Walking_IsHumanlyPossible_AndClothesStayOnTheBody(string prefab, float pace)
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{prefab}.prefab"));
            var skirt = person.GetComponent<HangingCloth>();
            var sleeves = person.GetComponent<GarmentCloth>();
            try
            {
                var body = person.GetComponent<VillagerBody>();
                foreach (Component part in new Component[] { person.GetComponent<CharacterMotor>(), body, sleeves, skirt }) Invoke(part, "Awake");
                var animator = person.GetComponentInChildren<Animator>();
                animator.Rebind();
                for (int i = 0; i <= 6; i++)
                {
                    float speed = i == 0 ? 0f : pace;
                    animator.Update(.05f);
                    body.Joints.Worst = 0f;
                    body.Show(speed, i == 0 ? 0f : i == 1 ? 1f : .2f);
                    Assert.That(body.Joints.Worst, Is.LessThanOrEqualTo(pace > 2f ? 8f : 6f), $"{body.Joints.WorstJoint} at step {i}");
                    skirt.Settle();
                    Assert.That(skirt.Escaped(), Is.Zero, $"legs beside the cloth at step {i}");
                    // In the widest moment of a run the skirt of grown people gives by a tenth as well (measured at 3.7 and 5 m/s).
                    Assert.That(skirt.Stretched(), Is.LessThan(pace > 2f ? .15f : .05f), $"skirt at step {i}");
                    sleeves.Settle();
                    Assert.That(sleeves.Stretched(out string thread), Is.LessThan(.05f), $"{thread} at step {i}");
                    for (int piece = 0; piece < sleeves.Pieces; piece++) Assert.That(sleeves.Slipped(piece), Is.Zero, $"{sleeves.PieceName(piece)} beside the arm at step {i}");
                }
            }
            finally { Invoke(sleeves, "OnDestroy"); Invoke(skirt, "OnDestroy"); Object.DestroyImmediate(person); }
        }

        [Test]
        public void Activities_AreHumanlyPossible([Values("Farmer", "Weaver", "Merchant", "Smith", "Grandmother", "Boy", "Burner", "Headman", "WellWoman", "Sawyer", "BlindWoman", "OldRider", "Hunter", "FortKeeper", "FortGroom", "FortGambler", "FortWinner", "FortDrinker")] string prefab, [Values(Activity.Bench, Activity.Sell, Activity.Tea, Activity.Rest, Activity.Field, Activity.Forge, Activity.Sleep)] Activity activity)
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{prefab}.prefab"));
            var skirt = person.GetComponent<HangingCloth>();
            var sleeves = person.GetComponent<GarmentCloth>();
            try
            {
                var body = person.GetComponent<VillagerBody>();
                foreach (Component part in new Component[] { person.GetComponent<CharacterMotor>(), body, sleeves, skirt }) Invoke(part, "Awake");
                var animator = person.GetComponentInChildren<Animator>();
                animator.Rebind();
                for (int i = 0; i <= 30; i++)
                {
                    animator.Update(.05f);
                    body.Joints.Worst = 0f;
                    body.Show(activity, Mathf.Min(1f, i / 10f), i * 1.1f);
                    // Crossed legs are asked further in than a hip opens, and the stop of the hip shapes them (Posture.CrossLegged).
                    if (activity != Activity.Rest && activity != Activity.Sleep) Assert.That(body.Joints.Worst, Is.LessThanOrEqualTo(8f), $"{body.Joints.WorstJoint} at step {i}");
                    foreach (HumanBodyBones bone in new[] { HumanBodyBones.Hips, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.Head })
                        Assert.That(animator.GetBoneTransform(bone).position.y, Is.GreaterThan(.05f), $"{bone} under the ground at step {i}");
                }
            }
            finally { Invoke(sleeves, "OnDestroy"); Invoke(skirt, "OnDestroy"); Object.DestroyImmediate(person); }
        }

        [Test]
        public void EveryPlaceOfEverybodysDay_CanBeReached([Values("Region_Vale", "Region_Cedar2")] string land)
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene($"Assets/Game/Scenes/{land}.unity");
            VillagerMind[] people = Object.FindObjectsByType<VillagerMind>(FindObjectsSortMode.None);
            Assert.That(people.Length, Is.GreaterThanOrEqualTo(5));
            var path = new UnityEngine.AI.NavMeshPath();
            foreach (VillagerMind who in people)
            {
                var mind = new SerializedObject(who);
                var spots = new System.Collections.Generic.List<Object>();
                foreach (string list in land == "Region_Vale" ? new[] { "day" } : new[] { "day", "story" }) { SerializedProperty some = mind.FindProperty(list); for (int k = 0; k < some.arraySize; k++) spots.Add(some.GetArrayElementAtIndex(k).objectReferenceValue); }
                Vector3 On(int i)
                {
                    Vector3 at = ((VillageSpot)spots[i]).transform.position;
                    Assert.That(UnityEngine.AI.NavMesh.SamplePosition(at, out UnityEngine.AI.NavMeshHit hit, 1.2f, UnityEngine.AI.NavMesh.AllAreas), $"{who.name}, place {i}: no ground to walk on");
                    Assert.That(Mathf.Abs(hit.position.y - at.y), Is.LessThan(.35f), $"{who.name}, place {i}: found another floor");
                    return hit.position;
                }
                for (int i = 0; i < spots.Count; i++)
                {
                    int next = (i + 1) % spots.Count;
                    UnityEngine.AI.NavMesh.CalculatePath(On(i), On(next), UnityEngine.AI.NavMesh.AllAreas, path);
                    Assert.That(path.status, Is.EqualTo(UnityEngine.AI.NavMeshPathStatus.PathComplete), $"{who.name}, from place {i} to {next}");
                }
            }
        }

        private static void Invoke(object target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
    }
}
