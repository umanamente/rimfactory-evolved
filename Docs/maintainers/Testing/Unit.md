# Contributing tests

Follow the [build and test instructions](../../../README.md#build-and-test) from the repository root. NuGet supplies the reference assemblies for the mod build.

The tests compile `FuzzySearch.cs`, `MaterialsXml.cs` and `RevivedCompatibility.cs` directly. They cover dependency matching, order constraints and XML conditions. Synthetic XML fixtures exercise the Materials compatibility rules, including repeated application and preservation of updated fields.

XML checks parse the declared `Defs` and `Patches` folders and check selected drone and storage definitions for every version listed in `About/About.xml`. The definition checks follow the unconditional entries in `LoadFolders.xml` and inspect the base definitions before patches. They require no RimWorld installation and cover neither translations nor in-game patch execution.

The PackagerTests exercise malformed manifests, routing, composed definitions, conditional load folders, language key ownership, embedded-model signatures and preservation of the last published package on validation failure. InterfaceSuiteTests also exercise evaluated source items, missing checkout roots, omitted sources, nested ZIP roots, historical type aliases and external reports. For the separate build and optional art regression, see the [developer workflow](../Modules/README.md#build-and-verify). The construction order and behavior regression needs an isolated game profile as described in [Integration](Integration.md#construction-patch-order).
