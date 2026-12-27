# Alarm

Gizli zil ve gazinoyu saklama telaşı (#164). Tasarım: [docs/04 · Alarm](../../../../docs/04-sistemler.md#alarm) (Öneri), polisin davranışı [docs/11](../../../../docs/11-npc.md#polisle-ne-olur).

## İçerik

- `Logic/AlarmLogic.cs`: kural, düz C#, yalnızca host. Evreler `Idle`, `Countdown`, `Inspection`.
- `Logic/AlarmRules.cs`, `Data/AlarmConfig`: süreler, boşuna basmanın bedeli, polisin cümle anahtarları.
- `Runtime/AlarmController.cs`: ağ bağlaması; `IInspectionSite` ile polisin duraklarını verir.
- `Runtime/AlarmBell.cs`: tezgahın altındaki ördek.
- `Runtime/AlarmSpot.cs`: saklanan bir şey (masa, bar, para, dolap). Dolabın durumu `IPassageState`'ten okunur, kapatmak dolabın kendi E'sidir.
- `Runtime/AlarmView.cs`, `AlarmMarker.cs`: kırmızı ışık, sayaç, müziğin kesilmesi, oklar. Yalnızca görünüş.
- `Prefabs/Alarm.prefab`: hepsi. Elle düzenlenmez, kurulum üretir.

## Akış

1. Suspicion'ın polis planında `CopVisit.Inspects` işaretli polis tezgahta arkaya bakmak ister (`Customers/InspectionTour`).
2. Zil: `AlarmStarted`. Masalar gelir yazmaz (`Tables`), müşteriler tepki verir (`Customers/PanicMoves`), müzik kesilir.
3. Geri sayım bitince polis yürür. Zil çalmadıysa sabrı bitince yürür.
4. İlk durak dönen dolap (`AlarmLogic` `gate`). Zil çalmış ve dolap kapalıysa polis bir raf görür, tur orada biter. Dolap açıksa ya da zil çalmadıysa (müziği duyar) odayı bulur (`RoomFound`) ve gezer. Masa, bar ve para yalnızca dolap açıkken ya da oda bulunduktan sonra örtülmek ister.
5. Her durakta açıktaki şey için `SuspicionIncident(InspectionExposed)`, hiçbir şey bulamazsa `InspectionClean`.
6. Odayı bulamayan polis tezgaha döner (`StayedOutside`); bulan polis perdeye dönünce `AlarmEnded`; örtüler açılır.

## Kurulum

`MrWashee/Kurulum/Alarm` prefab'ı, metinleri ve sahne yerleşimini yeniden kurar. Yalnızca metin eklemek için `MrWashee/Kurulum/Alarm metinleri`. Modeller: `Venue/Art/Kit/~Source/kit_build.py` (`alarm_*` fonksiyonları). Sesler: `Audio/Sfx/~Source/sfx_build.py`. Gazino müziği (`Audio_Turntable`) bu prefab'ın içindedir.

Kırılmış masa atlanır: `AlarmSpot` masanın yerinde olup olmadığına alarm başlarken bakar.
