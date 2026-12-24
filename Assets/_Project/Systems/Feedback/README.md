# Feedback

Oyunun sesi ve hissi (#166): olan her şeyin duyulan ve görünen karşılığı. **Yalnızca görünüş**; para, şüphe, gün gibi duruma dokunmaz, kayda bir şey yazmaz. Tasarım: [docs/22](../../../../docs/22-muzik-ve-ses.md), [docs/13](../../../../docs/13-kavga-fizik.md).

## İki yol

- **Olaydan gelen** (`FeedbackController`): host `EventBus`'ı dinler (`FeedbackFeed`), yerini bulur, `ObserversRpc` ile herkese yollar. Kapı zili, kasa, kirli para, makine, kırılan eşya, çete, gün, yakalanan hileci, içki, kedi.
- **Görünenden gelen** (`CharacterSounds`): her makine kendi gördüğünden üretir, ağdan veri gitmez. Adım, balon konuşması, kart/çip/kazanma, düşme, dolap, düğmeler. Vuruş sesi `CombatBody.HitShown`'dan, eşyaya vuruşunki `PlayerCombat.PropHitShown`'dan gelir.

## İçerik

- `Logic/FeedbackFeed.cs`: olay → sinyal; 0,35 sn içindeki para hareketlerini toplar.
- `Logic/Footsteps.cs`: alınan yola göre adım. `Logic/Babble.cs`: hece sayısı, karakterin perdesi, cümlenin ezgisi.
- `Data/FeedbackConfig`: hangi sinyal hangi sesi/parçacığı verir, para yazısı, adım boyları, konuşma hızı.
- `Runtime/FeedbackView.cs`: sesi çalar, parçacığı atar, "+40 ₺" yazısını yükseltir.
- `Art/`: parçacık dokuları, `~Source/fx_build.py` çizer.

## Kurulum

`MrWashee/Kurulum/Ses ve his`: banka, sinyal tablosu, prefab, sahne. Bankada ve ayarda elle değişen sayılar korunur; varsayılana dönmek için satırı silip yeniden çalıştır. Önce `sfx_build.py` ve `fx_build.py` çalışmış olmalı.

## Yeni ses eklemek

1. `sfx_build.py`'a bir `@sound` yaz, çalıştır.
2. `FeedbackSetup.Sounds`'a satır; olaya bağlıysa `FeedbackCue` + `FeedbackFeed` + `FeedbackSetup.Cues`.
3. Kurulumu çalıştır.
