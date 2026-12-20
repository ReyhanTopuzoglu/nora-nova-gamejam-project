using System;

namespace LetheGolu
{
    public enum SecimSonucu { Gecersiz, IlkAcildi, Eslesti, Eslesmedi }

    /// <summary>Hafıza eşleştirmenin kuralları. Unity nesnelerinden bağımsızdır; görsel taraf HafizaOyunu'ndadır.</summary>
    public class HafizaMantigi
    {
        readonly int[] kart; readonly bool[] eslesti; int ilk = -1, ikinci = -1;

        public int Adet => kart.Length;
        public int EslesenCift { get; private set; }
        public int Hamle { get; private set; }
        public bool Tamamlandi => EslesenCift * 2 == kart.Length;
        /// <summary>İki farklı taş açık; kapanana kadar yeni seçim yapılamaz.</summary>
        public bool KapanmaBekliyor => ikinci >= 0;
        public int Sembol(int i) => kart[i];
        public bool Eslesti(int i) => eslesti[i];

        /// <summary>Her sembolden tam iki tane olacak biçimde karıştırır (Fisher-Yates).</summary>
        public HafizaMantigi(int ciftSayisi, int tohum)
        {
            kart = new int[ciftSayisi * 2]; eslesti = new bool[kart.Length]; var r = new Random(tohum);
            for (int i = 0; i < kart.Length; i++) kart[i] = i / 2;
            for (int i = kart.Length - 1; i > 0; i--) { int j = r.Next(i + 1); (kart[i], kart[j]) = (kart[j], kart[i]); }
        }

        public SecimSonucu Sec(int i)
        {
            if (KapanmaBekliyor || i < 0 || i >= kart.Length || eslesti[i] || i == ilk) return SecimSonucu.Gecersiz;
            if (ilk < 0) { ilk = i; return SecimSonucu.IlkAcildi; }
            Hamle++;
            if (kart[ilk] == kart[i]) { eslesti[ilk] = eslesti[i] = true; ilk = -1; EslesenCift++; return SecimSonucu.Eslesti; }
            ikinci = i; return SecimSonucu.Eslesmedi;
        }

        /// <summary>Eşleşmeyen iki taşı kapatır ve numaralarını döndürür.</summary>
        public (int, int) Kapat() { var s = (ilk, ikinci); ilk = ikinci = -1; return s; }
    }
}
