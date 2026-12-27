using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class ResourcePoolTests
    {
        [Test]
        public void Drain_BeyondCurrent_StopsAtZero()
        {
            var pool = new ResourcePool(50f);
            pool.Drain(80f);
            Assert.That(pool.Current, Is.Zero);
            Assert.That(pool.IsEmpty);
        }

        [Test]
        public void Tick_BeforeDelay_DoesNotRegenerate()
        {
            var pool = new ResourcePool(100f, 10f, 1f);
            pool.Drain(50f);
            pool.Tick(.5f);
            Assert.That(pool.Current, Is.EqualTo(50f));
            pool.Tick(1f);
            Assert.That(pool.Current, Is.EqualTo(60f).Within(.001f));
        }

        [Test]
        public void Restore_BeyondMax_StopsAtMax()
        {
            var pool = new ResourcePool(100f);
            pool.Restore(20f);
            Assert.That(pool.Current, Is.EqualTo(100f));
        }
    }
}
