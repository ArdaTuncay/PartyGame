using System;
using System.Linq;
using Kaos.Audio;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Sentezlenmiş karakter sesleri (Aşama A3).</summary>
    public sealed class CartoonVoiceTests
    {
        [Test]
        public void Render_IsAudible_NotClipping_RightLength()
        {
            float[] data = CartoonVoice.Render(300f, new[] { (0.1f, 1f, 1.2f, 0, 0.05f), (0.2f, 1.2f, 1f, 2, 0f) });
            Assert.That(data.Length, Is.EqualTo((int)(0.1f * CartoonVoice.SampleRate) + (int)(0.05f * CartoonVoice.SampleRate) + (int)(0.2f * CartoonVoice.SampleRate)));
            float peak = data.Max(Mathf.Abs);
            Assert.That(peak, Is.InRange(0.5f, 0.86f), "Duyulur ama taşmaz");
            Assert.That(data.Any(float.IsNaN), Is.False);
        }

        [Test]
        public void EveryLine_ForEveryBody_MakesAClip_AndPitchesDiffer()
        {
            foreach (VoiceLine line in Enum.GetValues(typeof(VoiceLine)))
            {
                for (int body = 0; body < 6; body++)
                {
                    AudioClip clip = CartoonVoice.Get(body, line);
                    Assert.That(clip, Is.Not.Null);
                    Assert.That(clip.length, Is.InRange(0.05f, 1.2f), line + " " + body);
                }
            }

            Assert.That(CartoonVoice.BasePitch(3), Is.LessThan(CartoonVoice.BasePitch(2)), "Barbar hırsızdan kalın");
        }
    }
}
