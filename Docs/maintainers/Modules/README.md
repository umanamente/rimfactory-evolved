# Developing modules

The source tree is organized by gameplay feature. Core supplies the shared runtime, settings, UI and building framework. Modules contains gameplay features, and Compatibility contains integrations with DLC, other mods and the RimFactory family. The game loads the assembled package in its usual directory layout.

## Add a feature

Create a directory such as `Modules/Logistics/Conveyors` with a `Module.xml`:

```xml
<Module Schema="1" Id="Logistics.Conveyors">
  <Requires Module="Logistics.Shared" />
  <Map From="Graphics/Textures/" To="Textures/Transit/" />
</Module>
```

The ID matches the directory beneath Modules. For an integration under Compatibility/Mods, use an ID such as `Compat.Mods.RTFuse`. A module may contain any of these directories:

| Directory | Purpose |
|---|---|
| Code | C# source compiled into ProjectRimFactory.dll |
| Data/Defs, Data/Patches, Data/Settings | RimWorld XML and mod settings |
| Graphics/Art/Sources | Editable artwork |
| Graphics/Art/Scripts | Export scripts and their source dependencies |
| Graphics/Textures | Runtime PNGs |
| Graphics/Shaders/Defs, Graphics/Shaders/Map | Shader definitions and programs |
| Graphics/Models | Meshes embedded with an Embed entry |
| Localization | Keyed, DefInjected and language metadata |
| Tests | Unit, Performance and Integration tests |

The packager discovers manifests and code automatically. Map entries preserve historical game paths and can address an individual file or a directory prefix. Embed entries specify a mesh and its assembly resource name. Requires entries refer to other internal modules and are checked for missing dependencies and cycles. Keep existing namespaces, defNames, texture paths and save keys stable. Core and the Conflict project are built once, with the shared CoreProvider included in both game assemblies.

The manifest schema supports `Requires`, `Map`, `Embed` and `Load` as leaf elements. Use slash-separated relative paths and a single manifest for each owned directory. The packager rejects unknown attributes, duplicate ownership, missing inputs, unsupported runtime destinations, linked paths and conflicting output paths. Map preserves the source asset kind and extension. Localization maps preserve the language, scope and catalog type. Embed and composition declarations must match the exact spelling of discovered owned files, and excluded directories such as obj and bin cannot supply embedded models.

For example, a new `Modules/Example` directory with the following manifest can contain `Data/Defs/Example.xml`, `Graphics/Textures/Icon.png`, `Graphics/Models/Example.mesh` and `Localization/English/Keyed.xml`.

```xml
<Module Schema="1" Id="Example">
  <Map From="Graphics/Textures/Icon.png" To="Textures/Example/Icon.png" />
  <Embed From="Graphics/Models/Example.mesh" LogicalName="RFE.Example.mesh" />
</Module>
```

Add optional C# under Code and the appropriate tests under Tests. Build automatically includes the code and embedded model. Renaming LogicalName, changing model bytes or removing the manifest and its owned files invalidates the incremental assembly inputs when needed. A subsequent Package verifies the embedded model names and bytes and replaces the runtime package. The main assembly registers Harmony's construction patches in the historical order through its bootstrap; the opt-in construction regression checks registration and execution.

## Integrations

An integration may contribute a conditional LoadFolders rule. For example, RT Fuse places its breaker textures under `Compatibility/RTFuse/Textures/Industry/Breakers`. Its main patch retains its existing PatchOperationFindMod condition. The shared industry shader remains available to the other industrial machines.

The load rules in the 1.7 template and module manifests preserve their existing ordinal positions. Shared integration resources belong to Compatibility/Shared. Use one canonical owner when more than one external provider uses the same resource.

The [RT Fuse manifest](../../../Compatibility/Mods/RTFuse/Module.xml) contributes a Load at ordinal 14, conditional on `ratys.rtfuse` and the absence of the conflicting providers. `IfModActive`, `IfModActiveAll` and `IfModNotActive` retain their respective game semantics. The final v1.7 rules must have consecutive unique ordinals, unique conditions and exact populated load scopes. Every current runtime asset must belong to a selected scope. The template lists only the versions named in `About.xml`, because RimWorld refuses to upload a mod with any other. A patch with its own `PatchOperationFindMod` condition may still live in the main package's Patches directory.

Load rules must be satisfiable. Equivalent conditions for the same folder are rejected. For the v1.7 runtime, the version directory is 1.7. Explicit load ordinals reserve their positions first, and implicit template rows fill the remaining positions in template order.

