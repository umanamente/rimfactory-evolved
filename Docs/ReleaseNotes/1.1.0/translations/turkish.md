<!-- English text 466247778359. Warning: Uyarı -->
*İngilizceden çevrilmiştir. Anlaşılmayan bir yer varsa [İngilizce sürüme](https://steamcommunity.com/sharedfiles/filedetails/changelog/3861838116?l=english) bakın.*

RimFactory Evolved 1.1.0

## Kollar stok tutuyor, bantlar duvarları aşıyor, depolar bekliyor

Kollar makinelerin stokunu tamamlayabiliyor, bantlar da bitmiş bir üssün içinden geçebiliyor. Bir depoyu sökmek artık varsayılan olarak içindekileri yok etmiyor.

> [!WARNING]
> Koloninin kesim kuralları eğitilmiş hayvanları korumaz. Bu kuralları bir mezbahada açmadan önce sınırları kontrol edin.

### Öne çıkanlar

**Makinenin yanında stok**\
Aktarma kolu (transfer arm), çıkışındaki her eşyayı seçtiğiniz sayıya tamamlayıp durabiliyor. Örneğin bir makinenin yanında bir malzemeden hep 20 tane bulunduruyor. Bunun için “Arm settings” penceresinde “Keep stocked” seçeneğini seçin. Her seferinde belirli sayıda eşya taşıtmak isterseniz “Batches” seçeneğini kullanın. [Devamını oku](https://github.com/umanamente/rimfactory-evolved/blob/v1.1.0/Docs/Gamers/Devices/Logistics/TransferArms/README.md)

**Engelleri aşan bantlar**\
Bandı bir duvarın içinden, bir makinenin ya da başka bir bandın altından geçirip boş bir hücreye sürükleyin. Duvar bandını veya tüneli oyun planlar. Önce doğal kayayı kazın, tünelden sonraki hattı da elektriğe bağlayın. [Devamını oku](https://github.com/umanamente/rimfactory-evolved/blob/v1.1.0/Docs/Gamers/Devices/Logistics/Conveyors/README.md)

**Depolar sizin seçiminizi bekliyor**\
Bir depoyu sökme, paketleme veya taşıma işi artık depo boşalana kadar bekliyor. Fareyle deponun üstündeki duraklatma işaretinin üzerine gelin. Beklemeyi, eşyaları deponun çevresine boşaltmayı ya da yok etmeyi seçebilirsiniz. [Devamını oku](https://github.com/umanamente/rimfactory-evolved/blob/v1.1.0/Docs/Gamers/Devices/Storage/README.md)

### Diğer yenilikler

- **Soğutmalı dijital depo** (refrigerated digital storage unit) ve soğutmalı G/Ç portu (fridge I/O port) artık buzdolabı moduna gerek kalmadan eşyaları soğutuyor.

- **Bantlar**, “Batch” ile seçtiğiniz miktarı ya da tam bir istifi biriktirebiliyor. Varsayılan ayarda, 10 saniye boyunca yeni eşya gelmezse eksik istif yola çıkıyor.

- **Mezbahalar** (slaughterhouse) kaç hayvanınız olduğunu gösteriyor ve koloninin otomatik kesim sınırlarına uyabiliyor. Seçimi “Slaughter” sekmesinde yapın.

- **İnşaat kuryeleri ve inşaat kervanları** (construction courier, construction caravan) arşiv deposundan (archival storage unit) malzeme alabiliyor. Depoyu “Links” sekmesinde bağlayın.

- **Bantlardaki ve arşiv depolarındaki eşyalar** artık kaynak listesinde sayılıyor. “X tane oluncaya kadar yap” siparişleri bantları da sayıyor. Kolonicilerin arşiv deposundaki eşyaları alması için hâlâ bir port gerekiyor.

- **Matkaplar**, çıkardıkları yeni yığınları taşınmak üzere işaretleyebiliyor. Burgulu matkapta (auger drill), darbeli matkap Mk.I’de (pulse drill Mk.I) veya plazma matkabında (plasma drill) “Haul chunks” düğmesini açın.

- **Vanilla Nutrient Paste Expanded modundaki macun öğütücü** artık akıllı besleyicilerden (smart hopper) ve çıkış modundaki G/Ç portlarından yiyecek alıyor.

### Düzeltilenler

- **Gravgemiler**, uçuş sırasında kaydedip oyunu yükledikten sonra iniş yaptığınızda artık depolarını ve kargolarını koruyor.

- **Koloniciler**, yemekleri ulaşamadıkları bir gelişmiş G/Ç portunda (advanced I/O port) beklediği için artık aç kalmıyor.

- **Portlar**, depoları başka bir haritadayken artık bağlantılarını koruyor.

- **Siparişler**, “Toggle the Advanced IO CanReach Patch” açıkken duvarlarla kapatılmış bir depoyu gelişmiş G/Ç portu üzerinden kullanabiliyor. Bu seçenek varsayılan olarak kapalı.

- **Hedef sayısı olan siparişler**, montaj makinesinin içindeki ürünleri artık iki kez saymıyor.

- **Arşiv depoları** yalnızca elektrik varken teslimat alıyor ve ticarette kullanılabiliyor. Teslimat için depoda yer olması ve kolonicilerin depoya ulaşabilmesi de gerekiyor.

- **Elektriği olan depolardaki gümüş** artık hizmetlerin ödemesinde kullanılıyor.

- **Çıkış portları** artık dijital depodaki (digital storage unit) paketlenmiş binaları da veriyor.

- **Büyük arşiv depoları** oyunu daha az yavaşlatıyor. Oyun artık her istifi sürekli kontrol etmiyor.

### Bilmekte fayda var

- **Sınır koyduğunuz kollar ve makineler**, bölge seçilmemişse daha erken durabilir. Çünkü artık bantlardaki ve arşiv depolarındaki eşyalar da sayılıyor. Bunu mod ayarlarından kapatabilirsiniz.

- Depoyu sökerken seçim yapmak istemiyorsanız mod ayarlarında “Unload storage units before deconstruction” seçeneğini açın. Bu ayar, eşyaları korumaya yarayan eski seçeneğin yerini aldı.

- Aktarma kollarındaki “Extraction” düğmesinin adı artık “Arm settings”. Eski kayıtlardaki kollar seçimlerini koruyor.
