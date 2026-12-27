# What happens when an add-on still asks for Revived

<!-- summary: We followed a requirement for Revived from the mod list into the XML files and found three different reasons an add-on might still fail. -->

We started with a question about RimFactory Drones. Could we enable it with Evolved, leave Revived disabled and use the copy of Drones the player had already installed?

Changing the dependency in our own copy would answer only part of that question. It might tell us whether the game could use the buildings. Everyone else would still see a missing requirement, and the next update could replace our edit.

We decided to work from the requirement itself. When the game reads the active packages, we look for a dependency that names Revived. It can be the first choice or one of several alternatives. Before offering Evolved we check whether the player already has a provider for it.

Suppose the author has provided another option and the player already has it enabled. That requirement is satisfied. If there is no provider, we can offer Evolved, but the order matters. An add-on that edits a conveyor needs the factory to create the conveyor first. Another package may already require those two mods to load in the opposite order, even through a chain of intermediate packages. We leave the requirement alone when adding a new rule would close that chain into a loop.

We kept the original requirement visible in the description of the replacement. That way someone investigating a problem can see both what the add-on asked for and which package supplied it.

Getting the order right still left a way for a building to disappear. An author can declare a requirement in the description of an add-on and repeat it on a building inside an XML file. The first condition controls the mod list. The second decides whether the game includes that particular building.

We wanted the same Workshop installation to work for a player who switched between two profiles. Editing an add-on on disk for the Evolved profile would also change what the Revived profile read next time.

The game gives us a copy of the XML in memory before it uses the definitions. That gave us somewhere to make a temporary change. For an older add-on whose primary requirement was Revived, we could look at the conditions on the definitions themselves.

The first file alone can be misleading. Imagine that it contains a recipe for Revived. A second file supplies a different version of that recipe for Evolved. If we enable the first one as soon as we find it, the game can end up with both.

We collected the conditions called `MayRequire` and `MayRequireAnyOf` on whole definitions and waited until we had checked the other documents. An explicit Evolved condition elsewhere in the package cancelled the proposed changes. If we found only the older conditions, we could adapt the eligible ones for that load.

We limited the edit to conditions on whole definitions. A requirement buried inside a recipe can refer to an optional ingredient with its own rules. A mention of Revived in that position gives us too little information to enable it.

The mod manager can also rebuild its list while the game is open. We keep track of the temporary additions to its metadata and undo them before checking the new selection. The next profile starts from the add-on’s original instructions.

The Materials add-on showed us where this general rule stopped helping. We had 21 errors to investigate. Changing the dependency let us reach the definitions. Some of those definitions still described an earlier way of building things in RimWorld.

Take the glass wall. The old `PRF_GlassWall` had a setting for drawing a line in one dimension. We converted that specific setting to the Walls drawing style. Looking for both the building name and the old value gives the correction a natural stopping point. If the author changes the wall, our copy of the document should reflect that change.

<details>
<summary>The refinery and the standing lamp</summary>

The refinery referred to a tab for editing production bills that had been retired. On the affected assemblers we replace the old tab, or remove it if the standard bills tab is already present. Otherwise a player could get two copies of the same control.

A patch that added glass to the cost of a standing lamp searched for the lamp’s name in an XML attribute. The name was stored in a child element. We changed that one search in the glass patch.

</details>

The fossil gave us a different kind of error later. It could be offered for smelting even though the old definition provided nothing to recover. We kept the separate recipes that use fossils at the biofuel refinery. We disabled the empty smelting operation only for the old combination of fields.

That condition is deliberately long. A future version could give the fossil a proper list of products. In that case the correction should leave it alone. The package name narrows the search to one add-on, and the old values tell us whether the correction still belongs there.