## Localization

Use `Localization/<language>/Keyed.xml`, `Localization/<language>/<DefType>.xml` or `Localization/<language>/LanguageInfo.xml` for a main catalog. The Conflict project has its dedicated Keyed catalog. Conditional catalogs follow `Localization/<language>/<scope>/Keyed/<file>.xml` or `Localization/<language>/<scope>/DefInjected/<DefType>/<file>.xml`. The scope corresponds to a load folder under Compatibility. Keys must be unique within the same scope, language and catalog type, including across modules. The packager and catalog auditor use the same known historical DefInjected type aliases, including ThingDefs and ThingDef. The packager validates XML before publication and preserves the original strings and comments.

Localization key elements must use unqualified XML names. Packager and the external catalog audit reject namespaced keys with a source and line diagnostic.

## Graphics

Runtime textures belong to the module that owns the asset. The robotic table exporter writes the nine display part textures into Components and the five table textures into RoboticMachining. The command icon exporter writes IoIcon to Storage/Ports and StorageCommand to Storage/StorageUnits. Both offer a read-only `--check` mode. Use Node.js 24 with sharp 0.35.5 and @napi-rs/canvas 0.1.100 available locally.

```powershell
node Modules/Production/RoboticMachining/Graphics/Art/Scripts/export.cjs --check
node Modules/Storage/Ports/Graphics/Art/Scripts/PortCommands.cjs --check
```

Omitting `--check` writes the generated PNGs to their owners' Graphics/Textures directories. The export regression compares file paths, hashes and modification times before and after each operation, including artwork in directories with names such as Artifacts or bin. Root-level .git, .local and artifacts are excluded. Normal .NET builds do not need Node.

## Build and verify

Run from the repository root:

```powershell
dotnet build Build/ProjectRimFactory.csproj -c Release
dotnet build Build/ProjectRimFactory.csproj -c Release -t:Package
dotnet test Tests/Projects/Unit/ProjectRimFactory.Tests.csproj -c Release
dotnet test Tests/Projects/Performance/ProjectRimFactory.PerformanceTests.csproj -c Release
dotnet run --project Tests/Runner -c Release -- --catalogs
```

The package is written to `artifacts/package/RimFactoryEvolved`. The adjacent manifest records source paths and SHA-256 hashes. Package validates the new output before replacing the current directory and manifest under a lock. If replacement fails, the prior pair is restored when possible. A cleanup warning after successful replacement identifies the retained previous copy. On Windows, a read-only file with multiple hard links is left in that copy to preserve shared attributes.

For an isolated compilation, use `dotnet build Build/ProjectRimFactory.csproj -c Release --artifacts-path <directory>`. The SDK writes project-specific binaries and intermediate files below that directory. Adding `-t:Package` still publishes to the standard runtime package using the selected assemblies. Individual assets and composed XML retain their original runtime paths. Main language catalogs are emitted by module ID, with key names and values preserved.

For an existing mixed definition document, update [Compositions.xml](../../../Build/Package/Compositions.xml) if the number or order of its source elements changes. For new features, use independent Defs documents. The test projects explicitly include the appropriate tests and linked game code. Add a new test to its corresponding project when placing it under a module.

Each Part specifies the runtime Package path, the owned Source path, one-based Order within the result, and the one-based Start and Count of source elements. All selected source elements must be consumed exactly once across the composition table. A direct Map for a composed source is rejected. Directory maps may apply to other files under the same source directory. Comments surrounding the selected elements travel with them. Incompatible root attributes and declarations are rejected to avoid silently discarding XML.

Run the offline developer workflow regression from a PowerShell prompt to test the solution build, incremental Embed changes, and catalog audit in a separate checkout. Add `-Art` to exercise both exporters with the locally installed Node dependencies. The regression reserves the 16 expected PNGs, regenerates each target twice, compares decoded pixels and checks the package manifest for the expected owner, source and destination. The test prints the temporary checkout and reserved image paths for inspection. It compares source hashes and write times before and after each check, excluding generated directories. Runtime image paths and sources are checked independently, so unrelated textures may share a filename.

```powershell
./Build/Tests/VerifyDeveloperWorkflow.ps1
./Build/Tests/VerifyDeveloperWorkflow.ps1 -Art
```

Build and package operations use the repository's source files and the .NET SDK. See the [test documentation](../Testing/Integration.md) for game-based verification and the [translator guide](../Localization/Translators.md) for the language catalogs.
