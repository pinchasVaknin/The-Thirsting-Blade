using System;
using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class FortPlanTests
    {
        [Test]
        public void TheWayToTheHall_CanBeRidden()
        {
            float before = FortPlan.Height(FortPlan.Way[0].Right, FortPlan.Way[0].Ahead, 0f);
            for (int i = 0; i + 1 < FortPlan.Way.Length; i++)
            {
                (float ax, float az) = FortPlan.Way[i];
                (float bx, float bz) = FortPlan.Way[i + 1];
                float far = (float)Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
                for (float s = .25f; s <= far; s += .25f)
                {
                    float x = ax + (bx - ax) * s / far, z = az + (bz - az) * s / far, here = FortPlan.Height(x, z, 0f);
                    Assert.That(Math.Abs(here - before) / .25f, Is.LessThan(.3f), $"at {x:0.0}, {z:0.0}");
                    before = here;
                }
            }
            Assert.That(before, Is.EqualTo(FortPlan.Upper.High).Within(.01f));
        }

        [Test]
        public void EveryEdge_IsHeldByStone()
        {
            FortPiece[] stone = FortPlan.Walls().Where(p => p.Model == "FortStone" || p.Model == "FortCorner").ToArray();
            foreach (FortPlan.Yard yard in new[] { FortPlan.Lower, FortPlan.Middle, FortPlan.Upper })
            {
                bool Held(float x, float z) => stone.Any(p => Math.Abs(p.High - yard.High - FortPlan.Brim) < .01f && Math.Max(Math.Abs(p.Right - x), Math.Abs(p.Ahead - z)) <= (p.Model == "FortCorner" ? FortPlan.Long : FortPlan.Long * .5f) + .01f);
                for (float x = yard.Left; x <= yard.Right; x += 1f)
                {
                    bool way = yard.High > 0f ? x > yard.RampLeft && x < yard.RampRight : Math.Abs(x - FortPlan.Gate) < FortPlan.Long;
                    if (!way) Assert.That(Held(x, yard.Front), $"front {x}");
                    Assert.That(Held(x, yard.Back), $"back {x}");
                }
                for (float z = yard.Front; z <= yard.Back; z += 1f) Assert.That(Held(yard.Left, z) && Held(yard.Right, z), $"side {z}");
            }
        }

        [Test]
        public void TheEarth_IsNeverHigherThanTheStoneBeforeIt()
        {
            foreach (FortPiece p in FortPlan.Walls().Where(p => p.Model == "FortStone"))
            {
                double yaw = p.Yaw * Math.PI / 180.0;
                float x = (float)Math.Sin(yaw), z = (float)Math.Cos(yaw);
                Assert.That(FortPlan.Height(p.Right + x * 2f, p.Ahead + z * 2f, 0f), Is.LessThan(p.High), $"before {p.Right}, {p.Ahead}");
                Assert.That(FortPlan.Height(p.Right - x * 3f, p.Ahead - z * 3f, 0f), Is.EqualTo(p.High - FortPlan.Brim).Within(.01f), $"behind {p.Right}, {p.Ahead}");
            }
        }

        [Test]
        public void ItIsAVeryLargePlace() => Assert.That((FortPlan.Lower.Right - FortPlan.Lower.Left) * (FortPlan.Lower.Back - FortPlan.Lower.Front), Is.GreaterThan(35000f));
    }
}
