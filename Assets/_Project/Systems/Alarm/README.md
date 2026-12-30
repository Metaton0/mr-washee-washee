# Alarm

Gizli zil ve gazinoyu saklama telaşı (#164). Tasarım: [docs/04 · Alarm](../../../../docs/04-sistemler.md#alarm) (Öneri), polisin davranışı [docs/11](../../../../docs/11-npc.md#polisle-ne-olur).

## İçerik

- `Logic/AlarmLogic.cs`: kural, düz C#, yalnızca host. Evreler `Idle`, `Countdown`, `Inspection`.
- `Logic/AlarmRules.cs`, `Data/AlarmConfig`: süreler, boşuna basmanın bedeli, polisin cümle anahtarları.
- `Runtime/AlarmController.cs`: ağ bağlaması; `IInspectionSite` ile polisin duraklarını verir.
- `Runtime/AlarmBell.cs`: tezgahın altındaki ördek.
- `Runtime/AlarmSpot.cs`: saklanan bir şey (masa, bar, para).
- `Runtime/AlarmView.cs`, `AlarmMarker.cs`: kırmızı ışık, sayaç, müziğin kesilmesi, oklar. Yalnızca görünüş.
- `Prefabs/Alarm.prefab`: hepsi. Elle düzenlenmez, kurulum üretir.

## Akış

1. Suspicion'ın polis planında `CopVisit.Inspects` işaretli polis tezgahta arkaya bakmak ister (`Customers/InspectionTour`).
2. Zil: `AlarmStarted`. Masalar gelir yazmaz (`Tables`), müşteriler tepki verir (`Customers/PanicMoves`), müzik kesilir.
3. Geri sayım bitince polis yürür. Zil çalmadıysa sabrı bitince yürür.
4. Durakları sırayla gezer: para, masalar, bar. Gazino girişinde perde olduğu için geçit odayı saklamaz (#203). `AlarmLogic` `gate` ve `AlarmSpot.IsGate` eski dönen dolabın kuralıdır; prefab'da böyle bir durak yok, kod baskın kuralı kesinleşene kadar duruyor.
5. Her durakta açıktaki şey için `SuspicionIncident(InspectionExposed)`, hiçbir şey bulamazsa `InspectionClean`.
6. Polis perdeye dönünce `AlarmEnded`; örtüler açılır.

## Kurulum

`MrWashee/Kurulum/Alarm` prefab'ı, metinleri ve sahne yerleşimini yeniden kurar. Yalnızca metin eklemek için `MrWashee/Kurulum/Alarm metinleri`. Modeller: `Venue/Art/Kit/~Source/kit_build.py` (`alarm_*` fonksiyonları). Sesler: `Audio/Sfx/~Source/sfx_build.py`. Gazino müziği (`Audio_Turntable`) bu prefab'ın içindedir.

Kırılmış masa atlanır: `AlarmSpot` masanın yerinde olup olmadığına alarm başlarken bakar.
