using Kaos.Match;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>C2 Twitch izleyici oylaması.</summary>
    public sealed class ChaosVoteTests
    {
        [Test]
        public void Votes_LastVotePerViewerCounts_WinnerIsMostVoted()
        {
            var vote = new ChaosVote();
            Assert.That(vote.Winner(), Is.Null);
            Assert.That(vote.Submit("ali", "!2"), Is.True);
            Assert.That(vote.Submit("veli", "!2 hızlı olsun"), Is.True);
            Assert.That(vote.Submit("ayse", "!4"), Is.True);
            Assert.That(vote.Submit("ALI", "!4"), Is.True, "Aynı kişi (büyük/küçük harf fark etmez) oyunu değiştirir");
            Assert.That(vote.Tally(), Is.EqualTo(new[] { 0, 1, 0, 2 }));
            Assert.That(vote.Winner(), Is.EqualTo(RoundModifier.DoublePoints));
        }

        [Test]
        public void InvalidMessages_AreIgnored()
        {
            var vote = new ChaosVote();
            Assert.That(vote.Submit("a", "merhaba"), Is.False);
            Assert.That(vote.Submit("a", "!9"), Is.False);
            Assert.That(vote.Submit("a", "!"), Is.False);
            Assert.That(vote.Submit("a", "!abc"), Is.False);
            Assert.That(vote.VoterCount, Is.Zero);
        }

        [Test]
        public void TakeWinner_ResetsVotes()
        {
            var vote = new ChaosVote();
            vote.Submit("a", "!3");
            Assert.That(vote.TakeWinner(), Is.EqualTo(RoundModifier.Slow));
            Assert.That(vote.TakeWinner(), Is.Null);
        }

        [Test]
        public void ParsePrivMsg_ExtractsUserAndText()
        {
            Assert.That(ChaosVote.TryParsePrivMsg(":kaosfan!kaosfan@kaosfan.tmi.twitch.tv PRIVMSG #hurly :!1 lütfen", out string user, out string text), Is.True);
            Assert.That(user, Is.EqualTo("kaosfan"));
            Assert.That(text, Is.EqualTo("!1 lütfen"));
            Assert.That(ChaosVote.TryParsePrivMsg("PING :tmi.twitch.tv", out _, out _), Is.False);
            Assert.That(ChaosVote.TryParsePrivMsg(":tmi.twitch.tv 001 justinfan1 :Welcome", out _, out _), Is.False);
        }

        [Test]
        public void NormalizeChannel_AcceptsNamesAndLinks()
        {
            Assert.That(ChaosVote.NormalizeChannel("HurlyBurly"), Is.EqualTo("#hurlyburly"));
            Assert.That(ChaosVote.NormalizeChannel("#kaos_tv"), Is.EqualTo("#kaos_tv"));
            Assert.That(ChaosVote.NormalizeChannel("https://www.twitch.tv/Kanal123"), Is.EqualTo("#kanal123"));
            Assert.That(ChaosVote.NormalizeChannel("a b"), Is.Null);
            Assert.That(ChaosVote.NormalizeChannel(""), Is.Null);
        }

        [Test]
        public void MatchFlow_UsesVotedModifierWhenChaosRulesOn()
        {
            MatchFlowSettings settings = ScriptableObject.CreateInstance<MatchFlowSettings>();
            try
            {
                var flow = new MatchFlow(settings, 3, 1) { ChaosRulesEnabled = true, ModifierOverride = () => RoundModifier.Slow };
                flow.StartMatch(new[] { 1, 2 }, 5);
                Assert.That(flow.CurrentModifier, Is.EqualTo(RoundModifier.Slow));

                var off = new MatchFlow(settings, 3, 1) { ChaosRulesEnabled = false, ModifierOverride = () => RoundModifier.Slow };
                off.StartMatch(new[] { 1, 2 }, 5);
                Assert.That(off.CurrentModifier, Is.EqualTo(RoundModifier.None), "Kaos Kuralları kapalıysa oy da uygulanmaz");
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }
    }
}
