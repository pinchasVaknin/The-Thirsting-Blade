using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// The toll gate on the high road: the wall across the way with the place where a tree has broken it, the rocks at both ends of it, and what the guards have about them. Everything is given as metres to the right of the road and ahead of the gate.
    /// The leaves, the bar and the guards themselves are put there by <see cref="TollGate"/>, for they move.
    /// </summary>
    internal static class TollPlace
    {
        /// <summary>Where the rocks go on from the ends of the wall to the edge of the land.</summary>
        private static readonly Vector2[] West = { At(-CedarRoad.WallEnds + .3f, 0f), At(-CedarRoad.WallEnds - 7f, 1.5f), new Vector2(-72f, 373f), new Vector2(-108f, 366f), new Vector2(-150f, 371f) },
            East = { At(CedarRoad.WallEnds - .3f, 0f), At(CedarRoad.WallEnds + 7f, 1.5f), new Vector2(38f, 432f), new Vector2(76f, 424f), new Vector2(112f, 433f), new Vector2(150f, 428f) };
        private const float High = 7.5f, Crest = 1.3f, Foot = 5.6f;

        private static Vector2 At(float right, float ahead) { (float x, float z) = CedarRoad.AtGate(right, ahead); return new Vector2(x, z); }

        /// <summary>How far the wall is.</summary>
        public static float ToWall(Vector2 p)
        {
            (float right, float ahead) = CedarRoad.FromGate(p.x, p.y);
            return new Vector2(Mathf.Max(0f, Mathf.Abs(right) - CedarRoad.WallEnds), ahead).magnitude;
        }

        public static float ToRocks(Vector2 p) => Mathf.Min(Trails.Distance(West, p), Trails.Distance(East, p));

        /// <summary>The land there: level along the wall, and too steep to climb where the rocks are.</summary>
        /// <param name="level">How high the gate stands.</param>
        public static float Land(Vector2 p, float h, float level)
        {
            h = Mathf.Lerp(level, h, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4f, 17f, ToWall(p))));
            float rocks = ToRocks(p);
            if (rocks > Foot) return h;
            float rough = .75f + .5f * Mathf.PerlinNoise(p.x * .13f + 40f, p.y * .13f + 8f);
            return h + High * rough * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Foot, Crest, rocks));
        }

        /// <summary>Nothing grows on the wall, before the broken place, or in the yard of the guards.</summary>
        public static bool IsOpen(Vector2 p, float margin)
        {
            (float right, float ahead) = CedarRoad.FromGate(p.x, p.y);
            if (Mathf.Abs(right) < 19f && ahead > -8f && ahead < 3f) return false; // the round of the younger one
            if (Mathf.Abs(right - CedarRoad.Breach) < 2.2f && Mathf.Abs(ahead) < 5f) return false;
            return ToWall(p) > 1.1f + margin * .5f && ToRocks(p) > (margin > 2f ? Foot : Crest);
        }

        /// <summary>Where the earth is trodden: no grass.</summary>
        public static IEnumerable<Vector3> Floors()
        {
            Vector3 Round(float right, float ahead, float far) { Vector2 at = At(right, ahead); return new Vector3(at.x, at.y, far); }
            yield return Round(0f, 0f, 3.2f);
            yield return Round(TollGate.Table.x, TollGate.Table.y, 2.2f);
            yield return Round(TollGate.Fire.x, TollGate.Fire.y, 2.0f);
            yield return Round(6.4f, -2.2f, 2.3f);
        }

        public static void Place(Func<float, bool> holds, Func<string, float, float, float, float, GameObject> put, Func<float, float, Vector3> ground)
        {
            float faces = CedarRoad.GateYaw + 180f; // the fronts look to those who come from the Vale
            void Set(string thing, float right, float ahead, float turned, float room)
            {
                Vector2 at = At(right, ahead);
                if (holds(at.y)) put(thing, at.x, at.y, faces + turned, room);
            }
            Set("TollGate", 0f, 0f, 0f, 2f);
            for (int side = -1; side <= 1; side += 2)
                for (float at = CedarRoad.WallBegins + CedarRoad.WallPiece * .5f; at < CedarRoad.WallEnds; at += CedarRoad.WallPiece)
                    Set(side > 0 && Mathf.Abs(at - CedarRoad.Breach) < .1f ? "TollBreach" : "TollWall", side * at, 0f, 0f, 1f);
            Set("TollHut", 6.4f, -2.2f, 0f, 2.4f);
            Set("TollTable", TollGate.Table.x, TollGate.Table.y, 0f, 1f);
            Set("CampFire", TollGate.Fire.x, TollGate.Fire.y, 25f, 1.5f);
            Set("WoodPile", 9.6f, -1.5f, 0f, 1.5f);
            Set("WoodFern1", CedarRoad.Breach - 2.6f, -1.6f, 40f, .8f);
            Set("Bush", CedarRoad.Breach + 2.9f, -2.2f, 10f, 1f);
            Set("Bush", CedarRoad.Breach - 4.6f, -3.4f, 200f, 1f);
            Set("WoodFern0", CedarRoad.Breach + 2.4f, 2.0f, 120f, .8f);
            Vector2 fire = At(TollGate.Fire.x, TollGate.Fire.y);
            if (holds(fire.y)) CampSite.Smoke(ground(fire.x, fire.y) + Vector3.up * .3f, null);
            // Rocks break out of the steep places, so that nobody wonders why there is no way up.
            foreach (Vector2[] line in new[] { West, East })
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    float long_ = Vector2.Distance(line[i], line[i + 1]);
                    for (float s = 1.5f; s < long_; s += 4.1f)
                    {
                        Vector2 way = (line[i + 1] - line[i]) / long_, on = line[i] + way * s;
                        float side = Mathf.PerlinNoise(on.x * .7f, on.y * .7f) > .5f ? 1f : -1f;
                        Vector2 at = on + new Vector2(way.y, -way.x) * side * 2.6f;
                        if (!holds(at.y) || Mathf.Abs(at.x) > 128f) continue;
                        GameObject rock = put("Rock" + (int)(s * 7f) % 3, at.x, at.y, s * 97f % 360f, 1.5f);
                        rock.transform.localScale = Vector3.one * (1.5f + .9f * Mathf.PerlinNoise(on.x * .31f, on.y * .31f));
                        rock.transform.position += Vector3.down * .5f;
                    }
                }
        }
    }
}
