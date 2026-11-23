namespace Kaos.Player
{
    /// <summary>
    /// İki girdi okuması arasında basılıp bırakılan kısa basışları kaybetmemek için küçük bir "mandal".
    /// Ağ adımları kare hızından bağımsız olduğundan, çok kısa bir basış iki okuma arasına düşebilir;
    /// mandal bu basışı bir sonraki okumaya taşır.
    /// </summary>
    internal struct ButtonLatch
    {
        private bool _latched;

        /// <summary>Bu karede tuşa yeni basıldığında çağrılır.</summary>
        public void RegisterPress() => _latched = true;

        /// <summary>Okuma anında tuş basılı mı (ya da son okumadan beri basıldı mı)? Mandalı sıfırlar.</summary>
        public bool Consume(bool isHeldNow)
        {
            bool result = isHeldNow || _latched;
            _latched = false;
            return result;
        }
    }
}
