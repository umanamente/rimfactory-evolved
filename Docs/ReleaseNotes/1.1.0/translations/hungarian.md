<!-- English text 466247778359. Warning: Figyelem -->
*Angolból fordítva. Ha valami nem érthető, nézd meg az [angol változatot](https://steamcommunity.com/sharedfiles/filedetails/changelog/3861838116?l=english).*

RimFactory Evolved 1.1.0

## A karok készletet tartanak, a szalagok átmennek a falon, a raktár megvár

A karok készletet tarthatnak egy gép mellett, a szalagok pedig egy kész bázison is átvezethetők. Ha lebontasz egy raktárat, a tartalma alapból már nem semmisül meg.

> [!WARNING]
> A kolónia vágási szabályai nem védik a betanított állatokat. Nézd át a korlátokat, mielőtt egy vágóhídon bekapcsolod ezeket a szabályokat.

### Fő újdonságok

**Készlet a gép mellett**\
Az átrakókar (transfer arm) minden tárgyból a megadott darabszámig tudja feltölteni a kimenetét, aztán megáll. Például 20 darabot tart egy alapanyagból a gépnél. Ehhez válaszd az „Arm settings” ablakban a „Keep stocked” módot. Ha inkább azt szeretnéd, hogy egyszerre mindig megadott darabszámot vigyen, válaszd a „Batches” módot. [Bővebben](https://github.com/umanamente/rimfactory-evolved/blob/v1.1.0/Docs/Gamers/Devices/Logistics/TransferArms/README.md)

**Szalagok az akadályokon át**\
Húzd a szalagot egy falon át, vagy egy gép, illetve egy másik szalag alatt egy szabad mezőig. A játék megtervezi a fali szalagot vagy az alagutat. A természetes sziklát előbb bányászd ki, az alagút utáni szakaszt pedig kösd rá az áramra. [Bővebben](https://github.com/umanamente/rimfactory-evolved/blob/v1.1.0/Docs/Gamers/Devices/Logistics/Conveyors/README.md)

**A raktár megvárja a döntésed**\
Ha lebontasz, becsomagolsz vagy áthelyezel egy raktárat, a művelet mostantól megvárja, hogy a raktár kiürüljön. Vidd az egeret a raktár fölötti szünetjelre, és döntsd el, hogy vársz, kipakolod a tárgyakat a raktár köré, vagy megsemmisíted őket. [Bővebben](https://github.com/umanamente/rimfactory-evolved/blob/v1.1.0/Docs/Gamers/Devices/Storage/README.md)

### További újdonságok

- **A hűtött digitális raktár** (refrigerated digital storage unit) és a hűtött I/O port (fridge I/O port) már külön hűtős mod nélkül is hűti a benne lévő tárgyakat.

- **A szalagok** össze tudnak gyűjteni egy megadott mennyiséget vagy egy teljes köteget. Ezt a „Batch” gombbal állíthatod be. A hiányos köteg alapból akkor indul tovább, ha 10 másodpercig nem érkezik új tárgy.

- **A vágóhidak** (slaughterhouse) mutatják, hány állatod van, és követni tudják a kolónia automatikus vágási korlátait. Ezt a „Slaughter” fülön választhatod ki.

- **Az építőfutárok és az építőkaravánok** (construction courier, construction caravan) archív raktárból (archival storage unit) is vihetnek anyagot. A raktárat a „Links” fülön kösd hozzájuk.

- **A szalagokon és az archív raktárakban lévő tárgyak** mostantól beleszámítanak a nyersanyaglistába. Az „addig, amíg nincs meg X” típusú rendelések a szalagokon lévő tárgyakat is számolják. Az archív raktárban lévő tárgyakhoz a gyarmatosoknak továbbra is port kell.

- **A fúrók** elszállításra tudják jelölni az új kő- és salakdarabokat. Kapcsold be a „Haul chunks” gombot egy csigafúrón (auger drill), Mk.I impulzusfúrón (pulse drill Mk.I) vagy plazmafúrón (plasma drill).

- **A Vanilla Nutrient Paste Expanded pasztadarálója** okos adagolóból (smart hopper) és kimeneti módba állított I/O portból is ki tudja venni az ételt.

### Javítások

- **A gravitációs hajók** raktárai és rakománya is megmarad, ha repülés közben mentesz, betöltöd a játékot, majd leszállsz.

- **A gyarmatosok** már nem éheznek amiatt, hogy az ételük egy olyan fejlett I/O portnál vár, amelyet nem érnek el.

- **A portok** akkor is megtartják a kapcsolataikat, amikor a raktáruk egy másik térképen van.

- **A rendelések** az elfalazott raktárat is elérhetik egy fejlett I/O porton (advanced I/O port) keresztül, ha bekapcsolod a „Toggle the Advanced IO CanReach Patch” beállítást. Ez alapból ki van kapcsolva.

- **A célszámhoz kötött rendelések** már nem számolják kétszer az összeszerelőben lévő termékeket.

- **Az archív raktárakba** csak akkor lehet szállítani, és a tartalmukkal csak akkor lehet kereskedni, ha van áramuk. A szállításhoz szabad hely is kell, és a gyarmatosoknak el kell érniük a raktárat.

- **Az ezüsttel** mostantól akkor is kifizetheted a szolgáltatásokat, ha árammal ellátott raktárban van.

- **A kimeneti portok** mostantól a becsomagolt épületeket is kiadják a digitális raktárból.

- **A nagy archív raktárak** kevésbé lassítják a játékot. A játék már nem ellenőrzi folyton az összes köteget.

### Jó tudni

- **A korláttal beállított karok és gépek** hamarabb leállhatnak, ha nincs hozzájuk zóna megadva, mert a szalagokon és az archív raktárakban lévő tárgyak is beleszámítanak. Ezt a mod beállításaiban kikapcsolhatod.

- Ha nem szeretnél minden alkalommal dönteni, kapcsold be a mod beállításaiban az „Unload storage units before deconstruction” opciót. Ez váltja fel a régi opciót, amely megtartotta a tárgyakat.

- Az átrakókarok „Extraction” gombjának mostantól „Arm settings” a neve. A régebbi mentésekben a karok megtartják a korábbi beállításukat.
