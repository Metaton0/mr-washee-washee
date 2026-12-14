# FishySteamworks (4.1.1)

Kaynak: https://github.com/FirstGearGames/FishySteamworks, etiket `4.1.1` (commit `21e8582`), yol `FishNet/Plugins/FishySteamworks/`.
Lisans: BSD-2-Clause (`LICENSE.txt`). Dosyalar değiştirilmedi; tek ekleme `FishySteamworks.asmdef`.

Neden Packages'ta değil: bu depo UPM paketi olarak asmdef içermiyor, asmdef'siz paket betiklerini Unity derlemez.
Resmî kurulum da kaynağı `Assets/`'e almaktır. Yükseltme: etiketli sürümden aynı yolu yeniden kopyala, `versions.json` ve `ASSETS.md`'yi güncelle.

## Bilinen risk

`Core/CommonSocket.cs` `GetMessage` paket uzunluğunu denetlemez: `m_cbSize` 0 ise `buffer[-1]`, tampondan (en büyük MTU) büyükse `Marshal.Copy` istisna fırlatır ve kalan mesaj işaretçileri bırakılır. Sunucuda bağlantı lobi üyeliği denetiminden önce kabul edilip okunduğu için bağlanan herkes tetikleyebilir. Satıcı kodu değiştirilmez; upstream'e bildirilecek.
