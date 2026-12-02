using System;
using Kaos.Network;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Oda kodunun her zaman 6 rakam olduğunu ve oyuncunun yazdığı kodun doğru denetlendiğini sınar.
    /// </summary>
    public sealed class RoomCodeTests
    {
        /// <summary>Her zaman aynı sayıyı veren sahte rastgele sayı üreticisi.</summary>
        private sealed class FixedRandom : Random
        {
            private readonly int _value;
            public FixedRandom(int value) => _value = value;
            public override int Next(int minValue, int maxValue) => _value;
        }

        [Test]
        public void Generate_AlwaysGivesSixDigits()
        {
            for (int seed = 0; seed < 1000; seed++)
            {
                string code = RoomCode.Generate(new Random(seed));

                Assert.That(code, Has.Length.EqualTo(RoomCode.Length), $"tohum {seed}");
                Assert.That(code, Does.Match("^[0-9]{6}$"), $"tohum {seed}");
            }
        }

        [Test]
        public void Generate_KeepsLeadingZeros()
        {
            Assert.That(RoomCode.Generate(new FixedRandom(42)), Is.EqualTo("000042"));
        }

        [Test]
        public void Generate_WithoutRandom_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => RoomCode.Generate(null));
        }

        [TestCase("123456", "123456")]
        [TestCase("000042", "000042")]
        [TestCase(" 123456 ", "123456")]
        [TestCase("123 456", "123456")]
        [TestCase("12\t34 56", "123456")]
        public void TryNormalize_AcceptsSixDigits_IgnoringSpaces(string input, string expected)
        {
            Assert.That(RoomCode.TryNormalize(input, out string code), Is.True);
            Assert.That(code, Is.EqualTo(expected));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("12345")]
        [TestCase("1234567")]
        [TestCase("12a456")]
        [TestCase("123-456")]
        [TestCase("١٢٣٤٥٦")] // Arapça-Hint rakamları: yalnızca 0-9 kabul edilir
        public void TryNormalize_RejectsInvalidCodes(string input)
        {
            Assert.That(RoomCode.TryNormalize(input, out string code), Is.False);
            Assert.That(code, Is.Null);
        }

        [TestCase("Hurly Burly'de bana katıl! Oda kodu: 042917", "042917")]
        [TestCase("Join me in Hurly Burly! Room code: 042 917", "042917")]
        [TestCase("042917", "042917")]
        [TestCase("kod: 12 34 56", "123456")]
        public void TryExtract_FindsCodeInInviteText(string text, string expected)
        {
            Assert.That(RoomCode.TryExtract(text, out string code), Is.True);
            Assert.That(code, Is.EqualTo(expected));
        }

        [TestCase("1234567")]
        [TestCase("davet yok")]
        [TestCase("12345")]
        public void TryExtract_RejectsWithoutSixDigits(string text)
        {
            Assert.That(RoomCode.TryExtract(text, out _), Is.False);
        }
    }
}
