<!-- English text 466247778359. Warning: Advarsel -->
*Oversat fra engelsk. Hvis noget er uklart, så se den [engelske version](https://steamcommunity.com/sharedfiles/filedetails/changelog/3861838116?l=english).*

RimFactory Evolved 1.1.0

## Arme fylder op, bånd går gennem vægge, og lagre venter

Arme kan holde en maskine forsynet, og bånd kan føres gennem en færdig base. Når du nedriver en lagerenhed, bliver indholdet som standard ikke længere ødelagt.

> [!WARNING]
> Koloniens slagteregler beskytter ikke trænede dyr. Tjek grænserne, før du slår reglerne til i et slagteri.

### Det vigtigste

**Fast beholdning ved maskinen**\
En overførselsarm (transfer arm) kan fylde op til et valgt antal af hver genstand dér, hvor den lægger dem, og så stoppe. Den kan for eksempel holde 20 af en ingrediens klar ved en maskine. Vælg ”Keep stocked” i ”Arm settings”, eller ”Batches”, hvis den skal flytte et bestemt antal ad gangen. [Læs mere](https://github.com/umanamente/rimfactory-evolved/blob/v1.1.0/Docs/Gamers/Devices/Logistics/TransferArms/README.md)

**Bånd forbi forhindringer**\
Træk et transportbånd (conveyor belt) gennem en væg eller ind under en maskine eller et andet bånd og hen til et frit felt. Spillet planlægger selv vægbåndet eller tunnelen. Udgrav naturlig klippe først, og slut strøm til linjen efter en tunnel. [Læs mere](https://github.com/umanamente/rimfactory-evolved/blob/v1.1.0/Docs/Gamers/Devices/Logistics/Conveyors/README.md)

**Lageret venter på dit valg**\
Når du vil nedrive, pakke eller flytte en lagerenhed, begynder arbejdet nu først, når den er tom. Peg på pausetegnet over den, og vælg, om du vil vente, lægge genstandene ud omkring den eller ødelægge dem. [Læs mere](https://github.com/umanamente/rimfactory-evolved/blob/v1.1.0/Docs/Gamers/Devices/Storage/README.md)

### Også nyt

- **Det digitale kølelager** (refrigerated digital storage unit) og I/O-porten med køling (fridge I/O port) holder nu deres genstande kolde uden et køleskabsmod.

- **Transportbånd** kan samle et valgt antal eller en fuld stak med ”Batch”. Som standard kører en ufuldstændig stak videre, når der ikke er kommet nye genstande i 10 sekunder.

- **Slagterier** (slaughterhouse) viser, hvor mange dyr du har, og kan følge koloniens grænser for automatisk slagtning. Det vælger du under ”Slaughter”.

- **Byggekurerer og byggekaravaner** (construction courier, construction caravan) kan hente materialer fra et arkivlager (archival storage unit). Forbind det under ”Links”.

- **Genstande på bånd og i arkivlagre** tæller nu med i ressourcelisten. Ordrer med ”gør indtil du har X” tæller også genstande på bånd med. Kolonister skal stadig bruge en port for at få fat i genstande i arkivlagre.

- **Bor** kan markere nye klumper til transport. Slå ”Haul chunks” til på et sneglebor (auger drill), et pulsbor Mk.I (pulse drill Mk.I) eller et plasmabor (plasma drill).

- **Kværnen til næringspasta** fra Vanilla Nutrient Paste Expanded tager nu mad fra smarte fødetragte (smart hopper) og fra I/O-porte i output-tilstand.

### Rettet

- **Gravships** beholder deres lagerenheder og last, når du gemmer under flyvningen, indlæser spillet og lander.

- **Kolonister** kunne før komme til at sulte, fordi deres måltid lå ved en avanceret I/O-port (advanced I/O port), de ikke kunne nå. Det sker ikke længere.

- **Porte** beholder deres forbindelser, også når deres lagerenhed er på et andet kort.

- **Ordrer** kan bruge en lagerenhed, der er muret inde, gennem en avanceret I/O-port, når ”Toggle the Advanced IO CanReach Patch” er slået til. Indstillingen er som standard slået fra.

- **Ordrer med et målantal** tæller ikke længere produkter inde i en montagemaskine (assembler) to gange.

- **Arkivlagre** skal have strøm for at tage imod leveringer og indgå i handel. Leveringer kræver også, at der er plads, og at kolonister kan komme til.

- **Sølv** i lagerenheder med strøm bliver nu brugt, når du betaler for tjenester.

- **Porte i output-tilstand** udleverer nu nedpakkede bygninger fra et digitalt lager (digital storage unit).

- **Store arkivlagre** sløver spillet mindre end før. Spillet tjekker ikke længere hver eneste stak hele tiden.

### Værd at vide

- **Arme og maskiner med en grænse**, men uden en zone, stopper måske tidligere end før, fordi genstande på bånd og i arkivlagre nu tæller med. Det kan du slå fra i modindstillingerne.

- Slå ”Unload storage units before deconstruction” til i modindstillingerne, hvis du vil springe valget over. Indstillingen erstatter den gamle mulighed for at beholde genstandene.

- Knappen ”Extraction” på overførselsarme hedder nu ”Arm settings”. Arme i ældre gemte spil beholder deres valg.
