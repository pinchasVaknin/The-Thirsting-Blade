using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>Where everything in the village stands: houses on level ground, the streets between them, fences and the field.</summary>
    internal static class Village
    {
        private readonly struct Lot
        {
            public readonly string House;
            public readonly Vector2 At;
            public readonly float Yaw, Flat, Slope;

            /// <param name="yaw">Where the front looks, in degrees from north.</param>
            /// <param name="flat">How far round the middle the ground is level.</param>
            public Lot(string house, float x, float z, float yaw, float flat, float slope = 5f) => (House, At, Yaw, Flat, Slope) = (house, new Vector2(x, z), yaw, flat, slope);
        }

        private static readonly Lot[] Lots =
        {
            new Lot("Minka", 15f, 47f, 205f, 8.5f, 6.5f),
            new Lot("Shop", -9f, 57.5f, 180f, 6f),
            new Lot("Storehouse", .5f, 59f, 184f, 4.5f),
            new Lot("Smithy", -22f, 54f, 163f, 5.5f),
            new Lot("Cottage0", -36f, 55.5f, 172f, 7f),
            new Lot("Cottage1", -30f, 34.5f, 8f, 7.5f),
            new Lot("Barn", -16.5f, 35f, 14f, 5f),
            new Lot("Cottage0", 34f, 50f, 214f, 7f),
            new Lot("PracticeHouse", -1.4f, 33.4f, 28f, 4.8f, 4f), // open to the street and to the low sun
            new Lot(null, 11f, 27f, 0f, 8f, 5f), // the field
            new Lot(null, -9f, 46.5f, 0f, 5f, 6f), // the square, with the well
        };

        /// <summary>The path of the region comes in from the south at the first point of the first street.</summary>
        private static readonly Vector2[][] Streets =
        {
            new[] { new Vector2(-7.9f, 38f), new Vector2(-8.6f, 42f), new Vector2(-9f, 47f), new Vector2(-9f, 52f) },
            new[] { new Vector2(-9f, 46.5f), new Vector2(-17f, 45.4f), new Vector2(-25f, 45f), new Vector2(-34f, 46f), new Vector2(-45f, 45.5f) },
            new[] { new Vector2(-9f, 46f), new Vector2(-2f, 42.5f), new Vector2(5f, 38.5f), new Vector2(13f, 36.5f), new Vector2(22f, 37.5f), new Vector2(30f, 42.5f) },
        };

        public static System.Collections.Generic.IReadOnlyList<Vector2[]> Ways => Streets;

        public static float StreetDistance(float x, float z)
        {
            var p = new Vector2(x, z);
            float best = float.MaxValue;
            foreach (Vector2[] street in Streets)
                for (int i = 0; i + 1 < street.Length; i++)
                {
                    Vector2 a = street[i], along = street[i + 1] - a;
                    best = Mathf.Min(best, (p - a - along * Mathf.Clamp01(Vector2.Dot(p - a, along) / along.sqrMagnitude)).magnitude);
                }
            return best;
        }

        /// <summary>The height of the land with a level place under every house. Between two places the ground belongs to the nearer one.</summary>
        public static float Level(Func<float, float, float> hills, float x, float z)
        {
            // People settled where the hills are gentle: no steep banks between one yard and the next.
            float square = hills(-9f, 46.5f);
            float land(float px, float pz) => Mathf.Lerp(hills(px, pz), square, .72f * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.75f, 1.45f, new Vector2((px + 2f) / 40f, (pz - 45f) / 18f).magnitude)));
            float sum = 0f, weights = 0f, most = 0f;
            foreach (Lot lot in Lots)
            {
                float near = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(lot.Flat, lot.Flat + lot.Slope, Vector2.Distance(new Vector2(x, z), lot.At)));
                if (near <= 0f) continue;
                float weight = near / (1.0001f - near);
                sum += weight * land(lot.At.x, lot.At.y);
                weights += weight;
                most = Mathf.Max(most, near);
            }
            return weights > 0f ? Mathf.Lerp(land(x, z), sum / weights, most) : land(x, z);
        }

        /// <summary>How bare feet have worn the ground: streets, yards, the square, the field.</summary>
        public static float Worn(float x, float z, float ragged)
        {
            float worn = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(1.5f, 2.9f, StreetDistance(x, z) + ragged));
            foreach (Lot lot in Lots) worn = Mathf.Max(worn, (lot.House == null ? .9f : 1f) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(lot.Flat - 1.8f, lot.Flat + .8f, Vector2.Distance(new Vector2(x, z), lot.At) + ragged)));
            return worn;
        }

        /// <summary>May the forest grow here? Not in the yards, not on the streets, and only behind the houses.</summary>
        public static bool IsOutside(float x, float z, float margin)
        {
            if (StreetDistance(x, z) < 4f + margin) return false;
            foreach (Lot lot in Lots) if (Vector2.Distance(new Vector2(x, z), lot.At) < lot.Flat + 2.5f + margin) return false;
            return new Vector2((x + 2f) / 40f, (z - 46f) / 15f).magnitude > 1f;
        }

        /// <param name="put">Prefab, x, z, yaw, scale, room round it.</param>
        public static void Place(Func<string, float, float, float, float, float, GameObject> put, Func<float, float, Vector3> ground)
        {
            var names = new HashSet<string>();
            foreach (Lot lot in Lots)
            {
                if (lot.House == null) continue;
                GameObject house = put(lot.House, lot.At.x, lot.At.y, lot.Yaw, 1f, lot.Flat);
                for (int n = 2; !names.Add(house.name); n++) house.name = $"{lot.House} ({n})"; // found by name: each has its own
            }
            put("VillageGate", -7.75f, 33f, 184f, 1f, 3f);
            put("Well", -14.2f, 48.6f, 150f, 1f, 2.5f);
            put("Bench", -5.0f, 47.6f, 235f, 1f, 1.6f);
            put("Bench", -29.3f, 47.7f, 180f, 1f, 1.6f);
            put("Cart", -12.8f, 40.6f, 235f, 1f, 2f);
            put("Stall", -8.4f, 53.3f, 180f, 1f, 1.5f);
            put("StrawRack", 21.8f, 29.5f, 82f, 1f, 2.5f);
            put("StrawRack", 22.6f, 24.6f, 78f, 1f, 2.5f);
            put("StrawRack", -23f, 30.4f, 20f, 1f, 2.5f);
            put("RedMaple2", -1.8f, 50.5f, 70f, 1.1f, 2.5f);
            put("RedMaple1", 6.6f, 55.8f, 130f, 1.15f, 2.5f);
            put("RedMaple0", -39.5f, 38.5f, 10f, 1.1f, 2.5f);
            put("StoneLantern", -5.2f, 53.2f, 180f, 1f, 1.2f);
            for (int row = 0; row < 8; row++)
            for (int i = 0; i < 3; i++) put("Crops", 7f + i * 4f, 23.4f + row * 1.02f, 0f, 1f, 1f);

            void Fence(string panel, params Vector2[] line)
            {
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    int count = Mathf.Max(1, Mathf.RoundToInt((line[i + 1] - line[i]).magnitude / 2.62f));
                    for (int k = 0; k < count; k++)
                    {
                        Vector2 from = Vector2.Lerp(line[i], line[i + 1], k / (float)count), to = Vector2.Lerp(line[i], line[i + 1], (k + 1f) / count), middle = (from + to) * .5f;
                        Vector3 along = ground(to.x, to.y) - ground(from.x, from.y);
                        Transform t = put(panel, middle.x, middle.y, 0f, 1f, 1.2f).transform;
                        t.position = (ground(from.x, from.y) + ground(to.x, to.y)) * .5f;
                        t.rotation = Quaternion.LookRotation(Vector3.Cross(along, Vector3.up), Vector3.up) * Quaternion.identity;
                        t.rotation = Quaternion.FromToRotation(t.right, along.normalized) * t.rotation; // follows the slope
                        t.localScale = new Vector3(along.magnitude / 2.62f, 1f, 1f);
                    }
                }
            }
            Fence("BambooFence", new Vector2(3.4f, 41.5f), new Vector2(4.6f, 54f));
            Fence("BambooFence", new Vector2(25.6f, 41.5f), new Vector2(26.4f, 53f));
            Fence("BambooFence", new Vector2(-44f, 61f), new Vector2(-44f, 49.6f), new Vector2(-38.6f, 49f));
            Fence("BambooFence", new Vector2(-33.4f, 48.8f), new Vector2(-28.8f, 48.4f), new Vector2(-28.2f, 58f));
            Fence("BrushFence", new Vector2(3.6f, 33.4f), new Vector2(3.6f, 21.6f), new Vector2(18.6f, 21.6f));
            Fence("BrushFence", new Vector2(-37.6f, 41f), new Vector2(-39f, 30f), new Vector2(-26f, 27f));
            Fence("BrushFence", new Vector2(-10.4f, 33.2f), new Vector2(-11.6f, 38f));
        }
    }
}
