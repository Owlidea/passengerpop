# Passenger Pop — mağaza için senden gerekenler

Hazır olanlar (bende): 7 oyun dili, 20 App Store dilinin metinleri (`Docs/AppStore/listing.json`), her dilde temiz
oyun ekranları 1320×2868 (`MetroSort-Media/Passenger-Pop-Magaza/Kaynaklar/Temiz-Ekranlar-1320x2868/`), App Preview ham klipleri 886×1920 30 fps (`…/Kaynaklar/Onizleme-Klipleri-886x1920/`). Mağaza ekranlarındaki
fiyatlar editörün sahte mağazasından geldiği için `$0.99` görünüyor; kartlarda fiyatı kapatmak ya da kırpmak iyi olur.
Uygulama ikonu ve logo zaten var (`MetroSort-Media/Gorseller/`), yenisi gerekmiyor.

Senden gerekenler, öncelik sırasıyla:

1. **Mağaza kartları, İtalyanca ve Portekizce (Brezilya)** — en/tr/de/fr/es kartların hazır; it ve pt-BR şu an
   İngilizce kartları gösteriyor. 10'ar kart, aynı tasarım, sadece başlık dili değişiyor.
2. **Ürün sayfası üst görseli** 3840×1646 (yatay).
3. **Arama sonucu görseli** 3840×2560 (yatay).
4. İsteğe bağlı: 1.0.1'deki yeni mağaza ekranı için 11. kart ("Mağaza" kartı, 7 dilde).
5. İsteğe bağlı: diğer 13 mağaza dili (ja, ko, ru, ar…) için kart. Yapılmazsa bu ülkeler İngilizce kartları görür;
   sorun değil, çoğu oyun böyle yayınlanıyor.

Genel kurallar (promptların içinde de var):

- Ekran görüntüsünü referans olarak ekle; telefonun içindeki oyun ekranı **birebir o görüntü** olmalı (Apple, oyunda
  olmayan bir şeyi gösteren ekranı reddedebiliyor). Araç bunu bozarsa yalnızca arka planı + başlığı üret, ekranı ben
  yerleştiririm.
- Stüdyo kuralı: butonlarda ve ikonların arkasında parlak, soluk "silindir" bant olmasın.
- Başlık yazısını aracın yazdığı gibi kontrol et; aksanlı harfler (à, è, ç, ã, õ) yanlış çıkarsa söyle, yazıyı ben
  basarım.

---

## 1. Mağaza kartları (1320×2868, dikey)

**Klasör:** `MetroSort-Media/Passenger-Pop-Magaza/App-Store-6.9/<dil>/`, dosya adları İngilizce kartlarla aynı
(`01-sort.png` … `10-main-menu.png`).
**Referans:** aynı numaralı İngilizce kart (`App-Store-6.9/en/…`) + aynı ekranın temiz görüntüsü
(`Kaynaklar/Temiz-Ekranlar-1320x2868/<dil>_…png`; pt-BR için `pt_`).

Ortak prompt (her kart için `HEADLINE LINE 1`, `HEADLINE LINE 2` ve `BACKGROUND` kısmını tablodan doldur):

```
Portrait App Store screenshot card, exactly 1320 x 2868 pixels, for the casual mobile puzzle game Passenger Pop.
Copy the layout, frame and style of the first attached reference card exactly: a grand cosy metro station archway
painted around the edges with brass lamps, a small row of six coloured dots (red, blue, green, yellow, purple,
orange) joined by a thin line above the headline, and a big phone-shaped panel in the lower 78% that shows the
second attached game screenshot unchanged (do not redraw, restyle, crop or add anything inside the game screen).
Headline at the top, centred, two lines, chunky rounded bold display font with a dark navy outline and soft drop
shadow: first line in near-white "HEADLINE LINE 1", second line in warm sunflower yellow "HEADLINE LINE 2".
Spell the headline exactly as written, keep every accent. Background colour: BACKGROUND. Premium casual mobile game
marketing art, handcrafted stylized 3D look, no glossy highlight band on any element, no other text, no logo, no
watermark, no App Store badges.
```

