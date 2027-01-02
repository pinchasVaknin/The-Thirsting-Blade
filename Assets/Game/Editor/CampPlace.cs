using System;
using System.Collections.Generic;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>What stands in the camp of the bandits: a fire, three places to sleep, the rice out of the Vale, the watch post and the chest with the arrows. Metres to the right of the middle and ahead of it, where the road is. The men are put there by <see cref="BanditCamp"/>.</summary>
    internal static class CampPlace
    {
        // Prefab, right, ahead, how far it is turned from looking to the road, room round it.
        private static readonly (string Thing, float Right, float Ahead, float Turned, float Room)[] Things =
        {
            ("CampFire", BanditCamp.Fire.x, BanditCamp.Fire.y, 200f, 2f), ("WatchPost", BanditCamp.Post.x, BanditCamp.Post.y, 0f, 3f), ("StolenRice", BanditCamp.Rice.x, BanditCamp.Rice.y, 72f, 2.4f),
            ("StolenGoods", -7.3f, 3.6f, 62f, 1.6f), ("CampBed", -5.6f, -7.4f, 38f, 2f), ("BrushShelter", .4f, -9.4f, -4f, 2.6f), ("CampBed", 6.8f, -7.2f, -42f, 2f), ("WoodPile", -9.6f, -3.6f, 75f, 1.8f),
            ("Bush", 11.6f, 6.8f, 20f, 1f), ("WoodFern0", 10.6f, 2.6f, 90f, .8f), ("WoodFern1", 6.2f, 7.6f, 200f, .8f), ("WoodFern1", -10.4f, 4.6f, 10f, .8f), ("Bush", -3.9f, -11.2f, 130f, 1f), ("WoodFern0", 3.9f, -11.0f, 250f, .8f)
        };

        private static Vector2 At(float right, float ahead) { (float x, float z) = CedarRoad.AtCamp(right, ahead); return new Vector2(x, z); }

        /// <summary>Where the earth is trodden: no grass.</summary>
        public static IEnumerable<Vector3> Floors()
        {
            Vector3 Round(float right, float ahead, float far) { Vector2 at = At(right, ahead); return new Vector3(at.x, at.y, far); }
            yield return Round(0f, 0f, 3.6f);
            yield return Round(BanditCamp.Post.x, BanditCamp.Post.y - .8f, 2.6f);
            yield return Round(BanditCamp.Rice.x, BanditCamp.Rice.y, 1.7f);
            yield return Round(-5.6f, -7.4f, 1.5f);
            yield return Round(.4f, -9.4f, 1.9f);
            yield return Round(6.8f, -7.2f, 1.5f);
        }

        public static void Place(Func<float, bool> holds, Func<string, float, float, float, float, GameObject> put, Func<float, float, Vector3> ground)
        {
            if (!holds(CedarRoad.Camp.Z)) return;
            foreach ((string thing, float right, float ahead, float turned, float room) in Things)
            {
                Vector2 at = At(right, ahead);
                put(thing, at.x, at.y, CedarRoad.CampYaw + turned, room);
            }
            Vector2 fire = At(BanditCamp.Fire.x, BanditCamp.Fire.y), chest = At(BanditCamp.Chest.x, BanditCamp.Chest.y);
            CampSite.Smoke(ground(fire.x, fire.y) + Vector3.up * .3f, null);
            // At the foot of the watch post, between two of its trunks and clear of them; it opens to the camp.
            var box = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/ArrowCoffer.prefab"));
            box.transform.SetPositionAndRotation(ground(chest.x, chest.y), Quaternion.Euler(0f, CedarRoad.CampYaw - 90f, 0f));
        }
    }
}
