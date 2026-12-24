<!-- English text 466247778359. Warning: Advarsel -->
*Oversatt fra engelsk. Hvis noe er uklart, kan du se den [engelske versjonen](https://steamcommunity.com/sharedfiles/filedetails/changelog/3861838116?l=english).*

RimFactory Evolved 1.1.0

## Armer fyller på, bånd krysser vegger, og lageret venter

Armer kan holde en maskin forsynt, og bånd kan gå tvers gjennom en ferdig base. Når du demonterer et lager, blir innholdet ikke lenger ødelagt som standard.

> [!WARNING]
> Koloniens slakteregler beskytter ikke trente dyr. Sjekk grensene før du slår på disse reglene i et slakteri.

### Høydepunkter

**Fast beholdning ved maskinen**\
En overføringsarm (transfer arm) kan etterfylle stedet der den legger fra seg gjenstander, opp til et valgt antall av hver type, og så stoppe. Den kan for eksempel holde 20 av en ingrediens klare ved en maskin. Velg «Keep stocked» i «Arm settings», eller «Batches» for å flytte et valgt antall om gangen. [Les mer](https://github.com/umanamente/rimfactory-evolved/blob/v1.1.0/Docs/Gamers/Devices/Logistics/TransferArms/README.md)

**Bånd forbi hindringer**\
Dra et bånd gjennom en vegg, eller under en maskin eller et annet bånd, til en ledig rute. Spillet planlegger veggbåndet eller tunnelen. Hugg ut naturlig stein først, og koble båndene etter en tunnel til strøm. [Les mer](https://github.com/umanamente/rimfactory-evolved/blob/v1.1.0/Docs/Gamers/Devices/Logistics/Conveyors/README.md)

**Lageret venter på valget ditt**\
Når du demonterer, pakker ned eller flytter et lager, venter jobben nå til lageret er tomt. Pek på pauseskiltet over det for å velge om du vil vente, legge ut gjenstandene rundt lageret eller ødelegge dem. [Les mer](https://github.com/umanamente/rimfactory-evolved/blob/v1.1.0/Docs/Gamers/Devices/Storage/README.md)

### Også nytt

- **Det digitale kjølelageret** (refrigerated digital storage unit) og den kjølte I/O-porten (fridge I/O port) kjøler nå gjenstandene sine uten en kjøleskapsmod.

- **Transportbånd** kan samle opp et valgt antall eller en full stabel med «Batch». Som standard går en ufullstendig stabel videre etter 10 sekunder uten nye gjenstander.

- **Slakterier** (slaughterhouse) viser hvor mange dyr du har, og kan følge koloniens grenser for automatisk slakting. Det velger du under «Slaughter».

- **Byggekurerer og byggekaravaner** (construction courier og construction caravan) kan hente materialer fra et arkivlager (archival storage unit). Koble det til under «Links».

- **Gjenstander på bånd og i arkivlagre** telles nå med i ressurslisten. Oppgaver med «gjør til du har X» teller også med det som ligger på bånd. Kolonistene trenger fortsatt en port for å få tak i gjenstander i arkivlagre.

- **Borene** kan merke nye brokker for frakting. Slå på «Haul chunks» på et skruebor (auger drill), et pulsbor Mk.I (pulse drill Mk.I) eller et plasmabor (plasma drill).

- **Kvernen for næringspasta** i Vanilla Nutrient Paste Expanded tar mat fra smarte trakter (smart hopper) og fra I/O-porter i utgangsmodus.

### Rettet

- **Gravitasjonsskip** beholder lagrene og lasten sin når du lagrer spillet under flyging, laster det inn igjen og lander.

- **Kolonister** går ikke lenger sultne fordi måltidet deres venter ved en avansert I/O-port de ikke kan nå.

- **Porter** beholder koblingene sine mens lageret deres er på et annet kart.

- **Oppgaver** kan bruke et innemurt lager gjennom en avansert I/O-port (advanced I/O port) når «Toggle the Advanced IO CanReach Patch» er på. Innstillingen er av som standard.

- **Oppgaver med et målantall** teller ikke lenger produkter inne i en monteringsmaskin to ganger.

- **Arkivlagre** kan bare ta imot leveranser og brukes til handel når de har strøm. Leveranser krever også at det er plass, og at kolonistene kommer til.

- **Sølv** i lagre med strøm brukes nå til å betale for tjenester.

- **Utgangsporter** gir nå ut nedpakkede bygninger fra et digitalt lager.

- **Store arkivlagre** gjør ikke spillet like tregt som før. Spillet sjekker ikke lenger hver eneste stabel hele tiden.

### Greit å vite

- **Armer og maskiner med en grense**, men uten sone, kan stoppe tidligere enn før, fordi gjenstander på bånd og i arkivlagre nå telles med. Du kan slå av dette i modinnstillingene.

- Slå på «Unload storage units before deconstruction» i modinnstillingene hvis du vil slippe å velge. Innstillingen erstatter det gamle alternativet for å beholde gjenstander.

- Knappen «Extraction» på overføringsarmer heter nå «Arm settings». Armer i eldre lagrede spill beholder valget sitt.
