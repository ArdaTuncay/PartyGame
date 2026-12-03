using System.Collections.Generic;
using Kaos.Bots;
using Kaos.Player;
using Kaos.Player.Grab;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Kalabalık av botu (2026-12-04): seçtiği hedefe bağlı kalır, iki rakip arasında sağ-sol titremez.</summary>
    public sealed class CrowdBotTests
    {
        private const float Step = 1f / 64f;

        [Test]
        public void Hunter_BetweenTwoRivals_DoesNotFlipLeftRight()
        {
            BotDifficulty difficulty = BotDifficulty.Create(BotLevel.Hard);
            try
            {
                for (int seed = 1; seed <= 8; seed++)
                {
                    Vector2 self = Vector2.zero;
                    var rivals = new List<Vector2> { new Vector2(3f, 0f), new Vector2(-3f, 0f) };
                    var bot = new CrowdBot(seed, Step, 10f, true, difficulty, new Vector2(0.5f, 1f), 0f,
                        () => new BotSnapshot(self, CharacterAction.Normal, rivals, 10f));
                    var reversals = new List<int>();
                    Vector2 last = Vector2.zero;
                    for (int i = 0; i < 6 * 64; i++)
                    {
                        Vector2 move = bot.ReadFrame().Move;
                        self += Vector2.ClampMagnitude(move, 1f) * 5f * Step;
                        if (last.magnitude > 0.1f && move.magnitude > 0.1f && Vector2.Dot(last, move) < -0.3f * last.magnitude * move.magnitude)
                        {
                            reversals.Add(i);
                        }

                        if (move.magnitude > 0.1f)
                        {
                            last = move;
                        }
                    }

                    for (int i = 2; i < reversals.Count; i++)
                    {
                        Assert.That(reversals[i] - reversals[i - 2], Is.GreaterThan(64),
                            "tohum " + seed + ": 1 saniyede 3 kez ters yöne dönmemeli");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(difficulty);
            }
        }
    }
}
