using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>A place on the high road through the cedars, or beside it.</summary>
    public readonly struct RoadPlace
    {
        public readonly string Name;
        /// <summary>How far along the road, metres.</summary>
        public readonly float Along;
        /// <summary>Its middle, and how far round it the ground is level and open.</summary>
        public readonly float X, Z, Wide;

        public RoadPlace(string name, float along, float x, float z, float wide) => (Name, Along, X, Z, Wide) = (name, along, x, z, wide);
    }

    /// <summary>
    /// The high road of the second chapter, from the hills north of the Vale to the gate of the ruined fort (<see cref="FortPlan"/>): where it runs and what lies on it. The land, the map and the tools all read it here.
    /// The distances are real, because they are ridden: about five minutes at a run, half of that at a gallop.
    /// </summary>
    public static class CedarRoad
    {
        /// <summary>The land it crosses: x from -Half to Half, z from South to North, in so many pieces.</summary>
        public const float Half = 150f, South = 100f, Piece = 300f, North = South + Pieces * Piece;
        public const int Pieces = 5;

        // The first and the last only say where the road comes from and where it would go on to.
        private static readonly (float X, float Z)[] Bends =
        {
            (-30f, 92f), (-30f, 100f), (-26f, 140f), (0f, 190f), (38f, 235f), (60f, 290f), (40f, 345f), (-5f, 385f), (-45f, 430f), (-68f, 490f), (-50f, 550f), (-5f, 595f), (45f, 635f),
            (72f, 690f), (62f, 750f), (20f, 800f), (-30f, 845f), (-62f, 900f), (-58f, 960f), (-20f, 1010f), (28f, 1050f), (50f, 1100f), (34f, 1150f), (8f, 1196f), (-3f, 1244f), (FortPlan.Gate, 1290f), (FortPlan.Gate, FortPlan.South), (FortPlan.Gate, FortPlan.South + 10f)
        };
        private static readonly List<(float X, float Z)> Line = new List<(float, float)>();
        private static readonly List<float> Far = new List<float>();

        public static readonly RoadPlace TollGate, Camp, Village, Fort;
        public static readonly IReadOnlyList<RoadPlace> Places;
        /// <summary>Where somebody lives alone, or lived: away from the road, each in a stretch of its own.</summary>
        public static readonly RoadPlace Burner, Ruin, Hunter;
        public static readonly IReadOnlyList<RoadPlace> Lonely;
        /// <summary>Deep in the wood behind the hut of the hunter, neither seen nor heard from the road: only who follows his tracks (<see cref="HunterTracks"/>) finds him. Here he lies before the bear (<see cref="BearHunt"/>). And where wolves live (<see cref="WolfPack"/>).</summary>
        public static readonly RoadPlace Bear, Wolves;
        /// <summary>From the back of his hut to where the bear has him. No path: the prints of his sandals, from <see cref="BearFollows"/> of the way on those of the bear, at the end blood.</summary>
        public static readonly (float X, float Z)[] HunterTracks = { (86.5f, 1068.5f), (94f, 1077f), (101f, 1092f), (97f, 1111f), (102f, 1130f), (99f, 1147f), (104.5f, 1160f) };
        public const float BearFollows = .42f;
        /// <summary>Where on them something is noticed: at the hut, where they begin, where the bear joins.</summary>
        public static (float X, float Z) OnTracks(float part)
        {
            float left = 0f;
            for (int i = 1; i < HunterTracks.Length; i++) left += Apart(HunterTracks[i - 1], HunterTracks[i]);
            left *= Math.Max(0f, Math.Min(1f, part));
            for (int i = 1; i < HunterTracks.Length; i++)
            {
                float step = Apart(HunterTracks[i - 1], HunterTracks[i]);
                if (left <= step || i == HunterTracks.Length - 1)
                {
                    float t = Math.Min(1f, left / step);
                    return (HunterTracks[i - 1].X + (HunterTracks[i].X - HunterTracks[i - 1].X) * t, HunterTracks[i - 1].Z + (HunterTracks[i].Z - HunterTracks[i - 1].Z) * t);
                }
                left -= step;
            }
            return HunterTracks[0];
        }

        /// <summary>Where a cart lies on its back and blocks half of the road: <see cref="CartTrap"/>. No name for it on the map.</summary>
        public static readonly RoadPlace Overturned;
        /// <summary>A fallen trunk beside the road, where somebody mends a sandal: <see cref="Core.Mender"/>. No name for it on the map either.</summary>
        public static readonly RoadPlace Mender;

        static CedarRoad()
        {
            for (int i = 1; i + 2 < Bends.Length; i++)
            {
                (float X, float Z) a = Bends[i - 1], b = Bends[i], c = Bends[i + 1], d = Bends[i + 2];
                int n = Math.Max(1, (int)Math.Round(Apart(b, c)));
                for (int k = 0; k < n; k++) Line.Add((Curve(a.X, b.X, c.X, d.X, k / (float)n), Curve(a.Z, b.Z, c.Z, d.Z, k / (float)n)));
            }
            Line.Add(Bends[Bends.Length - 2]);
            Far.Add(0f);
            for (int i = 1; i < Line.Count; i++) Far.Add(Far[i - 1] + Apart(Line[i - 1], Line[i]));

            TollGate = On("TollGate", 350f, 0f, 0f, 13f);
            (float X, float Z) from = At(347f), to = At(353f);
            float step = Apart(from, to);
            GateAhead = ((to.X - from.X) / step, (to.Z - from.Z) / step);
            Camp = On("BanditCamp", 650f, 27f, -20f, 15f);
            (float X, float Z) road = At(650f);
            step = Apart((Camp.X, Camp.Z), road);
            CampAhead = ((road.X - Camp.X) / step, (road.Z - Camp.Z) / step);
            Village = On("ForestVillage", 950f, 0f, 0f, 37f);
            (from, to) = (At(946f), At(954f));
            step = Apart(from, to);
            VillageAhead = ((to.X - from.X) / step, (to.Z - from.Z) / step);
            SouthGate = VillageGateAt(-1);
            NorthGate = VillageGateAt(1);
            RoundVillage = WayRound();
            Fort = On("Fort", Length - 10f, 0f, 0f, 20f);
            Places = new[] { TollGate, Camp, Village, Fort };
            Burner = Beside("Burner", -8f, 232f, 10f);
            Ruin = Beside("Ruin", 30f, 740f, 8.5f);
            Hunter = Beside("Hunter", 78f, 1072f, 9f);
            Lonely = new[] { Burner, Ruin, Hunter };
            Bear = Beside("Bear", 106f, 1165f, 8f);
            Wolves = On("Wolves", 856f, 17f, 6f, 6f);
            Overturned = On("Overturned", 510f, 1.5f, -.7f, 11f);
            (float X, float Z) south = At(584f), north = At(592f), beside = At(588f);
            step = Apart(south, north);
            Mender = On("Mender", 588f, -(north.Z - south.Z) / step * 5f, (north.X - south.X) / step * 5f, 5.5f);
            // He looks across the road and a little to the south, where people come from.
            (float X, float Z) looks = (beside.X - (north.X - south.X) / step * 2f - Mender.X, beside.Z - (north.Z - south.Z) / step * 2f - Mender.Z);
            step = Apart((0f, 0f), looks);
            MenderAhead = (looks.X / step, looks.Z / step);
        }

        /// <summary>The fence of the village: half as wide and half as long as the land it holds, metres; and the two gates where the road goes through it. Yaw: away from the village.</summary>
        public const float FenceWide = 33f, FenceLong = 34f;
        public static readonly (float X, float Z, float Yaw) SouthGate, NorthGate;
        /// <summary>The way outside the fence, for whom they do not let in: from the road before the southern gate, on the right, to the road behind the northern one.</summary>
        public static readonly (float X, float Z)[] RoundVillage;

        /// <summary>1 on the fence, less within, more outside.</summary>
        public static float ToVillage(float x, float z)
        {
            float dx = x - Village.X, dz = z - Village.Z, right = (dx * VillageAhead.Z - dz * VillageAhead.X) / FenceWide, ahead = (dx * VillageAhead.X + dz * VillageAhead.Z) / FenceLong;
            return (float)Math.Sqrt(right * right + ahead * ahead);
        }

        private static (float, float, float) VillageGateAt(int way)
        {
            float along = Village.Along;
            while (ToVillage(At(along).X, At(along).Z) < 1f) along += way * .1f;
            (float X, float Z) at = At(along), from = At(along - way * 2f), to = At(along + way * 2f);
            return (at.X, at.Z, (float)(Math.Atan2(to.X - from.X, to.Z - from.Z) * 180.0 / Math.PI));
        }

        private static (float, float)[] WayRound()
        {
            (float X, float Z) Before((float X, float Z, float Yaw) gate, float far) => (gate.X + (float)Math.Sin(gate.Yaw * Math.PI / 180.0) * far, gate.Z + (float)Math.Cos(gate.Yaw * Math.PI / 180.0) * far);
            var way = new List<(float, float)> { Before(SouthGate, 11f) };
            for (int i = 0; i <= 6; i++)
            {
                double turn = (-62.0 + i * 124.0 / 6.0) * Math.PI / 180.0;
                way.Add(AtVillage((float)Math.Cos(turn) * (FenceWide + 7.5f), (float)Math.Sin(turn) * (FenceLong + 7.5f)));
            }
            way.Add(Before(NorthGate, 11f));
            return way.ToArray();
        }

        /// <summary>The little shrine beside the road, as the story calls it.</summary>
        public const string Shrine = "LittleShrine";

        /// <summary>The way of the road through the toll gate, and to the right of it; seen from the middle of the gate.</summary>
        private static readonly (float X, float Z) GateAhead;
        /// <summary>Metres to either side: so far the wall reaches, and there the rocks begin. In pieces of three metres; the broken one is on the right.</summary>
        public const float WallEnds = 38.1f, WallBegins = 2.1f, WallPiece = 3f, Breach = WallBegins + WallPiece * 8.5f;
        public static float GateYaw => (float)(Math.Atan2(GateAhead.X, GateAhead.Z) * 180.0 / Math.PI);

        /// <summary>A place at the toll gate: so many metres to the right of the road, and ahead of the gate; those who come from the Vale are at minus.</summary>
        public static (float X, float Z) AtGate(float right, float ahead) => (TollGate.X + GateAhead.Z * right + GateAhead.X * ahead, TollGate.Z - GateAhead.X * right + GateAhead.Z * ahead);

        /// <summary>The same the other way round.</summary>
        public static (float Right, float Ahead) FromGate(float x, float z)
        {
            float dx = x - TollGate.X, dz = z - TollGate.Z;
            return (dx * GateAhead.Z - dz * GateAhead.X, dx * GateAhead.X + dz * GateAhead.Z);
        }

        /// <summary>From the middle of the camp of the bandits to the road.</summary>
        private static readonly (float X, float Z) CampAhead;
        public static float CampYaw => (float)(Math.Atan2(CampAhead.X, CampAhead.Z) * 180.0 / Math.PI);

        /// <summary>A place in the camp of the bandits: metres to the right of its middle, and ahead of it, where the road is.</summary>
        public static (float X, float Z) AtCamp(float right, float ahead) => (Camp.X + CampAhead.Z * right + CampAhead.X * ahead, Camp.Z - CampAhead.X * right + CampAhead.Z * ahead);

        /// <summary>The same the other way round.</summary>
        public static (float Right, float Ahead) FromCamp(float x, float z)
        {
            float dx = x - Camp.X, dz = z - Camp.Z;
            return (dx * CampAhead.Z - dz * CampAhead.X, dx * CampAhead.X + dz * CampAhead.Z);
        }

        /// <summary>The way of the road through the middle of the village in the forest.</summary>
        private static readonly (float X, float Z) VillageAhead;
        public static float VillageYaw => (float)(Math.Atan2(VillageAhead.X, VillageAhead.Z) * 180.0 / Math.PI);

        /// <summary>A place in the village in the forest: metres to the right of the road, and ahead of its middle; those who come from the Vale are at minus.</summary>
        public static (float X, float Z) AtVillage(float right, float ahead) => (Village.X + VillageAhead.Z * right + VillageAhead.X * ahead, Village.Z - VillageAhead.X * right + VillageAhead.Z * ahead);

        /// <summary>From the trunk where he mends the sandal, the way he looks when he sits there.</summary>
        private static readonly (float X, float Z) MenderAhead;
        public static float MenderYaw => (float)(Math.Atan2(MenderAhead.X, MenderAhead.Z) * 180.0 / Math.PI);

        /// <summary>A place at that trunk: metres to its right and ahead of it, as he sees it who sits there.</summary>
        public static (float X, float Z) AtMender(float right, float ahead) => (Mender.X + MenderAhead.Z * right + MenderAhead.X * ahead, Mender.Z - MenderAhead.X * right + MenderAhead.Z * ahead);

        /// <summary>The same the other way round.</summary>
        public static (float Right, float Ahead) FromMender(float x, float z)
        {
            float dx = x - Mender.X, dz = z - Mender.Z;
            return (dx * MenderAhead.Z - dz * MenderAhead.X, dx * MenderAhead.X + dz * MenderAhead.Z);
        }

        public static float Length => Far[Far.Count - 1];

        private static RoadPlace On(string name, float along, float offX, float offZ, float wide)
        {
            (float x, float z) = At(along);
            return new RoadPlace(name, along, x + offX, z + offZ, wide);
        }

        private static RoadPlace Beside(string name, float x, float z, float wide)
        {
            Distance(x, z, out float along);
            return new RoadPlace(name, along, x, z, wide);
        }

        private static float Curve(float a, float b, float c, float d, float t) => .5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);

        private static float Apart((float X, float Z) a, (float X, float Z) b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

        /// <summary>So many metres along the road.</summary>
        public static (float X, float Z) At(float along)
        {
            along = Math.Max(0f, Math.Min(Length, along));
            int i = Far.BinarySearch(along);
            if (i < 0) i = ~i;
            if (i == 0) return Line[0];
            float t = (along - Far[i - 1]) / (Far[i] - Far[i - 1]);
            return (Line[i - 1].X + (Line[i].X - Line[i - 1].X) * t, Line[i - 1].Z + (Line[i].Z - Line[i - 1].Z) * t);
        }

        /// <summary>How far a point is from the middle of the road, metres.</summary>
        /// <param name="along">How far along the road the nearest point of it is.</param>
        public static float Distance(float x, float z, out float along)
        {
            // The road always goes on to the north, so only what is not further north or south than the best yet can be nearer.
            int low = 0, high = Line.Count - 1;
            while (low < high) { int middle = (low + high) / 2; if (Line[middle].Z < z) low = middle + 1; else high = middle; }
            float best = float.MaxValue;
            along = 0f;
            for (int i = low; i < Line.Count && (i == low || Line[i - 1].Z - z < best); i++) Nearer(i, x, z, ref best, ref along);
            for (int i = low - 1; i >= 0 && z - Line[i].Z < best; i--) Nearer(i, x, z, ref best, ref along);
            return best;
        }

        public static float Distance(float x, float z) => Distance(x, z, out _);

        /// <summary>The stretch that ends at this point.</summary>
        private static void Nearer(int i, float x, float z, ref float best, ref float along)
        {
            (float X, float Z) a = Line[Math.Max(0, i - 1)], b = Line[i];
            float dx = b.X - a.X, dz = b.Z - a.Z, long_ = dx * dx + dz * dz, t = long_ <= 0f ? 0f : Math.Max(0f, Math.Min(1f, ((x - a.X) * dx + (z - a.Z) * dz) / long_));
            float far = Apart((x, z), (a.X + dx * t, a.Z + dz * t));
            if (far >= best) return;
            best = far;
            along = i == 0 ? 0f : Far[i - 1] + (Far[i] - Far[i - 1]) * t;
        }
    }
}
