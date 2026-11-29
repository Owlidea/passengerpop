"""App Store listing texts for Passenger Pop in the store-only locales, merged into Docs/AppStore/listing.json.

The game itself speaks 7 languages (English, Turkish, German, French, Spanish, Portuguese, Italian); those 7 store
pages are written by hand in listing.json. This script adds 13 more store pages (Mexican Spanish, Dutch, Japanese,
Korean, Indonesian, Thai, Vietnamese, Russian, Ukrainian, Arabic, British/Canadian/Australian English) whose
descriptions name the game's languages, so no page promises a language the game does not have. It also brings every
page's last paragraph in line with the 1.0.1 shop (coin packs, bundles, the Starter Pack and Remove Ads).

Run:  python3 Tools/store/translations.py
Apple's limits are checked: name 30, subtitle 30, promotional text 170, keywords 100 (comma separated, no spaces
around commas), description 4000. Only facts true for the shipped game: 700 levels on 35 lines, timetable, bench,
second waves, turnstiles, hard and super hard levels, 4 boosters, Star Chest, Daily Gift.
"""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
LISTING = os.path.join(ROOT, "Docs", "AppStore", "listing.json")

# The last paragraph of each hand-written page, for the 1.0.1 shop.
MONEY = {
    "en-US": "Passenger Pop is free to play. It contains ads and optional in-app purchases: coin packs, bundles, a one-time Starter Pack and Remove Ads.",
    "tr": "Passenger Pop ücretsizdir. Reklam ve isteğe bağlı uygulama içi satın almalar (jeton paketleri, paketler, tek seferlik Başlangıç Paketi ve Reklamları Kaldır) içerir.",
    "de-DE": "Passenger Pop ist kostenlos spielbar. Es enthält Werbung und optionale In-App-Käufe: Münzpakete, Bundles, ein einmaliges Starterpaket und Werbung entfernen.",
    "fr-FR": "Passenger Pop est gratuit. Le jeu contient des publicités et des achats intégrés facultatifs : packs de pièces, lots, un Pack de départ unique et Supprimer les pubs.",
    "es-ES": "Passenger Pop es gratis. Contiene anuncios y compras opcionales dentro de la app: packs de monedas, lotes, un Pack de inicio único y Quitar anuncios.",
    "pt-BR": "Passenger Pop é gratuito. Contém anúncios e compras opcionais no app: pacotes de moedas, kits, um Pacote Inicial único e Remover Anúncios.",
    "it": "Passenger Pop è gratuito. Contiene pubblicità e acquisti in-app facoltativi: pacchetti di monete, bundle, un Pacchetto iniziale unico e Rimuovi pubblicità.",
}

# "What's New" for 1.0.2, every locale.
WHATS_NEW = {
    "en-US": "Coin amounts are easier to read. Small fixes and polish.",
    "tr": "Jeton miktarları artık daha kolay okunuyor. Küçük düzeltmeler ve iyileştirmeler.",
    "de-DE": "Münzbeträge sind jetzt leichter zu lesen. Kleine Korrekturen und Feinschliff.",
    "fr-FR": "Les montants de pièces sont plus lisibles. Petites corrections et finitions.",
    "es-ES": "Las cantidades de monedas ahora se leen mejor. Pequeñas correcciones y mejoras.",
    "es-MX": "Las cantidades de monedas ahora se leen mejor. Pequeñas correcciones y mejoras.",
    "pt-BR": "Os valores de moedas ficaram mais fáceis de ler. Pequenas correções e melhorias.",
    "it": "Gli importi delle monete ora sono più leggibili. Piccole correzioni e rifiniture.",
    "nl-NL": "Muntbedragen zijn beter leesbaar. Kleine verbeteringen en oplossingen.",
    "ja": "コインの数が読みやすくなりました。細かな修正と改善を行いました。",
    "ko": "코인 수가 더 읽기 쉬워졌어요. 작은 수정과 개선이 포함되어 있어요.",
    "id": "Jumlah koin kini lebih mudah dibaca. Perbaikan kecil dan penyempurnaan.",
    "th": "อ่านจำนวนเหรียญได้ง่ายขึ้น พร้อมการแก้ไขและปรับปรุงเล็กน้อย",
    "vi": "Số xu giờ dễ đọc hơn. Một số sửa lỗi và cải thiện nhỏ.",
    "ru": "Количество монет теперь легче читать. Небольшие исправления и улучшения.",
    "uk": "Кількість монет тепер легше читати. Невеликі виправлення та покращення.",
    "ar-SA": "أصبحت أعداد العملات أسهل في القراءة. إصلاحات وتحسينات صغيرة.",
    "en-GB": "Coin amounts are easier to read. Small fixes and polish.",
    "en-CA": "Coin amounts are easier to read. Small fixes and polish.",
    "en-AU": "Coin amounts are easier to read. Small fixes and polish.",
}

