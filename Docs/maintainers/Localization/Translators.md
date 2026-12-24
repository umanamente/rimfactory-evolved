# Translation guide

Use the English `Translators:` XML comments for context and do not translate the comments or change keys. English `Keyed` files hold runtime text. Most English definition text lives directly in `Defs` or `Patches`; `DefInjected` values in other languages refer to those fields.

Translate player-facing values only. Keep named placeholders, format arguments, line breaks, rich-text tags, proper names, archive identifiers and physical units. Match vanilla RimWorld terminology for quality, bills (production work orders), hauling and forbidding items. Short labels should remain readable in their actual widgets.

For conditional add-ons, the English Defs may belong to the external dependency. The notes below cover those fields without redistributing or modifying the external source.

## Terminology

- **Assembler** is an automated crafting machine. **Recipe database** is the portable device that learns recipes from worktables and shares them with assemblers.
- **Bill** is a production work order. **Recipe** specifies how a product is crafted. **Queue** lists work orders; a **cycle** is one execution.
- **Conveyor belt** moves physical items. **Splitter** routes one incoming flow into multiple output paths. **Puller** extracts items from storage, a different action from mining.
- **Digital storage unit (DSU)** stores physical item stacks. **I/O port** is a remote physical-item input/output connection to storage. A **stack** is a group of items, while a **unit** counts individual items.
- **Forbid** uses RimWorld’s item prohibition flag for colonists. **Reservation** is an active pawn/machine claim on an item or slot.
- **Wagon** is a self-propelled construction-supply cargo vehicle; **dispatch** means sending it toward a demand site. **Cargo slot** is a stack-holding space.
- **EMC** is the gameplay resource abbreviation. Literal paperclips are retained in the mock scientific archive. **Ordo Historia** is a proper fictional archive name.
- **S.A.L.** and **Project RimFactory Revived** are proper identifiers/names. Preserve contributor usernames and Thornsworth’s name.

## External DefInjected fields

### Drones

- `ResearchProjectDef/PRFCaretakerDrones.label` — Research project name appearing in the tech tree; unlocks the caretaker drone station building.
- `ResearchProjectDef/PRFCaretakerDrones.description` — Research description detailing the benefits and capabilities of caretaker drones, including hauling, basic work, cleaning, fire suppression, and module crafting at a robotic machining table.
- `ResearchProjectDef/PRFConstructionDrones.label` — Research label for unlocking construction drones via the tech tree.
- `ResearchProjectDef/PRFConstructionDrones.description` — Description explaining that construction drones can build structures and mine resources.
- `ResearchProjectDef/PRFGrowingDrones.label` — Research name for the growing drone technology in the research tree.
- `ResearchProjectDef/PRFGrowingDrones.description` — Description noting that growing drones handle sowing, harvesting, cutting plants, and lack a range unlike cultivators.
- `ThingDef/CaretakerDroneStation.label` — Label of the building where caretaker drones are stored and activated.
- `ThingDef/CaretakerDroneStation.description` — Building description indicating capacity (up to 20), functions (hauling, cleaning, fire suppression), power consumption, and typical single‑unit requirement.
- `ThingDef/ConstructionDroneStation.label` — Label for the construction drone station building.
- `ThingDef/ConstructionDroneStation.description` — Description noting capacity, mining and construction abilities, power usage, and usual single‑unit need.
- `ThingDef/GrowingDroneStation.label` — Building label, "Wild plant collector." The internal name is historical; refer to collection of wild vegetation.
- `ThingDef/GrowingDroneStation.description` — Station description highlighting capacity, tree/plant cutting capability, power consumption, and typical single‑unit use.
- `ThingDef/WarDroneStation.label` — Label for the war helper drone station building.
- `ThingDef/WarDroneStation.description` — Description explaining that this station houses drones ready to assist during panic, capable of fire suppression, refueling mortars, and (with patches) rescuing or capturing fallen pawns; they do not engage in combat.

### Insanity

