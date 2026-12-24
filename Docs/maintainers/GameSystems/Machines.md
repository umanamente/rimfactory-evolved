# Machine systems

## Work cycle

[Building_Base](../../../Core/UI/Controls/Building_Base.cs) runs most machines.

| State | What the machine owns | Next |
|---|---|---|
| Ready | Nothing. It looks for work at intervals | Working |
| Working | The target and its progress | Placing |
| Placing | Finished products | Ready |

Finished products are saved deeply. A spawned target is saved as a reference. In Placing the machine keeps offering the products until every stack is delivered. If the machine is removed first, products are dropped nearby or handed to `PRFMapComponent`.

`Building_BaseMachine` adds power and speed, `Building_BaseRange` adds a work area, and `Building_BaseLimitation` adds a product limit. Not every device uses this cycle. Programmable assemblers, drone stations and storage have their own.

## Bills and recipes

[PRF_BuildingBill](../../../Core/UI/Controls/PRF_BuildingBill.cs) gives a building a vanilla bill list. Assemblers import recipes from their Def and from [recipe databases](../../../Modules/Production/RecipeDatabase/Code/Building_RecipeHolder.cs) in range. Recipe lists are resolved in the game, because other mods can add recipes to a workbench.

[Building_ProgrammableAssembler](../../../Modules/Production/Assemblers/Code/Buildings/Building_ProgrammableAssembler.cs) saves the current bill report. The report contains the taken ingredients and the remaining work. Cancelling a bill returns the ingredients.

[QuantumProduction](../../../Modules/Production/Assemblers/Code/Logic/QuantumProduction.cs) contains the calculations of quantum assemblers without engine types.

## S.A.L.

[Building_AutoMachineTool](../../../Modules/Production/SAL/Code/Buildings/Building_AutoMachineTool.cs) stands at a workbench's interaction spot. [SAL_TargetBench](../../../Modules/Production/SAL/Code/Logic/SAL_TargetBench.cs) has a variant for bills, research and drills. The machine holds the ingredients and progress while the workbench keeps its bills. When a colonist moves the workbench, the S.A.L. is packed. See [the assembler article](../ADR/workbench-repairs.md).

## Machine groups

[MachineGroups](../../../Core/Settings/Code/Groups/MachineGroups.cs) stores the shared bill templates. Each member keeps a local copy of each bill, linked by an order ID. [GroupQuota](../../../Core/Settings/Code/Groups/GroupQuota.cs) reserves repeats, so that two machines do not both take the last one. An active cycle keeps the settings with which it started. See [the shared quantities article](../ADR/shared-repeat-counts.md).

## Mining

[Building_Miner](../../../Modules/Mining/Shared/Code/Building_Miner.cs) uses bills created from the resources that a drill can produce. The auger and first pulse drill can attract insects. [Building_DeepQuarry](../../../Modules/Mining/DeepQuarry/Code/Building_DeepQuarry.cs) has a separate cycle.

## Farming

Nano cultivators and sprinklers derive from [Building_CellIterator](../../../Modules/Agriculture/Cultivation/Code/Building_CellIterator.cs) and process one cell at a time. Animal stations look at animals in or next to the building. The slaughterhouse compares the map population with [PopulationQuota](../../../Modules/Agriculture/Slaughterhouses/Code/Logic/PopulationQuota.cs), or takes animals from the auto-slaughter list of the game when it follows the colony rules. The game does not refresh that list when an animal grows up, becomes pregnant or bonds, so the machine asks for a new one before it takes an animal.

## Tests

| Behavior | Test |
|---|---|
| Quantum quality and output | Unit tests in [Assemblers](../../../Modules/Production/Assemblers/Tests/Unit) |
| Shared quantities | [GroupQuotaTests](../../../Core/Tests/Performance/GroupQuotaTests.cs) |
| Ingredient amounts | [IngredientAmountsTests](../../../Core/Tests/Performance/IngredientAmountsTests.cs) |
| Production, power loss and full output | [Machine regressions](../Testing/Integration.md#run-the-machine-regressions) |
| Interrupted S.A.L. work | [S.A.L. refunds](../Testing/Integration.md#interrupted-sal-refunds) |
