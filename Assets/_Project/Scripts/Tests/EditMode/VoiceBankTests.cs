using System;
using Kaos.Audio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Kayıtlı karakter sesleri (Aşama A3).</summary>
    public sealed class VoiceBankTests
    {
        [Test]
        public void Style_LongForFlightAndElimination_ShortForJump()
        {
            Assert.That(VoiceBank.Style(VoiceLine.Thrown).Length, Is.EqualTo(VoiceLength.Long));
            Assert.That(VoiceBank.Style(VoiceLine.Eliminated).Length, Is.EqualTo(VoiceLength.Long));
            Assert.That(VoiceBank.Style(VoiceLine.Jump).Length, Is.EqualTo(VoiceLength.Short));
            Assert.That(VoiceBank.Style(VoiceLine.Cheer).PitchBoost, Is.GreaterThan(1f));
        }

        [Test]
        public void Bank_EveryBodyAndLine_HasAClip()
        {
            var bank = AssetDatabase.LoadAssetAtPath<VoiceBank>("Assets/_Project/Resources/VoiceBank.asset");
            Assert.That(bank, Is.Not.Null);
            Assert.That(bank.Sets.Count, Is.EqualTo(4));
            foreach (VoiceLine line in Enum.GetValues(typeof(VoiceLine)))
            {
                for (int body = 0; body < 6; body++)
                {
                    (AudioClip clip, float pitch) = bank.Pick(body, line);
                    Assert.That(clip, Is.Not.Null, line + " " + body);
                    Assert.That(pitch, Is.InRange(0.8f, 1.6f));
                }
            }
        }
    }
}
