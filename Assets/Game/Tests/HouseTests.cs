using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The farmhouse and the village are places, not pictures: a person can walk into every house, and the walls hold.</summary>
    public sealed class HouseTests
    {
        // Places as in make_house.py: x along the front, y into the house, z up.
        [TestCase(0f, -6f, 0f, .42f, -1.3f, TestName = "OverTheVeranda_ToTheHearth")]
        [TestCase(-2.6f, -6f, -2.6f, .05f, -.9f, TestName = "ThroughTheDoor_ToTheKitchen")]
        public void APersonWalksIn(float fromX, float fromY, float toX, float floor, float toY)
        {
            Vector3 end = Walk(new Vector3(fromX, 0f, fromY), new Vector3(toX, 0f, toY));
            Assert.That(new Vector2(end.x - toX, end.z - toY).magnitude, Is.LessThan(.15f), $"stopped at {end}");
            Assert.That(end.y, Is.EqualTo(floor).Within(.08f), "stands on the floor");
        }

        [Test]
        public void FromTheKitchen_UpToTheHearth_AndOnToTheMats()
        {
            Vector3 end = Walk(new Vector3(-2.6f, .05f, -.4f), new Vector3(-1.3f, 0f, -.4f), new Vector3(-1.2f, 0f, .75f), new Vector3(1.2f, 0f, .75f), new Vector3(1.4f, 0f, .2f), new Vector3(2.5f, 0f, .2f));
            Assert.That(end.x, Is.GreaterThan(2.35f), $"stopped at {end}");
            Assert.That(end.y, Is.EqualTo(.42f).Within(.08f));
        }

        [Test]
        public void WallsHold()
        {
            Assert.That(Walk(new Vector3(-1f, 0f, 6f), new Vector3(-1f, 0f, 0f)).z, Is.GreaterThan(2.8f), "the back wall");
            Assert.That(Walk(new Vector3(9f, 0f, 1f), new Vector3(0f, 0f, 1f)).x, Is.GreaterThan(5.5f), "the wall of the room of mats");
        }

        // Places as in make_village.py.
        [TestCase("Cottage0", 1.8f, -6f, 1.8f, -1.6f, .42f, TestName = "Cottage_OverTheVeranda")]
        [TestCase("Cottage0", -.75f, -6f, -.75f, -.9f, .05f, TestName = "Cottage_ThroughTheDoor")]
        [TestCase("Cottage1", -1.65f, -6f, -1.65f, -.9f, .05f, TestName = "OldCottage_ThroughTheDoor")]
        [TestCase("Shop", -2.6f, -6f, -2.6f, 5f, 0f, TestName = "Shop_InByTheFront_OutByTheBack")]
        [TestCase("Shop", .9f, -6f, .9f, -.9f, .42f, TestName = "Shop_UpToTheGoods")]
        [TestCase("Smithy", -1.8f, -6f, -1.8f, -1f, .05f, TestName = "Smithy_ToTheAnvil")]
        [TestCase("Barn", 0f, -5f, 0f, -.3f, .05f, TestName = "Barn_ToTheStraw")]
        [TestCase("PracticeHouse", 0f, -5f, 0f, -.6f, .12f, TestName = "PracticeHouse_ToTheStrawMan")]
        [TestCase("BurnerHut", 0f, -5f, 0f, -.8f, .05f, TestName = "BurnerHut_ThroughTheDoor")]
        [TestCase("ForestHouse1", 0f, -5f, 0f, -.8f, .05f, TestName = "ForestHouse_ThroughTheDoor")]
        [TestCase("ForestHall", -.9f, -6f, -.9f, -1.2f, .05f, TestName = "ForestHall_ThroughTheDoor")]
        [TestCase("HunterHut", 0f, -5f, 0f, -.8f, .05f, TestName = "HunterHut_ThroughTheDoor")]
        [TestCase("RuinedHouse", -.9f, -6f, -.9f, -1.9f, .04f, TestName = "RuinedHouse_UnderWhatIsLeftOfTheRoof")]
        [TestCase("VillageGate", 0f, -4f, 0f, 4f, 0f, TestName = "Gate_Through")]
        public void APersonWalksInto(string house, float fromX, float fromY, float toX, float toY, float floor)
        {
            Vector3 end = WalkIn(house, new Vector3(fromX, 0f, fromY), new Vector3(toX, 0f, toY));
            Assert.That(new Vector2(end.x - toX, end.z - toY).magnitude, Is.LessThan(.15f), $"stopped at {end}");
            Assert.That(end.y, Is.EqualTo(floor).Within(.08f), "stands on the floor");
        }

        [TestCase("Cottage0", 3.4f)]
        [TestCase("Cottage1", 3.4f)]
        [TestCase("Shop", 2.8f)]
        [TestCase("Smithy", 2.8f)]
        [TestCase("Storehouse", 1.9f)]
        [TestCase("Barn", 1.9f)]
        [TestCase("PracticeHouse", 2.9f)]
        [TestCase("BurnerHut", 1.9f)]
        [TestCase("HunterHut", 1.9f)]
        [TestCase("ForestHouse0", 1.9f)]
        [TestCase("ForestHall", 2.8f)]
        [TestCase("Kiln", 1.5f)]
        [TestCase("BrushFence", .2f)]
        [TestCase("Well", .6f)]
        public void WallsOfTheVillageHold(string house, float stopsBefore)
        {
            Assert.That(WalkIn(house, new Vector3(.4f, 0f, 7f), new Vector3(.4f, 0f, -7f)).z, Is.GreaterThan(stopsBefore - .6f), "from behind");
        }

        private static Vector3 Walk(params Vector3[] way) => WalkIn("Minka", way);

        /// <summary>Walks a body of the player's size from the first place through the others. Returns where it came to.</summary>
        private static Vector3 WalkIn(string model, params Vector3[] way)
        {
            GameObject house = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{model}.prefab"));
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube), person = new GameObject("Person");
            try
            {
                house.transform.position = Vector3.zero;
                ground.transform.localScale = new Vector3(60f, 1f, 60f);
                ground.transform.position = new Vector3(0f, -.5f, 0f);
                var body = person.AddComponent<CharacterController>();
                var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Player.prefab").GetComponent<CharacterController>();
                (body.height, body.radius, body.skinWidth, body.center, body.stepOffset, body.slopeLimit) = (player.height, player.radius, player.skinWidth, player.center, player.stepOffset, player.slopeLimit);
                body.enabled = false;
                person.transform.position = InUnity(way[0]) + Vector3.up * .02f;
                body.enabled = true;
                Physics.SyncTransforms();
                for (int i = 1; i < way.Length; i++)
                    for (int step = 0; step < 300; step++)
                    {
                        Vector3 left = InUnity(way[i]) - person.transform.position;
                        left.y = 0f;
                        if (left.magnitude < .06f) break;
                        body.Move(Vector3.ClampMagnitude(left, .05f) + Vector3.down * .06f);
                    }
                Vector3 end = person.transform.position;
                return new Vector3(-end.x, end.y, -end.z);
            }
            finally { foreach (GameObject o in new[] { house, ground, person }) Object.DestroyImmediate(o); }
        }

        /// <summary>x along the front, z into the house; the model looks the other way.</summary>
        private static Vector3 InUnity(Vector3 p) => new Vector3(-p.x, p.y, -p.z);
    }
}
