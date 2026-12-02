using System;
using System.Linq;
using Kaos.Audio;
using Kaos.Match;
using NUnit.Framework;
using UnityEditor;

namespace Kaos.Tests.EditMode
{
    /// <summary>Ses kurallarını ve ses kütüphanesi dosyasını denetler (F11.6).</summary>
    public sealed class AudioTests
    {
        [Test]
        public void Music_FollowsContextAndState()
        {
            Assert.That(AudioRules.MusicFor(AudioContext.MainMenu, MatchState.Playing, 3), Is.EqualTo(MusicId.Menu));
            Assert.That(AudioRules.MusicFor(AudioContext.Training, MatchState.Playing, 3), Is.EqualTo(MusicId.Lobby));
            Assert.That(AudioRules.MusicFor(AudioContext.Match, MatchState.Lobby, 3), Is.EqualTo(MusicId.Lobby));
            Assert.That(AudioRules.MusicFor(AudioContext.Match, MatchState.Final, 3), Is.EqualTo(MusicId.Lobby));
            Assert.That(AudioRules.MusicFor(AudioContext.Match, MatchState.Board, 3), Is.EqualTo(MusicId.Board));

            MusicId a = AudioRules.MusicFor(AudioContext.Match, MatchState.Playing, 0);
            MusicId b = AudioRules.MusicFor(AudioContext.Match, MatchState.Countdown, 1);
            Assert.That(AudioRules.GameTracks, Does.Contain(a));
            Assert.That(a, Is.Not.EqualTo(b), "Arka arkaya iki oyun farklı parça çalar");
            Assert.That(AudioRules.MusicFor(AudioContext.Match, MatchState.Intro, 0), Is.EqualTo(a), "Tanıtımdan oyuna parça değişmez");
            Assert.That(AudioRules.MusicFor(AudioContext.Match, MatchState.Playing, -1), Is.EqualTo(AudioRules.GameTracks[0]));
        }

        [Test]
        public void Volume_CooldownAndFalloff()
        {
            Assert.That(AudioRules.Volume(0.8f, 0.5f), Is.EqualTo(0.4f).Within(1e-5));
            Assert.That(AudioRules.Volume(2f, 1f), Is.EqualTo(1f));
            Assert.That(AudioRules.CooldownOver(1.0f, 0.96f, 0.05f), Is.False);
            Assert.That(AudioRules.CooldownOver(1.0f, 0.9f, 0.05f), Is.True);
            Assert.That(AudioRules.DistanceFalloff(5f, 24f, 48f), Is.EqualTo(1f));
            Assert.That(AudioRules.DistanceFalloff(36f, 24f, 48f), Is.InRange(0.2f, 0.3f));
            Assert.That(AudioRules.DistanceFalloff(60f, 24f, 48f), Is.EqualTo(0f));
        }

        [Test]
        public void Library_HasEveryUsedSoundAndTrack()
        {
            var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>("Assets/_Project/Resources/SoundLibrary.asset");
            Assert.That(library, Is.Not.Null);
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)).Cast<SoundId>())
            {
                SoundEntry entry = library.Find(id);
                Assert.That(entry, Is.Not.Null, id.ToString());
                Assert.That(entry.clips, Is.Not.Empty, id.ToString());
                Assert.That(entry.clips.All(c => c != null), Is.True, id.ToString());
            }

            foreach (MusicId id in Enum.GetValues(typeof(MusicId)).Cast<MusicId>().Where(i => i != MusicId.None))
            {
                Assert.That(library.Find(id)?.clip, Is.Not.Null, id.ToString());
            }
        }
    }
}