T = {
    "es-MX": dict(
        name="Passenger Pop: Juego de trenes",
        subtitle="Ordena colores en el metro",
        promotionalText="¡Llegó la hora pico! Sube a cada pasajero al tren de su color, planea con el horario de trenes y completa 700 niveles del metro.",
        keywords="juego,pasajeros,estacion,clasificar,logica,mente,casual,sin conexion,fila,anden,tren,vagon,match",
        description="""¡Es hora pico en el metro! Pasajeros con gorras de colores llenan los andenes, y cada tren solo lleva a los de su color. Toca a un pasajero para que suba, deja que los demás esperen en la banca y mantén la estación en movimiento.

CÓMO SE JUEGA
• Toca a un pasajero: sube al tren de su color.
• Un tren lleno se va y llega el siguiente del horario.
• ¿Su tren aún no llega? Espera en la banca. Si la banca se llena, ¡la estación se atasca!
• Planea: manda primero a quienes tienen su tren más cerca.

CARACTERÍSTICAS
• 700 niveles en 35 líneas de metro, desde calentamientos suaves hasta retos súper difíciles
• Segundas oleadas de pasajeros y torniquetes que abren cuando salen suficientes trenes
• Potenciadores para momentos difíciles: Deshacer, Pista, un Andén extra y Mezclar
• Junta estrellas para abrir el Cofre de estrellas y recibe un Regalo diario
• Acogedoras estaciones en 3D, música relajante y salidas satisfactorias
• Juega en español, inglés, turco, alemán, francés, portugués o italiano
• No necesitas cuenta

Passenger Pop es gratis. Contiene anuncios y compras opcionales dentro de la app: paquetes de monedas, paquetes combinados, un Paquete inicial único y Quitar anuncios.""",
    ),
    "nl-NL": dict(
        name="Passenger Pop: Treinpuzzel",
        subtitle="Kleuren sorteren in de metro",
        promotionalText="Het is spits! Tik reizigers naar de trein in hun kleur, plan vooruit met de dienstregeling en speel 700 gezellige metrolevels.",
        keywords="spel,reizigers,station,sorteer,logica,brein,denkspel,casual,offline,wachtrij,perron,spits,kleur",
        description="""Het is spitsuur in de metro! Reizigers met kleurige petjes vullen de perrons en elke trein neemt alleen reizigers van zijn eigen kleur mee. Tik op een reiziger om hem te laten instappen, laat de rest wachten op het bankje en houd het station in beweging.

ZO SPEEL JE
• Tik op een reiziger: hij stapt in de trein van zijn kleur.
• Een volle trein vertrekt en de volgende uit de dienstregeling rijdt binnen.
• Is zijn trein er nog niet? Dan wacht hij op het bankje. Is het bankje vol, dan loopt het station vast!
• Denk vooruit: stuur eerst de reizigers wier trein het eerst komt.

KENMERKEN
• 700 levels op 35 metrolijnen, van rustige opwarmers tot superzware puzzels
• Tweede golven reizigers en poortjes die opengaan zodra genoeg treinen vertrokken zijn
• Hulpmiddelen voor lastige momenten: Ongedaan maken, Hint, een extra Perron en Schudden
• Verzamel sterren voor de Sterrenkist en haal je Dagelijkse cadeau
• Gezellige 3D-stations, ontspannende muziek en heerlijke vertrekken
• Speeltalen: Engels, Turks, Duits, Frans, Spaans, Portugees en Italiaans
• Geen account nodig

Passenger Pop is gratis te spelen. Het bevat advertenties en optionele in-app-aankopen: muntpakketten, bundels, een eenmalig Startpakket en Advertenties verwijderen.""",
    ),
    "ja": dict(
        name="Passenger Pop: 電車パズル",
        subtitle="色をそろえる地下鉄パズル",
        promotionalText="ラッシュアワー到来!乗客を同じ色の電車へタップで案内。時刻表を見て先を読み、700のかわいい地下鉄ステージをクリアしよう。",
        keywords="乗客,駅,仕分け,色合わせ,脳トレ,ロジック,カジュアル,オフライン,行列,ホーム,通勤,ラッシュ,ゲーム,パズルゲーム",
        description="""地下鉄はラッシュアワー!カラフルな帽子の乗客がホームにあふれ、電車は自分と同じ色の乗客しか乗せません。乗客をタップして電車に乗せ、ほかの人はベンチで待たせて、駅の流れを止めないようにしましょう。

遊び方
• 乗客をタップすると、同じ色の電車に乗ります。
• 満員になった電車は出発し、時刻表の次の電車が到着します。
• まだ電車が来ていない乗客はベンチで待ちます。ベンチがいっぱいになると駅が詰まってしまいます!
• 先を読んで、電車が早く来る乗客から案内しましょう。

特徴
• 35の路線に700ステージ。やさしいウォームアップから超難関パズルまで
• 乗客の第2波や、十分な数の電車が出発すると開く改札
• 困ったときのブースター:元に戻す、ヒント、追加ホーム、シャッフル
• 星を集めてスターチェストを開け、デイリーギフトを受け取ろう
• あたたかい3Dの駅、癒やしの音楽、気持ちのいい発車
• ゲーム内の言語:英語、トルコ語、ドイツ語、フランス語、スペイン語、ポルトガル語、イタリア語
• アカウント登録は不要

Passenger Popは基本プレイ無料です。広告と、任意のアプリ内課金(コインパック、バンドル、1回限りのスターターパック、広告削除)があります。""",
    ),
    "ko": dict(
        name="Passenger Pop: 기차 퍼즐",
        subtitle="색깔 맞추기 지하철 퍼즐",
        promotionalText="러시아워가 시작됐어요! 승객을 같은 색 열차에 태우고, 시간표를 보며 미리 계획해 700개의 아늑한 지하철 레벨을 클리어하세요.",
        keywords="승객,역,분류,정렬,색깔,두뇌,논리,캐주얼,오프라인,줄서기,승강장,출퇴근,게임,퍼즐게임",
        description="""지하철에 러시아워가 찾아왔어요! 알록달록한 모자를 쓴 승객들이 승강장을 가득 메우고, 열차는 자기 색깔 승객만 태워요. 승객을 탭해서 열차에 태우고, 나머지는 벤치에서 기다리게 하며 역이 막히지 않게 하세요.

플레이 방법
• 승객을 탭하면 같은 색 열차에 탑승해요.
• 가득 찬 열차가 출발하면 시간표의 다음 열차가 들어와요.
• 아직 열차가 오지 않았나요? 벤치에서 기다려요. 벤치가 가득 차면 역이 막혀요!
• 미리 생각하세요: 열차가 먼저 오는 승객부터 보내세요.

특징
• 35개 지하철 노선의 700개 레벨, 쉬운 워밍업부터 초고난도 퍼즐까지
• 두 번째로 몰려오는 승객과 열차가 충분히 떠나면 열리는 개찰구
• 어려울 때 쓰는 부스터: 되돌리기, 힌트, 추가 승강장, 섞기
• 별을 모아 별 상자를 열고 일일 선물을 받으세요
• 아늑한 3D 역, 편안한 음악, 상쾌한 출발
• 게임 언어: 영어, 터키어, 독일어, 프랑스어, 스페인어, 포르투갈어, 이탈리아어
• 계정 필요 없음

Passenger Pop은 무료로 플레이할 수 있어요. 광고와 선택적 인앱 구매(코인 팩, 번들, 1회 한정 스타터 팩, 광고 제거)가 포함되어 있어요.""",
    ),
    "id": dict(
        name="Passenger Pop: Puzzle Kereta",
        subtitle="Sortir warna di kereta metro",
        promotionalText="Jam sibuk tiba! Ketuk penumpang ke kereta sewarna, susun rencana dengan jadwal kereta, dan selesaikan 700 level metro yang seru.",
        keywords="game,penumpang,stasiun,sortir,logika,otak,asah otak,kasual,offline,antrean,peron,komuter,warna",
        description="""Jam sibuk melanda metro! Penumpang bertopi warna-warni memenuhi peron, dan setiap kereta hanya mengangkut penumpang dengan warnanya sendiri. Ketuk penumpang agar naik, biarkan yang lain menunggu di bangku, dan jaga stasiun tetap lancar.

CARA BERMAIN
• Ketuk penumpang: ia naik ke kereta dengan warnanya.
• Kereta yang penuh berangkat dan kereta berikutnya dalam jadwal tiba.
• Keretanya belum datang? Ia menunggu di bangku. Jika bangku penuh, stasiun macet!
• Pikirkan ke depan: kirim dulu penumpang yang keretanya datang lebih awal.

FITUR
• 700 level di 35 jalur metro, dari pemanasan santai hingga teka-teki super sulit
• Gelombang penumpang kedua dan pintu putar yang terbuka setelah cukup kereta berangkat
• Booster untuk saat sulit: Urungkan, Petunjuk, Peron tambahan, dan Acak
• Kumpulkan bintang untuk membuka Peti Bintang dan klaim Hadiah Harian
• Stasiun 3D yang nyaman, musik santai, dan keberangkatan yang memuaskan
• Bahasa game: Inggris, Turki, Jerman, Prancis, Spanyol, Portugis, dan Italia
• Tanpa perlu akun

Passenger Pop gratis dimainkan. Game ini berisi iklan dan pembelian dalam aplikasi opsional: paket koin, bundel, Paket Pemula sekali beli, dan Hapus Iklan.""",
    ),
    "th": dict(
        name="Passenger Pop: พัซเซิลรถไฟ",
        subtitle="เกมจัดสีผู้โดยสารรถไฟใต้ดิน",
        promotionalText="ชั่วโมงเร่งด่วนมาแล้ว! แตะส่งผู้โดยสารขึ้นรถไฟสีเดียวกัน วางแผนตามตารางเดินรถ แล้วผ่านด่านรถไฟใต้ดินแสนน่ารักทั้ง 700 ด่าน",
        keywords="ผู้โดยสาร,สถานี,จัดเรียง,สี,ฝึกสมอง,ตรรกะ,แคชชวล,ออฟไลน์,ต่อคิว,ชานชาลา,เกม,เกมปริศนา",
        description="""รถไฟใต้ดินเข้าสู่ชั่วโมงเร่งด่วน! ผู้โดยสารสวมหมวกหลากสีเบียดเสียดกันบนชานชาลา และรถไฟแต่ละขบวนรับเฉพาะผู้โดยสารสีเดียวกับตัวเอง แตะผู้โดยสารเพื่อส่งขึ้นรถ ให้คนอื่นรอบนม้านั่ง และทำให้สถานีเดินหน้าต่อไป

วิธีเล่น
• แตะผู้โดยสาร: เขาจะขึ้นรถไฟสีเดียวกัน
• รถไฟที่เต็มแล้วจะออกเดินทาง และขบวนถัดไปตามตารางจะเข้ามา
• รถไฟของเขายังไม่มา? เขาจะรอบนม้านั่ง ถ้าม้านั่งเต็ม สถานีจะติดขัด!
• วางแผนล่วงหน้า: ส่งผู้โดยสารที่รถไฟมาก่อนขึ้นก่อน

จุดเด่น
• 700 ด่านใน 35 สายรถไฟใต้ดิน ตั้งแต่ด่านวอร์มอัพง่าย ๆ ไปจนถึงปริศนายากสุด ๆ
• ผู้โดยสารระลอกที่สอง และประตูหมุนที่เปิดเมื่อรถไฟออกไปมากพอ
• ตัวช่วยยามคับขัน: ย้อนกลับ คำใบ้ ชานชาลาเสริม และสลับ
• สะสมดาวเพื่อเปิดหีบดาว และรับของขวัญประจำวัน
• สถานี 3D แสนอบอุ่น ดนตรีผ่อนคลาย และการออกเดินทางที่น่าพอใจ
• ภาษาในเกม: อังกฤษ ตุรกี เยอรมัน ฝรั่งเศส สเปน โปรตุเกส และอิตาลี
• ไม่ต้องมีบัญชี

Passenger Pop เล่นฟรี มีโฆษณาและการซื้อในแอปที่ไม่บังคับ: แพ็กเหรียญ ชุดรวม แพ็กเริ่มต้นแบบซื้อครั้งเดียว และลบโฆษณา""",
    ),
    "vi": dict(
        name="Passenger Pop: Xếp Tàu",
        subtitle="Xếp màu hành khách tàu điện",
        promotionalText="Giờ cao điểm đến rồi! Chạm để đưa hành khách lên đúng tàu cùng màu, lên kế hoạch theo lịch tàu và vượt qua 700 màn tàu điện ngầm.",
        keywords="hanh khach,nha ga,sap xep,mau,tri tue,logic,giai do,offline,xep hang,san ga,tau dien,game",
        description="""Tàu điện ngầm vào giờ cao điểm! Hành khách đội mũ đủ màu chen kín sân ga, và mỗi chuyến tàu chỉ chở hành khách cùng màu với nó. Chạm vào một hành khách để đưa họ lên tàu, để những người khác chờ trên ghế băng và giữ cho nhà ga luôn thông suốt.

CÁCH CHƠI
• Chạm vào hành khách: họ lên chuyến tàu cùng màu.
• Tàu đầy sẽ khởi hành và chuyến tiếp theo trong lịch tàu sẽ vào ga.
• Tàu của họ chưa đến? Họ chờ trên ghế băng. Nếu ghế băng đầy, nhà ga sẽ tắc nghẽn!
• Tính trước: đưa hành khách có tàu đến sớm nhất đi trước.

TÍNH NĂNG
• 700 màn chơi trên 35 tuyến tàu điện ngầm, từ khởi động nhẹ nhàng đến câu đố siêu khó
• Đợt hành khách thứ hai và cửa soát vé mở khi đủ số tàu đã rời ga
• Vật phẩm hỗ trợ lúc khó: Hoàn tác, Gợi ý, Sân ga phụ và Xáo trộn
• Thu thập sao để mở Rương Sao và nhận Quà Hằng Ngày
• Nhà ga 3D ấm cúng, nhạc thư giãn và những chuyến khởi hành đã mắt
• Ngôn ngữ trong game: tiếng Anh, Thổ Nhĩ Kỳ, Đức, Pháp, Tây Ban Nha, Bồ Đào Nha và Ý
• Không cần tài khoản

Passenger Pop miễn phí. Game có quảng cáo và giao dịch mua trong ứng dụng tùy chọn: gói xu, gói combo, Gói Khởi Đầu mua một lần và Xóa Quảng Cáo.""",
    ),
    "ru": dict(
        name="Passenger Pop: Поезда",
        subtitle="Сортировка по цветам в метро",
        promotionalText="Час пик! Отправляйте пассажиров в поезда их цвета, планируйте по расписанию и пройдите 700 уютных уровней в метро.",
        keywords="пассажиры,станция,сортировка,цвет,головоломка,логика,мозг,казуальная,офлайн,очередь,перрон,игра",
        description="""В метро час пик! Пассажиры в разноцветных шапках заполнили платформы, а каждый поезд берёт только пассажиров своего цвета. Нажмите на пассажира, чтобы он сел в поезд, пусть остальные подождут на скамейке, и не дайте станции встать.

КАК ИГРАТЬ
• Нажмите на пассажира: он сядет в поезд своего цвета.
• Полный поезд уходит, и прибывает следующий по расписанию.
• Его поезда ещё нет? Пассажир ждёт на скамейке. Если скамейка заполнится, станция встанет!
• Думайте наперёд: сначала отправляйте тех, чей поезд придёт раньше.

ОСОБЕННОСТИ
• 700 уровней на 35 линиях метро: от лёгкой разминки до сверхсложных головоломок
• Вторые волны пассажиров и турникеты, которые открываются, когда уйдёт достаточно поездов
• Бустеры для трудных моментов: Отмена, Подсказка, дополнительная Платформа и Перемешать
• Собирайте звёзды, открывайте Звёздный сундук и получайте Ежедневный подарок
• Уютные 3D-станции, расслабляющая музыка и приятные отправления
• Языки игры: английский, турецкий, немецкий, французский, испанский, португальский и итальянский
• Аккаунт не нужен

Passenger Pop — бесплатная игра. В ней есть реклама и необязательные встроенные покупки: наборы монет, комплекты, разовый Стартовый набор и Отключение рекламы.""",
    ),
    "uk": dict(
        name="Passenger Pop: Потяги",
        subtitle="Сортування за кольором у метро",
        promotionalText="Година пік! Відправляйте пасажирів у потяги їхнього кольору, плануйте за розкладом і пройдіть 700 затишних рівнів у метро.",
        keywords="пасажири,станція,сортування,колір,головоломка,логіка,мозок,казуальна,офлайн,черга,перон,гра",
        description="""У метро година пік! Пасажири в різнокольорових шапках заповнили платформи, а кожен потяг бере лише пасажирів свого кольору. Торкніться пасажира, щоб він сів у потяг, нехай інші зачекають на лаві, і не дайте станції зупинитися.

ЯК ГРАТИ
• Торкніться пасажира: він сяде в потяг свого кольору.
• Повний потяг вирушає, і прибуває наступний за розкладом.
• Його потяга ще немає? Пасажир чекає на лаві. Якщо лава заповниться, станція зупиниться!
• Думайте наперед: спершу відправляйте тих, чий потяг прийде раніше.

ОСОБЛИВОСТІ
• 700 рівнів на 35 лініях метро: від легкої розминки до надскладних головоломок
• Другі хвилі пасажирів і турнікети, що відчиняються, коли поїде достатньо потягів
• Бустери для складних моментів: Скасувати, Підказка, додаткова Платформа і Перемішати
• Збирайте зірки, відкривайте Зоряну скриню й отримуйте Щоденний подарунок
• Затишні 3D-станції, розслаблювальна музика й приємні відправлення
• Мови гри: англійська, турецька, німецька, французька, іспанська, португальська та італійська
• Обліковий запис не потрібен

Passenger Pop — безкоштовна гра. Вона містить рекламу та необов’язкові вбудовані покупки: набори монет, комплекти, одноразовий Стартовий набір і Вимкнення реклами.""",
    ),
    "ar-SA": dict(
        name="Passenger Pop: لغز القطارات",
        subtitle="فرز الألوان في المترو",
        promotionalText="ساعة الذروة بدأت! أرسل كل راكب إلى قطار لونه، وخطط مسبقًا بجدول المواعيد، وأكمل 700 مرحلة ممتعة في المترو.",
        keywords="ركاب,محطة,فرز,ترتيب,ألوان,ذكاء,منطق,ألغاز,بدون إنترنت,طابور,رصيف,لعبة",
        description="""ساعة الذروة في المترو! ركاب بقبعات ملونة يملؤون الأرصفة، وكل قطار لا يأخذ إلا ركاب لونه. انقر على راكب ليصعد إلى القطار، ودع الآخرين ينتظرون على المقعد، وحافظ على حركة المحطة.

طريقة اللعب
• انقر على راكب: يصعد إلى قطار لونه.
• يغادر القطار الممتلئ ويصل القطار التالي حسب جدول المواعيد.
• لم يصل قطاره بعد؟ ينتظر على المقعد. إذا امتلأ المقعد تتوقف المحطة!
• خطط مسبقًا: أرسل أولًا الركاب الذين يصل قطارهم أولًا.

المزايا
• 700 مرحلة على 35 خط مترو، من الإحماء السهل إلى الألغاز الصعبة جدًا
• موجات ثانية من الركاب وبوابات دوارة تُفتح بعد مغادرة عدد كافٍ من القطارات
• معززات للحظات الصعبة: تراجع وتلميح ورصيف إضافي وخلط
• اجمع النجوم لفتح صندوق النجوم واحصل على الهدية اليومية
• محطات ثلاثية الأبعاد دافئة وموسيقى هادئة ومغادرات ممتعة
• لغات اللعبة: الإنجليزية والتركية والألمانية والفرنسية والإسبانية والبرتغالية والإيطالية
• لا حاجة إلى حساب

Passenger Pop مجانية. تحتوي على إعلانات وعمليات شراء اختيارية داخل التطبيق: حزم عملات وحزم مجمّعة وحزمة بداية لمرة واحدة وإزالة الإعلانات.""",
    ),
}


