# Nora görsel roman altyapısı: kullanım

## Oynatmak

`Assets/NoraVN/Scenes/VN_AnaMenu` sahnesini aç ve Play'e bas. `VN_Oyun` sahnesi doğrudan da açılabilir; kayıt varsa kaldığı yerden, yoksa baştan başlar.

## Diyalogları yazmak

Her olay `Assets/NoraVN/Data/Hikaye` içinde bir dosyadır. Dosyaya tıkla, Inspector'da `Lines` listesini düzenle:

- **Text:** Diyalog metni. `[Yer tutucu]` yazan metinlerin hepsi geçicidir.
- **Speaker:** Konuşan karakter. Boş bırakırsan anlatıcı metni olur.
- **Expression:** Portredeki yüz ifadesi. Nora: Normal, Mutlu, Uzgun, Saskin, Kizgin, Endiseli. Nova: Normal, Yan, Mutlu, Saskin, Dusunceli, Kizgin.
- **Stage:** O satırda sahneye giren, çıkan ya da yer değiştiren karakterler.
- **Background, Card, Sound:** O satırda değişen arka plan, ortada gösterilecek görsel ve ses.

Aynı dosyada düğümün arka planı, kadrosu, müziği, mini oyunu, seçenekleri ve sonraki düğümü (`Next`) de bulunur.

## Görsel değiştirmek

Yeni görseli projeye ekle, sonra ilgili veri dosyasındaki `Sprite` alanına sürükle:

- Arka planlar: `Data/ArkaPlanlar`
- Karakter pozları ve ifadeleri: `Data/Karakterler`
- Puzzle görseli: `Data/MiniOyunlar/Ayar_AniPuzzle`

Yer tutucu bir arka planın gerçeği geldiyse kısa yol: görseli `Art/Backgrounds/BG_<Id>.png` adıyla koy ve `Tools > Nora VN > Yeni arka planları bağla` de.

Görsel gerçekse dosyadaki `Placeholder` işaretini kaldır.

## Özellik eklemek

`Create > Nora VN > Özellik` ile yeni dosya oluştur, benzersiz bir `Id` ver ve `Data/GameConfig` içindeki `Stats` listesine ekle. Puan ekranında kendiliğinden görünür.

## Mini oyunlar

Ayarları `Data/MiniOyunlar` içindeki `Ayar_...` dosyalarındadır. Bir mini oyunun hangi olayda açılacağını, hikâye düğümündeki `Minigame` alanı belirler. Yeni yol haritası için `Create > Nora VN > Mini Oyun Ayarı > Yol Haritası`.

- `Ayar_EvKoridoru`: Koridorda tıklanan noktalar, yazıları, yerleri ve hangi kapının açıldığı (`Kind: Kapı`).
- `Ayar_TabloYapboz`: Tablo yapbozunun görseli, parça sayısı, silik kılavuzu ve parçanın yerine oturma mesafesi.
- `Ayar_Tablo`: Eski kaydırma bulmacası. Hikâyede kullanılmıyor, yedek olarak duruyor.

## Araçlar

- `Tools > Nora VN > Hikâyeyi denetle`: Eksik bağlantıları Console'a, yer tutucuları `YER_TUTUCULAR.md` dosyasına yazar.
- `Tools > Nora VN > Windows sürümü oluştur`: Denenebilecek bir exe üretir.
- `Tools > Nora VN > Sahneleri yeniden kur`: Üç VN sahnesini ve prefab'ları sıfırdan kurar. Sahnede elle yapılan ayarlar silinir, diyaloglar ve diğer veriler korunur.

## Kayıt dosyası

Windows'ta `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Nora\NoraVN`. İlerleme `kayit.json`, ayarlar `ayarlar.json`.

## Çatı katındaki düşüş
`Assets/NoraVN/Scenes/VN_Dusus.unity` sahnesindeki `Dusus` nesnesinde zamanlama ve sarsıntı ayarları durur. `Shake` değeri 0 ise sarsıntı olmaz, 2 ise iki kat güçlüdür. Sahne tek başına açılıp oynatılabilir.

## Anı videosu eklemek
MP4 dosyasını `Assets/NoraVN/Video` klasörüne koy, sonra hikâye düğümünün `Memory Video` alanına sürükle. Video hazır sahneden sonra, diyaloglardan önce oynar ve bitince hikâye kendiliğinden devam eder.
