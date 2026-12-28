using System.Linq;
using MciTriage.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MciTriage.Tests
{
    public class ProceduralAudioTests
    {
        const int Sr = ProceduralAudio.SampleRate;

        static float Peak(float[] d) => d.Max(Mathf.Abs);

        [TestCase(12)]
        [TestCase(24)]
        [TestCase(36)]
        public void BreathCycle_LastsOneBreathAtTheGivenRate(int rate)
        {
            var d = ProceduralAudio.BreathCycle(rate, false);
            Assert.AreEqual(60f / rate, (float)d.Length / Sr, 0.001f);
            Assert.LessOrEqual(Peak(d), 1f);
            Assert.Greater(Peak(d), 0.5f);
        }

        [Test]
        public void BreathCycle_IsSilentAtLoopPoint_SoItLoopsWithoutClick()
        {
            var d = ProceduralAudio.BreathCycle(30, true);
            Assert.Less(Mathf.Abs(d[0]), 0.01f);
            Assert.Less(Mathf.Abs(d[d.Length - 1]), 0.01f);
        }

        [Test]
        public void BreathCycle_NotBreathing_IsEmpty()
        {
            Assert.AreEqual(0, ProceduralAudio.BreathCycle(0, false).Length);
        }

        [Test]
        public void BreathCycle_IsDeterministic()
        {
            CollectionAssert.AreEqual(ProceduralAudio.BreathCycle(20, false), ProceduralAudio.BreathCycle(20, false));
        }

        [Test]
        public void Loops_HaveNoJumpAtTheSeam()
        {
            foreach (var d in new[] { ProceduralAudio.TunnelAmbience(), ProceduralAudio.Hiss(), ProceduralAudio.Siren() })
            {
                float seam = Mathf.Abs(d[0] - d[d.Length - 1]);
                float typicalStep = Enumerable.Range(1, d.Length - 1).Average(i => Mathf.Abs(d[i] - d[i - 1]));
                Assert.Less(seam, typicalStep * 8f + 0.02f, "loop seam would click");
                Assert.LessOrEqual(Peak(d), 1f);
            }
        }

        [Test]
        public void SirenEnvelope_ApproachesHoldsAndLeaves()
        {
            Assert.AreEqual(0f, ProceduralAudio.SirenEnvelope(0));
            Assert.AreEqual(0f, ProceduralAudio.SirenEnvelope(19));
            Assert.AreEqual(0.5f, ProceduralAudio.SirenEnvelope(35), 0.01f);
            Assert.AreEqual(1f, ProceduralAudio.SirenEnvelope(60));
            Assert.AreEqual(0f, ProceduralAudio.SirenEnvelope(100));
            Assert.AreEqual(1f, ProceduralAudio.SirenEnvelope(60 + 150), "repeats every 150 s");
        }

        [Test]
        public void UiTones_AreShortAndNotClipped()
        {
            foreach (var d in new[] { ProceduralAudio.Click(), ProceduralAudio.TagAttached(),
                                      ProceduralAudio.ScenarioStart(), ProceduralAudio.ScenarioEnd() })
            {
                Assert.Greater(d.Length, 0);
                Assert.Less((float)d.Length / Sr, 1f);
                Assert.LessOrEqual(Peak(d), 1f);
            }
        }
    }
}