def english_page(en, colour):
    """en-GB/en-CA/en-AU copy en-US, with the subtitle in the spelling those stores use."""
    page = dict(en)
    if colour:
        page["subtitle"] = en["subtitle"].replace("Color", "Colour")
    return page


def main():
    with open(LISTING, encoding="utf-8") as f:
        listing = json.load(f)
    locales = listing["locales"]

    # The hand-written pages: replace the old last paragraph with the 1.0.1 shop.
    for loc, money in MONEY.items():
        text = locales[loc]["description"].rstrip()
        head, _, _ = text.rpartition("\n\n")
        locales[loc]["description"] = head + "\n\n" + money

    en = locales["en-US"]
    for loc in ("en-GB", "en-CA", "en-AU"):
        T[loc] = english_page(en, colour=True)

    limits = {"name": 30, "subtitle": 30, "promotionalText": 170, "keywords": 100, "description": 4000}
    bad = []
    for loc, v in list(T.items()) + [(k, locales[k]) for k in MONEY]:
        for k, m in limits.items():
            if len(v[k]) > m:
                bad.append(f"{loc} {k} {len(v[k])}>{m}")
        if " ," in v["keywords"] or ", " in v["keywords"]:
            bad.append(f"{loc} keywords have spaces around commas")
    if bad:
        raise SystemExit("\n".join(bad))

    for loc, v in T.items():
        locales[loc] = {k: v[k] for k in ("name", "subtitle", "promotionalText", "keywords", "description")}
    for loc, text in WHATS_NEW.items():
        if len(text) > 4000:
            raise SystemExit(loc + " whatsNew too long")
        locales[loc]["whatsNew"] = text
    missing = set(locales) - set(WHATS_NEW)
    if missing:
        raise SystemExit("no whatsNew for " + ", ".join(sorted(missing)))

    listing["_note"] = listing["_note"].split(" Store-only locales:")[0] + (
        " Store-only locales: es-MX, nl-NL, ja, ko, id, th, vi, ru, uk, ar-SA, en-GB, en-CA, en-AU are store pages"
        " only (their descriptions name the game's 7 languages); text from Tools/store/translations.py.")
    with open(LISTING, "w", encoding="utf-8") as f:
        json.dump(listing, f, indent=2, ensure_ascii=False)
        f.write("\n")
    print("ok", len(locales), "locales")
    for loc, v in locales.items():
        print(f"  {loc:6} name {len(v['name']):2} sub {len(v['subtitle']):2} promo {len(v['promotionalText']):3}"
              f" kw {len(v['keywords']):3} desc {len(v['description']):4}")


if __name__ == "__main__":
    main()