The `ArchoMake*` recipes appear as production work orders at the robotic machining table. Use the names of the corresponding items from the target language's RimWorld catalog, inflected as required. A few vanilla Finnish item labels are unfinished (`TODO`); use descriptive Finnish names in those cases. The `MakePaperclips*` recipes belong to the Energy Condenser. Their legacy identifiers refer to paperclips, while their output is EMC energy cubes.

- `RecipeDef/ArchoMakePsychicInsanityLance.label` — Production order for a psychic insanity lance, an artifact that induces berserk behavior.
- `RecipeDef/ArchoMakePsychicInsanityLance.description` — Recipe card description detailing the creation of the psychic insanity lance.
- `RecipeDef/ArchoMakePsychicInsanityLance.jobString` — Job string shown while a pawn is crafting the psychic insanity lance.
- `RecipeDef/ArchoMakePsychicShockLance.label` — Label shown on the recipe button for crafting a psychic shock lance.
- `RecipeDef/ArchoMakePsychicShockLance.description` — Description appears in the recipe details panel when viewing the psychic shock lance recipe.
- `RecipeDef/ArchoMakePsychicShockLance.jobString` — Job string displayed while a pawn is actively building the psychic shock lance.
- `RecipeDef/ArchoMakePsychicAnimalPulser.label` — Recipe label for creating a psychic animal pulser.
- `RecipeDef/ArchoMakePsychicAnimalPulser.description` — Detail text shown in the recipe card for the psychic animal pulser.
- `RecipeDef/ArchoMakePsychicAnimalPulser.jobString` — Ongoing job description when a pawn constructs the psychic animal pulser.
- `RecipeDef/ArchoMakePsychicSoothePulser.label` — Label for the recipe that produces a psychic soothe pulser, visible in the crafting UI.
- `RecipeDef/ArchoMakePsychicSoothePulser.description` — Description displayed on the recipe card for the soothing psychic pulser.
- `RecipeDef/ArchoMakePsychicSoothePulser.jobString` — Job string shown during construction of the psychic soothe pulser.
- `RecipeDef/ArchoMakePsychicEmanator.label` — Recipe label for making a psychic emanator.
- `RecipeDef/ArchoMakePsychicEmanator.description` — Detail text shown when inspecting the psychic emanator recipe.
- `RecipeDef/ArchoMakePsychicEmanator.jobString` — Job string used while building the psychic emanator.
- `RecipeDef/ArchoMakeMechSerumHealer.label` — Label for crafting a healer mech serum, seen on the recipe button and bill list.
- `RecipeDef/ArchoMakeMechSerumHealer.description` — Description shown in the recipe card for the healer mech serum.
- `RecipeDef/ArchoMakeMechSerumHealer.jobString` — Job string displayed during construction of the healer mech serum.
- `RecipeDef/ArchoMakeMechSerumResurrector.label` — Recipe label for creating a resurrector mech serum.
- `RecipeDef/ArchoMakeMechSerumResurrector.description` — Detail text shown when viewing the resurrector mech serum recipe.
- `RecipeDef/ArchoMakeMechSerumResurrector.jobString` — Job string shown while building the resurrector mech serum.
- `RecipeDef/ArchoMakeVanometricPowerCell.label` — Label for making a vanometric power cell, appears on the recipe button and bills.
- `RecipeDef/ArchoMakeVanometricPowerCell.description` — Description displayed on the recipe card for the vanometric power cell.
- `RecipeDef/ArchoMakeVanometricPowerCell.jobString` — Job string used during construction of the vanometric power cell.
- `RecipeDef/ArchoMakeInfiniteChemreactor.label` — Recipe label for an infinite chemreactor.
- `RecipeDef/ArchoMakeInfiniteChemreactor.description` — Detail text shown when inspecting the infinite chemreactor recipe.
- `RecipeDef/ArchoMakeInfiniteChemreactor.jobString` — Job string displayed while a pawn is building the infinite chemreactor.
- `RecipeDef/PRFFuseXAndYCOmposite.label` — Robotic machining table recipe combining X-Composite and Y-Composite with volatite to produce 40 units of Z-Composite.
- `RecipeDef/PRFFuseXAndYCOmposite.description` — Describes the recipe’s output and required inputs for the lab bill; appears in the recipe tooltip when selecting the job.
- `RecipeDef/PRFFuseXAndYCOmposite.jobString` — Displayed during the production process to indicate that the colonist is creating Z‑Composite.
- `RecipeDef/MakePaperclips.label` — Energy Condenser bill for processing 1 item into EMC.
- `RecipeDef/MakePaperclips.description` — Tooltip explaining that one item is processed at once, with an option for small volume processing of 10 items; appears when hovering over the bill.
- `RecipeDef/MakePaperclips.jobString` — Ongoing job string shown while the colonist is turning an item into EMC.
- `RecipeDef/MakePaperclipsTake10Items.label` — Energy Condenser bill for processing 10 items into EMC in one batch.
- `RecipeDef/MakePaperclipsTake10Items.description` — Tooltip indicating that ten items are processed together, with small‑volume option of 100 items; appears when hovering over the bill.
- `RecipeDef/MakePaperclipsTake10Items.jobString` — Job string shown while processing ten items into EMC.
- `RecipeDef/MakePaperclipsTake75Items.label` — Energy Condenser bill for processing 75 items into EMC in one batch.
- `RecipeDef/MakePaperclipsTake75Items.description` — Tooltip explaining that seventy‑five items are processed together, with small‑volume option of 750 items; appears when hovering over the bill.
- `RecipeDef/MakePaperclipsTake75Items.jobString` — Job string shown while processing seventy‑five items into EMC.
- `RecipeDef/MakeAIPersonaCoreFromWeakAIChips.label` — Bill label for fusing ten weak AI chips into an AI persona core; displayed on the bench as a work order.
- `RecipeDef/MakeAIPersonaCoreFromWeakAIChips.description` — Tooltip describing that ten weak AI chips are combined to produce one AI persona core; appears when hovering over the bill.
- `RecipeDef/MakeAIPersonaCoreFromWeakAIChips.jobString` — Job string shown while creating an AI persona core from weak AI chips.
- `ResearchProjectDef/PRFQuantumComputing.label` — Research project title shown in the research tree and on the research bench; indicates a new area of study.
- `ResearchProjectDef/PRFQuantumComputing.description` — Description displayed under the Quantum Computing research node, explaining its purpose and linking requirement to the Hi‑tech bench.
- `ResearchProjectDef/PRFAtomicReconstruction.label` — Research project title for Atomic Reconstruction, shown in the research tree and bench.
- `ResearchProjectDef/PRFAtomicReconstruction.description` — Tooltip shown when selecting the Atomic Reconstruction research, indicating that EMC can be turned into raw materials.
- `ResearchProjectDef/PRFNanoMaterials.label` — Research project title for Nano‑materials, displayed in the research tree and bench.
- `ResearchProjectDef/PRFNanoMaterials.description` — Description under the Nano‑materials node explaining that it unlocks X‑Composite and Y‑Composite production via the atomic reconstructor.
- `ResearchProjectDef/PRFEdiblesSynthesis.label` — Research project title for Edibles Synthesis, shown in the research tree and bench.
- `ResearchProjectDef/PRFEdiblesSynthesis.description` — Tooltip under the Edibles Synthesis node describing how EMC can be manipulated to create food items.
- `ResearchProjectDef/PRFManufacturablesProduction.label` — Research project title for Manufacturables Production, displayed in the research tree and bench.
- `ResearchProjectDef/PRFManufacturablesProduction.description` — Description under the Manufacturables Production node explaining that EMC can also be converted into manufactured items.
- `ResearchProjectDef/PRFAIPersonaProduction.label` — Research project unlocking the ability for colonists to combine weak AI cores into a full AI persona core.
- `ResearchProjectDef/PRFAIPersonaProduction.description` — Explains that the research enables fusion of low‑tier AI chips to create an AI persona core, shown in the research tree and description card.
- `ResearchProjectDef/PRFOrdoDataRummaging.label` — Research project titled “Ordo data rummaging” – allows players to decrypt scrambled planetary radio signals for Ordo Historia records.
- `ResearchProjectDef/PRFOrdoDataRummaging.description` — Describes the goal of decoding a deep‑planet signal containing Ordo history; appears as research description and in the research tree.
- `ResearchProjectDef/PRFRiemannHypothesis.label` — Research project named “Riemann hypothesis”; unlocks advanced mathematical content but no gameplay effect beyond lore.
- `ResearchProjectDef/PRFRiemannHypothesis.description` — Conditional Insanity research lore. Treat Riemann hypothesis as the proper mathematical problem; preserve the archive UUID exactly, the fictional date/synchronization notation and Ordo Historia as a proper archive name.
- `ResearchProjectDef/PRFPVersusNP.label` — Research project titled “P versus NP” – a theoretical computer science reference with no direct gameplay impact.
- `ResearchProjectDef/PRFPVersusNP.description` — Conditional Insanity research lore. P versus NP is the computational complexity problem; keep RSA and the seemingly absurd connection to curing cancer as the original dry joke, without adding an explanation. Preserve the archive UUID and date notation.
- `ResearchProjectDef/PRFFermiParadox.label` — Research project named “Fermi paradox”; purely lore with no gameplay effect.
- `ResearchProjectDef/PRFFermiParadox.description` — Conditional Insanity research lore. The Fermi paradox concerns the apparent absence of extraterrestrial civilizations; the innocent mechanoid denying aliens is a deadpan joke implying complicity. Use a natural repetition of the question, preserve the tongue-in-cheek innocence, Ordo Historia UUID, italicized publication Euterpe Musings, and fictional synchronization/date notation.
- `ResearchProjectDef/PRFVanometrics.label` — Research project titled “Vanometrics” – unlocks production of vanometric power cells, infinite chemreactors, and Z‑Composite at the atomic reconstructor.
- `ResearchProjectDef/PRFVanometrics.description` — Describes the benefits of Vanometrics: new buildings and materials become available after research completion.
- `ResearchProjectDef/PRFSimulationHypothesis.label` — Research project named “Archotechnology”; actually refers to building computronium for AI persona cores.
- `ResearchProjectDef/PRFSimulationHypothesis.description` — Explains that research teaches how to produce computronium to upgrade an existing AI persona core, shown in description card.
- `ResearchProjectDef/PRFPsychics.label` — Research project titled “Psychics” – unlocks the production of psychic items; appears in research tree and description.
- `ResearchProjectDef/PRFPsychics.description` — Describes the unlocking of psychic item production after completing the Psychics research.
- `ResearchProjectDef/PRFTheoryOfEverything.label` — Research project named “Theory of everything”; purely lore with no gameplay effect beyond flavor text.
- `ResearchProjectDef/PRFTheoryOfEverything.description` — Explains that this research encourages hacking into the simulation to understand its workings, shown as description.
- `ResearchProjectDef/PRFTheoryOfEverything.researchMods.0.text` — Additional mod note for Theory of everything: colonists feel a strange sensation suggesting quantum device communication; appears in research mods list.
- `ResearchProjectDef/PaperclipProduction.label` — Research project titled “E=mc2 Equation” – unlocks building an Energy Condenser that converts raw matter into EMC energy cubes.
- `ResearchProjectDef/PaperclipProduction.description` — Describes the Energy Condenser’s function and its use of the E=mc² equation, shown in research description.
- `ResearchProjectDef/PaperclipGeneratorSelfImprovement.label` — Research project titled “EMC power generator: self‑improvement”; unlocks a generator that gradually increases output per EMC.
- `ResearchProjectDef/PaperclipGeneratorSelfImprovement.description` — Explains that the self‑improvement generator slowly boosts power per EMC up to 500%, unless fuel runs out or it’s turned off; appears in description.
- `ResearchProjectDef/PaperclipGeneratorKugelblitz.label` — Research project titled “EMC power generator: kugelblitz”; unlocks a generator with higher maximum efficiency.
- `ResearchProjectDef/PaperclipGeneratorKugelblitz.description` — Describes the kugelblitz generator’s max efficiency increase to 1000%; shown in research description.
- `ResearchProjectDef/PaperclipGeneratorQuantumFoamManipulation.label` — Research project that unlocks a quantum foam‑manipulating power generator, shown in the research tree and on completion notifications.
- `ResearchProjectDef/PaperclipGeneratorQuantumFoamManipulation.description` — Describes the efficiency boost for the generator; appears as the research description in the tech tree.
- `TerrainDef/PRFXCompositeTile.label` — Terrain label used when placing or inspecting X‑Composite floor tiles in the build menu and info cards.
- `TerrainDef/PRFXCompositeTile.description` — Appears as the terrain description in the info card, highlighting its beauty and status appeal.
- `TerrainDef/PRFYCompositeTile.label` — Label for Y‑Composite tile shown in the build menu and info cards.
- `TerrainDef/PRFYCompositeTile.description` — Y‑Composite description in the terrain info card, noting lower beauty but easier construction and cleanliness bonus.
- `TerrainDef/PRFZCompositeTile.label` — Label for Z‑Composite tile displayed during placement and on inspection.
- `TerrainDef/PRFZCompositeTile.description` — Z‑Composite description in the info card, mentioning holographic engraving and moderate cleanliness benefit.
- `TerrainDef/PRFFloorComputer.label` — Floor label shown when building or inspecting AI floor tiles.
- `TerrainDef/PRFFloorComputer.description` — AI floor description in the terrain info card, noting its aesthetic value and cost.
- `ThingDef/PRFQuantumComputer.label` — Building label for Quantum Device, visible in build menus and inspection panels.
- `ThingDef/PRFQuantumComputer.description` — Quantum Device description on its info card; explains research speed boost, placement requirement, power consumption, and link limit.
- `ThingDef/PaperclipFactory.label` — Label for Energy Condenser building, shown in build menu and inspection.
- `ThingDef/PaperclipFactory.description` — Energy Condenser description in the info card; indicates it converts raw matter into EMC cubes.
- `ThingDef/AtomicReconstructor.label` — Building label for Atomic Reconstructor, seen when placing or inspecting.
- `ThingDef/AtomicReconstructor.description` — Atomic Reconstructor description on its info card; explains conversion of EMC back to raw resources.
- `ThingDef/PRFMegaCapacitor.label` — Label for Mega‑Capacitor building, visible during construction and inspection.
- `ThingDef/PRFMegaCapacitor.description` — Mega‑Capacitor description in the info card; states storage capacity, efficiency, and waterproofness.
- `ThingDef/PRFHexCapacitor.label` — Label for Hex‑Capacitor building, shown in build menus and on inspection.
- `ThingDef/PRFHexCapacitor.description` — Hex‑Capacitor description in the info card; details its large storage using hex cells, efficiency, and waterproof nature.
- `ThingDef/PRFPaperclipDuplicator.label` — Building label for EMC duplicator, displayed when placing or inspecting.
- `ThingDef/PRFPaperclipDuplicator.description` — EMC duplicator description in the info card; warns of daily growth and tampering consequences.
- `ThingDef/Paperclip.label` — Item label for EMC cubes, shown on inventory screens and item cards.
- `ThingDef/Paperclip.description` — EMC item description in its info card; explains its role as a currency-like resource, weight, conversion uses, and theoretical link to E=mc².
- `ThingDef/PRFComputronium.label` — Computronium is a high‑tech material item shown in the build menu and inventory; it represents an advanced electronics cluster used for superintelligence housing.
- `ThingDef/PRFComputronium.description` — Describes Computronium’s function as a massive parallel processor, clarifying that it contains no AI itself but serves as a chassis for one.
- `ThingDef/PRFXComposite.label` — X-Composite is a versatile building/thing material appearing in the build menu; its label indicates a hybrid fabric‑metal substance.
- `ThingDef/PRFXComposite.description` — Highlights X-Composite’s dual nature—soft yet strong—used for items requiring both textile and metal properties.
- `ThingDef/PRFYComposite.label` — Y-Composite is another advanced material listed in the build menu, noted for its rigidity and toughness.
- `ThingDef/PRFYComposite.description` — Emphasizes Y-Composite’s high durability (four times plasteel hitpoints) and reduced weapon cooldown when used as a crafting component.
- `ThingDef/PRFZComposite.label` — Z-Composite is an exotic, multi‑functional material shown in the build menu; it can act as wood, metal, stone, or fabric depending on conditions.
- `ThingDef/PRFZComposite.description` — Notes Z-Composite’s adaptive properties—rigid yet malleable, sharp yet easy to shape—making it suitable for varied construction needs.
- `ThingDef/PRFVolatiteChunk.label` — Volatite chunk is a raw item that cannot be used directly as a material; it appears in the inventory and is consumed during vanometric production.
- `ThingDef/PRFVolatiteChunk.description` — Clarifies that Volatite chunk is volatile, disintegrating after 24 hours, and is only useful as an ingredient for vanometrics.
- `ThingDef/PRF_EmcPowerGenerator.label` — EMC power generator is a building that generates electricity by consuming EMC; its label appears on the build menu and in the info card.
- `ThingDef/PRF_EmcPowerGenerator.description` — Explains that the generator requires manual refueling with EMC, indicating player interaction to maintain power output.

