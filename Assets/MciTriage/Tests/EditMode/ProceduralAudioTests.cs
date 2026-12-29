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

        [Test]
        public void Loops_HaveNoJumpAtTheSeam()
        {
            foreach (var d in new[] { ProceduralAudio.TunnelAmbience(), ProceduralAudio.Siren() })
            {
                float seam = Mathf.Abs(d[0] - d[d.Length - 1]);
                float typicalStep = Enumerable.Range(1, d.Length - 1).Average(i => Mathf.Abs(d[i] - d[i - 1]));
                Assert.Less(seam, typicalStep * 8f + 0.02f, "loop seam would click");
                Assert.LessOrEqual(Peak(d), 1f);
            }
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
