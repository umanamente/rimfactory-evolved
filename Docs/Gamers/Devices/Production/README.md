# How production machines work

Production machines make goods without a colonist at the bench. Some work on their own, and others operate an ordinary workbench.

## Choose a machine

| Machine | Use |
|---|---|
| [S.A.L. machines](SAL/PRF_AutoCrafterSimple.md) | Operate a workbench you already have |
| [Basic assembler](../Industry/PRF_PartAssembler.md) | Make components and RimFactory parts |
| [Assembler](Assemblers/PRF_TypeOneAssembler_I.md) | Make recipes learned from workbenches |
| [Adaptive and quantum assemblers](Assemblers/PRF_TypeTwoAssembler_I.md) | Improve through repetition |
| [Industrial machines](../Industry/PRF_FurnaceIII.md) | Smelt, recycle and refine |
| [Cookers](../Food/PRF_SelfCookerI.md) | Prepare meals |

## Input and output

White cells are the input area. Put ingredients there with haulers, belts, transfer arms or an [advanced I/O port](../Storage/Ports/PRF_IOPort_II.md).

The yellow cell is the output. **Output** moves it to another cell beside the machine. When the output is blocked, the machine keeps its products and waits.

## Bills

Bills work as they do at a workbench. The first possible bill in the list is made first. **Do until you have X** is a safe choice for an automatic line because it stops at a target.

A S.A.L. machine has no bills of its own. Add them to the workbench in front of it.

## Recipe databases

Assemblers need recipes.

1. Place a [portable recipe database](PRF_RecipeDatabase.md) near a workbench.
2. Learn the required recipes.
3. Install the database in the blue area of an assembler.

## Several machines

Copy settings between similar machines, or add them to a **Bill group** to share bills. Members of a group share the remaining amount of a bill, so together they make the requested quantity.

## Speed and warnings

**Overclock** trades power for speed or range. Higher consumption can drain batteries, so change it in small steps.

A machine shows a warning when it lacks ingredients, power, fuel or free output space. Choose which warnings you see in the [mod settings](../../ModSettings.md).
