using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class CedarRoadTests
    {
        [Test]
        public void ThePlaces_LieAsFarApartAsPlanned()
        {
            Assert.That(CedarRoad.TollGate.Along, Is.EqualTo(350f));
            Assert.That(CedarRoad.Camp.Along - CedarRoad.TollGate.Along, Is.EqualTo(300f));
            Assert.That(CedarRoad.Village.Along - CedarRoad.Camp.Along, Is.EqualTo(300f));
            Assert.That(CedarRoad.Fort.Along - CedarRoad.Village.Along, Is.InRange(440f, 500f)); // it is a large place and needs land of its own
            Assert.That(CedarRoad.Length, Is.InRange(1400f, 1460f));
        }

        [Test]
        public void TheRoad_CanBeRiddenAtAGallop_AndStaysInItsLand()
        {
            const float step = 5f, tightest = 24f; // a horse leans into a bend of 18 m at 9 m/s, no more
            for (float s = step; s < CedarRoad.Length - step; s += 1f)
            {
                (float ax, float az) = CedarRoad.At(s - step);
                (float bx, float bz) = CedarRoad.At(s);
                (float cx, float cz) = CedarRoad.At(s + step);
                double turn = Math.Abs(Math.IEEERemainder(Math.Atan2(cx - bx, cz - bz) - Math.Atan2(bx - ax, bz - az), 2 * Math.PI));
                Assert.That(step / Math.Max(1e-6, turn), Is.GreaterThan(tightest), $"the bend at {s} m");
                Assert.That(Math.Abs(bx), Is.LessThan(100f), "the hills begin there");
            }
        }

        [Test]
        public void WhoLivesAlone_LivesAwayFromTheRoad_AndFarFromEverybodyElse()
        {
            foreach (RoadPlace one in CedarRoad.Lonely)
            {
                Assert.That(CedarRoad.Distance(one.X, one.Z), Is.InRange(25f, 45f), one.Name + ": seen from the road, not on it");
                foreach (RoadPlace other in CedarRoad.Places) Assert.That(Math.Abs(other.Along - one.Along), Is.GreaterThan(100f), $"{one.Name} and {other.Name}");
                foreach (RoadPlace other in CedarRoad.Lonely) if (one.Name != other.Name) Assert.That(Math.Abs(other.Along - one.Along), Is.GreaterThan(250f), $"{one.Name} and {other.Name}");
            }
        }

        [Test]
        public void WhatTheBurnerSays_CanBeSpoken()
        {
            Assert.That(CedarWords.Remark(CedarWords.Burner), Is.Not.Empty);
            Assert.That(CedarWords.Talk(CedarWords.Burner), Is.Not.Null);
            Assert.That(CedarWords.Talk("Ume"), Is.Null);
        }

        [Test]
        public void HowFarAPointIsFromTheRoad_IsFoundEverywhere()
        {
            var random = new Random(4);
            for (int i = 0; i < 300; i++)
            {
                float x = (float)(random.NextDouble() * 300 - 150), z = (float)(random.NextDouble() * 1400 + 100), plain = float.MaxValue;
                for (float s = 0f; s < CedarRoad.Length + .5f; s += .5f)
                {
                    (float px, float pz) = CedarRoad.At(s);
                    plain = Math.Min(plain, (float)Math.Sqrt((x - px) * (x - px) + (z - pz) * (z - pz)));
                }
                float found = CedarRoad.Distance(x, z, out float along);
                Assert.That(found, Is.EqualTo(plain).Within(.1f));
                (float nx, float nz) = CedarRoad.At(along);
                Assert.That(Math.Sqrt((x - nx) * (x - nx) + (z - nz) * (z - nz)), Is.EqualTo(found).Within(.05f));
            }
        }
    }
}
