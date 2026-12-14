# Venue

Mekanın greybox yerleşimi: önde çamaşırhane, perdenin arkasında gazino odası, odanın köşesinde bar. Görsel değil, yerleşim ve ölçek. Assembly: `MrWashee.Venue`. Tasarım: [docs/05](../../../../docs/05-demo-gunler.md#1-gün-anahtarlar), sahne düzeni [docs/14](../../../../docs/14-git-ve-unity.md#çakışma-önleme-kuralları).

> **Durum (#5):** Greybox yerleşim, yer işaretleri ve geçici önizleme yürüyücüsü var. Ana menüdeki "Mekanı gez" bu sahneyi açar (#62).

## Sahneler ve prefab'lar

`Venue` sahnesi açılınca `VenueRoot` içindeki `VenueSceneLoader`, `VenueConfig`'teki alt sahneleri additive yükler. Her alt sahnede yalnızca bir prefab örneği var; prefab'lar dünya koordinatında yerleşik, sahnede (0, 0, 0)'da durur.

| Sahne | Prefab | İçerik |
| ----- | ------ | ------ |
| `Venue` | `VenueRoot`, `PreviewWalker` | Alt sahne yükleyici; geçici yürüyücü sokakta (0, 0, -2,5), kapıya bakar. |
| `Venue_Laundromat` | `Laundromat` | 10 × 8 m çamaşırhane, sokak, giriş kapısı (1,4 × 2,3 m), tezgah, bekleme bankı, arka duvarda perdeli geçiş (1,6 m). |
| `Venue_BackRoom` | `BackRoom` | 10 × 9 m gazino odası, 3 tahta masa + tabureler. |
| `Venue_Bar` | `Bar` | Arka odanın sol arka köşesinde bar tezgahı ve raf. |
| `Venue_Lighting` | `VenueLights` | Güneş + odalara nokta ışıklar (çamaşırhane soğuk beyaz, arka oda sıcak). Gerçek zamanlı, bake yok. |

Ölçek: tavan 3,2 m; oyuncu kapsülü 1,8 m boy, 0,3 m yarıçap kabul edildi. Test, bu kapsülün sokaktan kapıdan girip perdeden arka odaya geçebildiğini kontrol eder.

## Yer işaretleri (diğer sistemler için)

Her prefab'ta `Anchors` altında boş `Transform`'lar. Adlar `VenueAnchors.cs`'te sabit; kodda bu sabitleri kullan.

| Prefab | Yer işareti | Kullanacak sistem |
| ------ | ----------- | ----------------- |
| `Laundromat` | `EntranceDoor`, `CounterWorker`, `CounterCustomer`, `PasswordNote` (tezgah altı), `CurtainPassage` | Entry, Customers |
| `Laundromat` | `MachineSlot_1..6` (sağ duvar, ön yüz -X) | Machines, Laundering |
| `Laundromat` | `PlayerSpawn_1..5` | Player, Networking |
| `BackRoom` | `TableSlot_1..3` | Tables |
| `Bar` | `BartenderSpot`, `BarServePoint` | Bar |

`Placeholders` altındaki kutular (makineler, masalar) yalnızca görünsün diye var. İlgili sistem kendi prefab'ını yer işaretine koyduğunda bu kutuları **Venue görevi üzerinden** (ya da bu README'yi güncelleyerek) kaldırır.

## Önizleme yürüyücüsü (GEÇİCİ)

`Preview/VenuePreviewWalker.cs` + `Prefabs/PreviewWalker.prefab`: ağsız, tek kişilik birinci şahıs gezinti. WASD yürü, Shift koş, fare bak, sol tık fareyi kilitle, ESC ana menü. Gerçek oyuncu kontrolü Player sistemindedir (#6); o gelince `Venue` sahnesinden bu prefab kalkar. Input System'i doğrudan okur (`MrWasheeControls` #6'da gelir).

## Veri (ScriptableObject)

- `Data/VenueConfig.asset`: alt sahne listesi, ESC ile dönülen sahne, yürüyücünün hız/fare/yerçekimi değerleri. Yeni: `Assets > Create > MrWashee > Venue > Venue Config`.

## Malzemeler

`Materials/Greybox_*.mat`: URP Lit, düz renk. Yalnızca bölgeleri ayırt etmek için (zemin, duvar, ahşap, perde, makine, sokak). **Görsel stil kararı değildir** ([docs/12](../../../../docs/12-gorsel-ve-assetler.md)).

## Yayınladığı / dinlediği olaylar

Yok.

## Testler

`Tests/` (EditMode): yer işaretleri var ve boş, sahnelerde doğru prefab örneği var, eksik script yok, alt sahneler build'de, kapı ve perdeden geçilebiliyor, yürüyücü hesapları.