## Literary references

The English 3D-printing memorial calls the material on the print bed [gray goo](https://en.wikipedia.org/wiki/Gray_goo). The printer makes a copy of itself, then the material doubles overnight. Keep the exact doubling and the understated tone. Translations that use ordinary dust as a hint can leave the reference implicit. For background on self-replicating nanomachines, see the [Royal Society report](https://royalsociety.org/-/media/policy/publications/2004/9693.pdf#page=120).

In the Ordo Historia paperclip standard, Lantz-Foddy is likely a reference to the creators of *Universal Paperclips*. Keep the surnames and the intentionally interrupted final phrase. Background: [Universal Paperclips credits](https://www.mobygames.com/game/97067/universal-paperclips/credits/browser/).

### Additional scientific and humorous references

- `ResearchProjectDef/PRFRiemannHypothesis.description` — Mock mathematical breakthrough. Keep the formula ζ(0.5 ± 1/g + π(g) * i) = 0 exactly; g is Graham’s number and π(g) is the prime-counting function, not the constant pi. Preserve the archive UUID, fictional 1208YYtp timestamp and proper name Ordo Historia.
- `ResearchProjectDef/PaperclipGeneratorKugelblitz.label` — Kugelblitz is the astrophysical term for a hypothetical black hole formed from concentrated radiation. The German word literally means ball lightning, but the science-fiction research concerns extreme energy concentration rather than atmospheric lightning. Retain the proper technical term or its conventional local form.
- `TerrainDef/PRFXCompositeTile.description` — The fictional glitterworld's "quindecillionaire" jokes about absurd wealth. A short-scale English quindecillion is 10^48, so a language that uses the long scale can use its equivalent of an octillionaire. Keep the glitterworld reference and the extravagant, playful tone.
- `ResearchProjectDef/PRFTheoryOfEverything.description` — Meta-fictional joke: the research claims reality is a computer simulation that can be understood by hacking into it. Preserve the deadpan wording, avoiding a literal physical attack or an added explanation.
- `ThingDef/PRFComputronium.description` — Computronium is a hypothetical material optimized for computation. Vigintillion is ambiguous between numbering systems; interpret the modern English short scale as 10^63 and use the explicit power of ten in languages where the number name follows the long scale. The device contains no AI personality itself, but is intended as a substrate for a superintelligence. Preserve the distinction and the floating-point operations per second.

For the scientific terminology and the two large-number scales, see [APS on kugelblitz](https://physics.aps.org/articles/v17/119) and [Wolfram MathWorld on number names](https://mathworld.wolfram.com/Number.html).
