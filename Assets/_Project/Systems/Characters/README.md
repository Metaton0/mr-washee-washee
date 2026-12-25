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
| `Logic/CarryPoses.cs` | Eli bir nesnenin üstüne koyan pozlar: sap, kutu, itme, yumruk, dokunma (düz C#, #186). |
| `Runtime/HandProp.cs` | NPC'nin elindeki eşya (yalnızca görünüş, #187): taşıyan yere serilirse düşer; kalkınca eli yetişirse alır, uzağa savrulduysa eşya yerde kalır. |
| `Logic/ReachMotion.cs` | Kısa el hareketinin zamanı (çıkar, değer, döner) ve kol yetmeyince gövdenin atılması (düz C#, #186). |
| `Editor/CharacterSetup.cs` | Kurulum: `MrWashee/Kurulum/Karakterler`. İçe aktarma, malzeme, animator, prefab'lar; Customer, GangMember, GangLeader, OldMan, OrderCourier, OrderThief ve Player prefab'larını giydirir. Tekrar çalıştırılabilir. |
| `Runtime/OutdoorLit.cs` + `Logic/OutdoorShare.cs` | Işık verisi yalnızca iç mekanda pişmiş; kapıdan çıkan karakter yumuşakça dış ortam ışığına geçer, yoksa gölgede simsiyah kalır (#191). Kurulum ekler. |
| `Art/Source~/character_sculpt.py` | Blender üretimi (22 karakter + eller, #191). Yardımcıları `sculpt`, `heads`, `people`, `cast`, `bodies`, `wardrobe`; iskelet ve klipler `character_build.py`'den. Unity bu klasörü görmez. Adımlar: [üretim rehberi](../../../../docs/uretim/ASSET_PRODUCTION_GUIDE.md). |

## Kullanım

- `view.SetLook("glutton")` görünüşü değiştirir; bilinmeyen id'de greybox kalır. `"student#2"` aynı kişinin 2. renk çeşidi (kıyafet, saç, ten; `CharacterSet.Key(id, no)`). `LookId` her zaman düz id'dir.
- `set.EverydayLook(sıra, tohum)` kalabalıktan bir kişi: herkes gelmeden kimse tekrar etmez, ikinci turda aynı yüz başka renktedir. 15 yüz × 3 renk = 45 kişi.
- `view.Play(CharacterView.Actions.Hit)` bir kerelik hareket: `Hit`, `PunchL`, `PunchR`, `Interact`, `Wave`.
- `view.LookAt(nokta)` baş ve göğüs o noktaya döner (sınır `CharacterSet._gazeLimit`); `null` = önüne bakar.
- `view.SetTint(renk)` yalnızca kıyafeti boyar.
- `view.SetHandling(poz, sol, sağ)` eller bir şeyde (taşıma, makinede çalışma); konuşma ve masa hareketinden önce gelir. `ClearHandling()` bırakır. Pozlar `CarryPoses`'tan: `Grip` (sap, kenar), `Box` (kutunun iki yanı), `Touch`, `Push`, `Punch`, `Point`.
- `view.Strike(sol, sağ, hedef)` yumruk / itme, `view.Touch(nokta)` düğmeye basma: el hedefe değer. Kol yetmezse önce uzar (`_armStretch`), sonra gövde atılır (`_strikeLunge`, `_touchLunge`).
- `view.WindUp(sol, sn)` yumruk kurma, `StrikeReachSeconds` / `TouchReachSeconds` elin hedefe varma süresi: sonucu elin değdiği ana denk getirmek için.
- `view.SetSquat(m)` çömelme, `TryGetShoulder(sol, …)` ve `TryGetHand(sol, …)` elin bir eşyada duracağı pozu hesaplamak ve eşyayı ele koymak için.
- `SetGroundOffset(m)`: NavMesh ile yürüyenin kökü zeminden 5 cm yukarıda durur, model o kadar aşağı çizilir. Kurulum: `MrWashee/Kurulum/NPC Ayakları Yere`.
- `view.SetCrouching(açık)` eğilme, `view.SetLying(açık)` sırtüstü yere serilme (parçaları olmayan karakterde: oyuncu; NPC ragdoll olur).
- `view.ShowPelvisAt(poz)` taşınan kişi, fizikteki yeri yerine taşıyanın elinde çizilir; `null` = fizikteki yerinde.
- Çizim sınırı gövde kemiğini izler (`CharacterVisual.FollowWithBounds`): savrulan ya da taşınan kişi, kökü ekranda olmasa da görünür.
- Hız konum değişiminden bulunur, ağdan ek bilgi gitmez.

## Yeni karakter eklemek

1. Yüz: `Art/Source~/portraits_tur*.py` içine kişinin sayılarını ekle (kafa, göz, burun, ağız, saç, gözlük, kırışık). Ortak yüz üreteci `portrait.py`; `glint` göz parlaması, `gape` ve `tooth` açık ağız.
2. Beden ve kıyafet: `bodies.py` > `BODY` (omuz, bel, kalça, bacak genişliği; `open` ceket açıklığı, `drop` düşük omuz, `palm` el büyüklüğü), `wardrobe.py` kalıplar, `weave.py` kumaş deseni, `cast.py` renk çeşitleri.
3. Üret: `blender -b --factory-startup -P character_sculpt.py -- <id> ../Models`. En çok 35 bin üçgen, boy değişimi en çok %8.
4. `CharacterSetup.Looks` listesine satır ekle, `Karakterler` menüsünü çalıştır.
5. Prefab'ı [docs/25](../../../../docs/25-obje-envanteri.md) JSON'undaki `haric` listesine yaz (kendi başına obje değil, görünüş).

Kısa bacaklı kişi otururken mindere gömülmez: kalça `CharacterSet._seatedHip`'ten aşağı inmez, ayağı sallanır (`LimbMath.SeatDrop`).

22 yüz ve beden `docs/uretim/referans/karakterler-v2/` fotoğraflarına bakılarak yapıldı (#194); fotoğraf doku olarak kullanılmadı.

## Kaynak ve lisans

Gövde, saç, kıyafet parçaları ve hareketler Quaternius (CC0); liste [ASSETS.md](../../../../ASSETS.md)'de.

## Testler

`Tests/`: uzanma ve lokma hesabı; ellerin nesneye değmesi (`CarryPosesTests`, `ReachMotionTests`); düşen eşya (`HandPropTests`); her görünüşün modeli, kemikleri, klipleri ve LOD'u; sıradan görünüş dağılımı; giydirilmiş prefab'lar.
