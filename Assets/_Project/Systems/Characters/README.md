# Characters

Karakter modelleri ve animasyonları (#159). Yalnızca görünüş: para, şüphe, müşteri kararı burada yok. Assembly: `MrWashee.Characters` (başka sisteme bağlı değil; Customers, Gang, Combat ve Player bunu kullanır).

> **Öneri:** Ayrı sistem olması ve bu görsel stil henüz ekipçe onaylanmadı ([docs/12](../../../../docs/12-gorsel-ve-assetler.md)).

## İçerik

| Dosya | Ne işe yarar |
| --- | --- |
| `Data/CharacterSet.cs` + `.asset` | Görünüş listesi (sabit id → prefab, sıradan mı, yer mi), oyuncu renkleri, hareket/oturma/yeme sayıları. |
| `Runtime/CharacterView.cs` | NPC'ye ya da oyuncuya modeli giydirir. Eski greybox parçalarını izler: yürüyünce animasyon, oturunca/eğilince poz, yere serilince fizik parçaları. |
| `Runtime/CharacterLife.cs` | Ayakta duran NPC: yakındaki oyuncuya bakar, yeni söz söyleyince ellerini kullanır (`Logic/TalkMoves.cs`). Oyuncuda yok. Kurulum ekler. |
| `Logic/SeatActing.cs` | Bir anlık el/gövde pozu (bilek, parmak yönü, avuç, parmak bükümü, eğilme, baş). `CharacterView.SetActing` (masada) ve `SetGesture` (ayakta) bunu yumuşatarak uygular. |
| `Runtime/CharacterVisual.cs` | Model prefab'ının üstünde: animator, renk (yalnızca kıyafet), yalnızca gölge modu, kemik bulma. |
| `Runtime/SpeechBubble.cs` | Konuşma metninin arkasındaki balon; metnin boyuna göre kurulur. Kurulum: `MrWashee/Kurulum/Konuşma Balonları`. |
| `Logic/LimbMath.cs` | Kol/bacak uzanma, lokma döngüsü (düz C#). |
| `Editor/CharacterSetup.cs` | Kurulum: `MrWashee/Kurulum/Karakterler`. İçe aktarma, malzeme, animator, prefab'lar; Customer, GangMember, GangLeader, OldMan, OrderCourier, OrderThief ve Player prefab'larını giydirir. Tekrar çalıştırılabilir. |
| `Art/Source~/character_build.py` | Blender üretimi (13 karakter + eller). Unity bu klasörü görmez. |

## Kullanım

- `view.SetLook("glutton")` görünüşü değiştirir; bilinmeyen id'de greybox kalır.
- `view.Play(CharacterView.Actions.Hit)` bir kerelik hareket: `Hit`, `PunchL`, `PunchR`, `Interact`, `Wave`.
- `view.LookAt(nokta)` baş ve göğüs o noktaya döner (sınır `CharacterSet._gazeLimit`); `null` = önüne bakar.
- `view.SetTint(renk)` yalnızca kıyafeti boyar.
- Hız konum değişiminden bulunur, ağdan ek bilgi gitmez.

## Yeni karakter eklemek

1. `character_build.py` içine tarifini ekle, çalıştır: `blender -b --factory-startup -P character_build.py -- <id> ../Models`
2. `CharacterSetup.Looks` listesine satır ekle, `Karakterler` menüsünü çalıştır.
3. Prefab'ı [docs/25](../../../../docs/25-obje-envanteri.md) JSON'undaki `haric` listesine yaz (kendi başına obje değil, görünüş).

## Kaynak ve lisans

Gövde, saç, kıyafet parçaları ve hareketler Quaternius (CC0); liste [ASSETS.md](../../../../ASSETS.md)'de.

## Testler

`Tests/`: uzanma ve lokma hesabı; her görünüşün modeli, kemikleri, klipleri ve LOD'u; sıradan görünüş dağılımı; giydirilmiş prefab'lar.
