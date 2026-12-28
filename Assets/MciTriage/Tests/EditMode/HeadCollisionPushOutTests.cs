using MciTriage.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MciTriage.Tests
{
    public class HeadCollisionPushOutTests
    {
        private GameObject _go;
        private BoxCollider _box;

        [SetUp]
        public void SetUp()
        {
            // A 4 m long, 2 m wide, 1.5 m high "car", built like the real one: tiny local box, large scale, turned.
            _go = new GameObject("Car");
            _go.transform.SetPositionAndRotation(new Vector3(10f, 0f, 5f), Quaternion.Euler(0f, 90f, 0f));
            _go.transform.localScale = Vector3.one * 100f;
            _box = _go.AddComponent<BoxCollider>();
            _box.center = new Vector3(0f, 0.0075f, 0f);
            _box.size = new Vector3(0.02f, 0.015f, 0.04f);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        [Test]
        public void HeadFarAway_IsNotPushed()
        {
            Assert.IsFalse(HeadCollision.PushOut(_box, new Vector3(0f, 1.6f, 0f), 0.3f, 0.25f, out _));
        }

        [Test]
        public void EyesAboveTheRoof_StillCollide()
        {
            // The car is 1.5 m high, the eyes are at 1.7 m: the body below still runs into it.
            Assert.IsTrue(HeadCollision.PushOut(_box, new Vector3(10f, 1.7f, 5f), 0.3f, 0.25f, out _));
        }

        [Test]
        public void LowObstacleBelowStepHeight_IsIgnored()
        {
            _go.transform.localScale = new Vector3(100f, 10f, 100f); // now only 0.15 m high
            Assert.IsFalse(HeadCollision.PushOut(_box, new Vector3(10f, 1.7f, 5f), 0.3f, 0.25f, out _));
        }

        [Test]
        public void HeadInside_IsPushedOutSidewaysTheShortWay()
        {
            // Turned by 90°: the car's 2 m width lies along world z, its 4 m length along world x.
            var head = new Vector3(10.5f, 1.0f, 5.4f);
            Assert.IsTrue(HeadCollision.PushOut(_box, head, 0.3f, 0.25f, out var push));
            Assert.AreEqual(0f, push.y, 1e-5f);
            Assert.AreEqual(0f, push.x, 1e-3f, "should leave through the near long side, not the far end");
            Assert.AreEqual(0.85f, push.z, 1e-3f); // 1.0 half width + 0.25 clearance - 0.4 offset
            Assert.IsFalse(HeadCollision.PushOut(_box, head + push * 1.001f, 0.3f, 0.25f, out _), "pushed head is free");
        }

        [Test]
        public void HeadJustOutsideButWithinClearance_IsPushedToClearance()
        {
            var head = new Vector3(10f, 1.0f, 5f - 1.1f); // 0.1 m outside the side, clearance is 0.25 m
            Assert.IsTrue(HeadCollision.PushOut(_box, head, 0.3f, 0.25f, out var push));
            Assert.AreEqual(-0.15f, push.z, 1e-3f);
        }
    }
}