| Kart | Arka plan | İtalyanca (it) | Portekizce (pt-BR) |
|------|-----------|----------------|--------------------|
| 01-sort | deep teal green | Smista i passeggeri / per colore | Organize passageiros / por cor |
| 02-boarding | royal blue | Falli salire / a bordo | Leve todos / para o trem |
| 03-next-trains | royal blue | Pensa al / prossimo treno | Planeje o / próximo trem |
| 04-boosters | plum purple | Usa al meglio / i potenziamenti | Aproveite / seus reforços |
| 05-stations | deep teal green | Scopri / nuove stazioni | Explore / novas estações |
| 06-challenge | wine red | Risolvi puzzle / più difficili | Resolva puzzles / mais difíceis |
| 07-stars | royal blue | Conquista / tutte e tre le stelle | Ganhe / as três estrelas |
| 08-level-map | ocean teal | Segui la mappa / della metro | Siga o mapa / do metrô |
| 09-daily-gift | plum purple | Apri il tuo / regalo giornaliero | Abra seu / presente diário |
| 10-main-menu | deep teal green | Prossima fermata: / Passenger Pop | Próxima parada: / Passenger Pop |

Kart 01'de başlığın üstünde küçük "PASSENGER POP" yazısı var; it ve pt-BR'de de aynen kalsın.

İsteğe bağlı 11. kart (`11-shop.png`, arka plan "warm amber orange", referans ekran `<dil>_5_shop.png`):

| Dil | Başlık |
|-----|--------|
| en | Grab bundles / and boosters |
| tr | Paketleri ve / güçlendiricileri kap |
| de | Hol dir Bundles / und Booster |
| fr | Profite des lots / et des bonus |
| es | Consigue lotes / y potenciadores |
| pt-BR | Pegue kits / e reforços |
| it | Prendi bundle / e potenziamenti |

---

## 2. Ürün sayfası üst görseli (3840×1646, yatay)

**Dosya:** `MetroSort-Media/Passenger-Pop-Magaza/Basliklar/product-header.png`
**Referans:** `MetroSort-Media/Gorseller/passenger-pop-app-icon.png` (karakter ve tren tarzı için) ve bir mağaza kartı
(renkler için).

```
Wide cinematic key art banner, exactly 3840 x 1646 pixels (about 2.33:1), for the casual mobile puzzle game
Passenger Pop. A cosy, bright toy-like metro station seen from a slightly elevated front three-quarter view: two
rounded toy metro trains (one emerald green, one sunflower yellow) wait at platforms on the right half, doors open;
cheerful chibi passengers in red, blue, green, yellow and purple caps queue in colour-sorted lines and hop aboard,
one waving happily; a friendly conductor in a red cap and navy uniform points at the trains. Brass lamps, green
plants, cream tiled walls, a big round station clock, warm afternoon light through an arched glass roof, soft
shadows. Keep the left 40% calmer and less detailed (soft station hall with gentle bokeh) so a title can sit there,
and keep important details away from the outer 8% on every side, since the store crops the edges on smaller screens.
Same characters and materials as the attached reference: glossy sculpted 3D game clay, rich saturated colours,
premium casual mobile game marketing art. No text, no logo, no UI, no watermark.
```

## 3. Arama sonucu görseli (3840×2560, yatay 3:2)

**Dosya:** `MetroSort-Media/Passenger-Pop-Magaza/Basliklar/search-result.png`
**Referans:** üstteki görselle aynı.

```
Wide key art, exactly 3840 x 2560 pixels (3:2), for the casual mobile puzzle game Passenger Pop, readable as a small
thumbnail in search results. One clear focal moment, centred: a rounded emerald green toy metro train pulls into a
cosy station, and a joyful red-capped chibi passenger leaps toward its open door with arms up, while a short
colour-sorted queue of passengers in blue, yellow and purple caps waits behind on the platform. Big simple shapes,
strong colour contrast between the green train, red cap and a warm cream and teal station background, brass lamps
and a round station clock in soft focus behind. Keep the main subject inside the central 70%, nothing important near
the edges. Same characters and materials as the attached reference: glossy sculpted 3D game clay, bright key light,
premium casual mobile game marketing art. No text, no logo, no UI, no watermark.
```

---

## App Preview videosu

Ham klipler hazır (`Kaynaklar/Onizleme-Klipleri-886x1920/*.mp4`, 886×1920, 30 fps, sessiz): menüden seviyeye (11 sn), 24. seviyenin baştan
sona kazanılması (16 sn), 20. seviyenin kazanılması (20 sn); İngilizce ve Türkçe. Videoyu kurgularken:

- Toplam 15–30 saniye olmalı; ilk 3 saniye en çekici an (tren gelişi / biniş) olsun.
- Müzik olarak oyunun kendi müziğini kullan: `Assets/MetroSort/Resources/Audio/menu_theme.wav` ve
  `gameplay_loop.wav` (başka bir müzik ya da ses ekleme).
- Videoya üstten yazı eklersen dili, yüklediğin mağaza diliyle aynı olsun.
