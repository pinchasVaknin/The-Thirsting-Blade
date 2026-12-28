using System;
using System.IO;
using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class ShardsTests
    {
        private static readonly Shards Blade = new Shards(new[] { 0f, .3f, .5f, .9f });

        [Test]
        public void FullLife_IsAWholeBlade_AndDeathLeavesNothing()
        {
            Assert.That(Blade.Held(1f), Is.EqualTo(4));
            Assert.That(Blade.Held(.0001f), Is.EqualTo(1), "whoever lives has one left");
            Assert.That(Blade.Held(0f), Is.Zero);
        }

        [Test]
        public void APieceFalls_OnlyWhenAllOfItsLifeIsGone()
        {
            Assert.That(Blade.Held(.91f), Is.EqualTo(4));
            Assert.That(Blade.Held(.9f), Is.EqualTo(3));
            Assert.That(Blade.Held(.51f), Is.EqualTo(3));
            Assert.That(Blade.Held(.2f), Is.EqualTo(1), "a deep wound takes several at once");
        }

        [Test]
        public void PiecesOutOfOrder_AreRefused()
        {
            Assert.Throws<ArgumentException>(() => new Shards(new[] { .1f, .3f }));
            Assert.Throws<ArgumentException>(() => new Shards(new[] { 0f, .5f, .3f }));
        }

        [Test]
        public void TheBladeOfTheGame_IsUneven_ButEveryRealWoundIsSeen()
        {
            float[] left = File.ReadAllLines("Assets/Game/Art/Textures/life_shards.txt").Select(line => int.Parse(line.Split(' ')[4]) / 1000f).ToArray();
            Assert.That(new Shards(left).Count, Is.InRange(20, 41));
            float[] parts = left.Select((from, i) => (i + 1 < left.Length ? left[i + 1] : 1f) - from).ToArray();
            Assert.That(parts.Max(), Is.LessThan(.1f));
            Assert.That(parts.Max(), Is.GreaterThan(parts.Min() * 4f), "no two alike");
        }
    }
}
