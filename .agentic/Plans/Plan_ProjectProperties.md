# Project Properties Dialog and Project Dependencies

Status (2026-12-05): Phases 0–3 implemented, uncommitted, Editor builds; not yet run in the editor (manual test
`.tests-manual/project-properties.md`). Phase 4 not started. Deviations from the design below:
- `Duplicate.CanProjectSeePackage` now returns true only for the package itself: `Operators` items never were compile
  references (`OperatorCompiler/EvaluatedProject.cs`), so declared dependencies must not add C# usings.
- The "Project Setup" segmented control in the Composition Settings window keeps its label (naming decision open).
- The dialog is "Project Properties": users see projects; package/extension wording stays in sharing contexts.
- Everything that ships with TiXL is an implicit dependency (not only Lib and Types); optional packages
  (`TixlDistribution=Optional`) and user projects need declaring. Usage counts distinct symbols.
- A project's Title, when set, is its name in the Hub list.
- The help indices were patched by hand: `analysis_to_index.py` output has drifted (~38k changed lines on a rerun).

## Goal

- A project can declare which other packages it depends on (e.g. a project using operators from `DemosByStill` and
  `ExamplesByPixtur`), edit that list in the editor, and see when a dependency is missing or too old.
- The package metadata that today can only be edited by hand in the `.csproj` (Title, Description, licence,
  extension id) gets a UI in the same place.
- The per-composition settings stop being called "Project Settings" (Phase 0), so "package" and "composition"
  settings are not confused once both have a UI.

Non-goals: C# `ProjectReference`s between projects, transitive install of dependencies from the registry (Phase 4 is
optional), renaming `ProjectView` (see [Follow-up: the wider "Project" terminology](#follow-up-the-wider-project-terminology)).

## What exists today

| Piece | Where | State |
|---|---|---|
| `<ItemGroup Label="OperatorPackages" />` with items of type `Operators` (`Include`, `Version`, `ResourcesOnly`) | every user `.csproj`, `ProjectXml.cs:463`, `:483` | empty in every project checked (DemosByStill, ExamplesByPixtur, CommunityExamples) |
| `CreatePackageInfo` MSBuild target writing the items to `bin/OperatorPackage.json` as `OperatorPackages` | `ProjectXml.AddPackageInfoTarget` (`:370`), baked into each `.csproj` | works, always writes `[]` |
| `ReleaseInfo.OperatorPackages` / `OperatorPackageReference(Identity, Version, ResourcesOnly)` | `Core/Compilation/ReleaseInfo.cs` | read only by `Duplicate.CanProjectSeePackage` (`Duplicate.cs:442`), matched against `RootNamespace` |
| `ProjectXml.AddOperatorPackageTo` | `ProjectXml.cs:265` | never called |
| `AssemblyInformation.Matches` | `AssemblyInformation.cs:392` | never called, `// todo : version checks` |
| Hard-coded dependency table for the invalid-reference check | `SymbolAnalysis._packageDependencies` (`SymbolAnalysis.cs:133`) | Lib / Examples / Skills only |
| Graph-derived dependency scan | `ProjectPackageExporter.CollectDependencies` (`:169`) | used by Share; writes nuspec `<dependency id=RootNamespace …>`; references into other *editable* projects abort the export |
| Metadata properties `Title`, `Description`, `PackageLicenseExpression`, `TixlExtensionId` | `PropertyType` enum, read by `ExtensionPublishing.cs:86` and `ProjectPackageExporter.cs:508` | no UI; `CsProjectFile` has a getter (`GetPackageProperty`) and only `SetVersion` as a setter |
| Package-level actions | Hub project context menu, `ProjectsPanel.cs:276` (Reveal, Share, Rename, Restore, Unload) | the natural home for the dialog |
| Registry / installed extensions | `ExtensionCatalog.Extension(Id, …)`, `InstalledExtensions.InstalledExtension(Id, …)` | no notion of dependencies |

Two facts that shape the design:

- **The editor does not watch `.csproj` files**, and `bin/OperatorPackage.json` only changes on a build. For editable
  projects the source of truth must be read from the `.csproj` (`CsProjectFile`), not from the release JSON. The JSON
  matters only for installed / read-only packages.
- **Symbols resolve globally by Guid** (`SymbolRegistry`). Declaring a dependency does not change what a project can
  use; it documents intent and enables checks. Nothing here should gate symbol loading.

## Design

### Data: keep the existing `.csproj` item group

```xml
<ItemGroup Label="OperatorPackages">
  <Operators Include="pixtur.ExamplesByPixtur" Version="1.0.2" ResourcesOnly="false" />
  <Operators Include="still.DemosByStill" Version="1.0.0" ResourcesOnly="false" />
</ItemGroup>
```

- **Item type stays `Operators`.** The `CreatePackageInfo` target that iterates `@(Operators)` is baked into every
  existing `.csproj`; renaming the item type needs a project-format migration step for no user benefit.
- **`Include` is the extension id** (`CsProjectFile.ExtensionId`: `TixlExtensionId`, falling back to
  `RootNamespace`). This is the id the registry, installed-extension records and Share already use, and it survives a
  namespace rename. Since no project has entries, nothing needs migrating. `Duplicate.CanProjectSeePackage` must be
  updated to match the same way.
- **`Version` is a minimum version** (the dependency's `VersionPrefix` when added). No ranges.
- **`ResourcesOnly`** is written as `false` and not exposed in the UI yet.

### Resolving an id to a loaded package

One helper in `Editor/` (e.g. `PackageDependencies.TryResolve(string id, out SymbolPackage package, out Version version)`):

1. Editable projects: `EditableSymbolProject.CsProjectFile.ExtensionId`, version from `VersionString`.
2. Installed extensions: `InstalledExtensions` records (`Id`, `Version`) mapped to their loaded package folder.
3. Fallback: `SymbolPackage.RootNamespace` equal to the id (built-in packages like Lib, which have no extension id).

Open question 1 covers whether `TixlExtensionId` should also go into `OperatorPackage.json`.

### `CsProjectFile` API

- `IReadOnlyList<PackageDependency> Dependencies` — parsed from the item group on demand.
- `SetDependencies(IReadOnlyList<PackageDependency>)` — rewrites the item group (replacing `AddOperatorPackageTo`,
  which is deleted), saves, `UpdateLastModifiedDate()`.
- `SetPackageProperty(PropertyType, string?)` — sets or removes `Title`, `Description`, `PackageLicenseExpression`,
  `TixlExtensionId`.
- `PackageDependency` is a small record in `Editor/` (`Id`, `MinVersion`, `ResourcesOnly`). `Core`'s
  `OperatorPackageReference` stays as the release-JSON shape.

Edits are written immediately on **Apply**, without a recompile: none of these properties affect compilation, and
`OperatorPackage.json` refreshes on the next build anyway.

### UI: "Project Properties…" dialog

Opened from a new item in the Hub project context menu (`ProjectsPanel.cs:276`), next to *Share Project…* and
*Rename Project…*, for `EditableSymbolProject { IsBuiltIn: false }`. A `ModalDialog` built with `FormInputs` like
`ShareProjectDialog` / `RenameProjectDialog`, registered in `T3Ui` the same way.

```
Project Properties — MyProject
  Title          [ My Project                      ]
  Description    [ multi-line                      ]
  Licence        [ CC-BY-4.0                    ▼ ]   (common SPDX ids + free text)
  Extension id   [ pixtur.MyProject                ]   (hint: used by the registry; set once before sharing)
  Version        1.0.2                                 (read-only; Share sets it)

  Dependencies
    ✓ Examples by pixtur   pixtur.ExamplesByPixtur  ≥ 1.0.2              [×]
    ⚠ Demos by Still       still.DemosByStill       ≥ 1.1.0  (1.0.0 loaded) [×]
    ✗ SomeExtension        foo.SomeExtension        ≥ 2.0.0  not loaded    [×]
    [ Add… ▼ ]  [ Detect from Graph ]
    Used but not declared: Mediapipe (3 operators)                        [Add]

                                              [Cancel]  [Apply]
```

- **Add…** lists the loaded packages that are not built in (Lib and Types are implicit dependencies and not listed).
- **Detect from Graph** runs the existing scan (`ProjectPackageExporter.CollectDependencies`, extracted to a shared
  helper and changed to key by extension id) and proposes the packages that are used but not declared. It never
  removes entries; declared-but-unused ones get a muted "not used in graph" note.
- The status column uses the resolver above. Status colours from `UiColors` (`StatusError`, `StatusAttention`).
- Validation of the extension id: `<owner>.<Name>`, the same rule `ExtensionPublishing` expects.

### Checks that make the declaration useful

- **Hub row badge**: a warning icon on the project row (`ProjectsPanel.DrawProjectItem`) when a declared
  dependency is missing or older than required, tooltip lists them, click opens the dialog. Reuse the existing
  `Icon.Warning` + `UiColors.StatusAttention` idiom of the panel (`ProjectsPanel.cs:97`).
- **On project open**: one `Log.Warning` per missing / outdated dependency. Implements the version check that
  `AssemblyInformation.Matches` leaves as a todo (or deletes `Matches` and does it in the helper).
- **Invalid-reference check**: `SymbolAnalysis.LogInvalidSymbolDependencies` uses the declared list (plus the
  implicit Lib/Types) instead of the hard-coded `_packageDependencies` for user projects; the table shrinks to the
  built-in packages.
- **Share**: declared dependencies on other editable projects become nuspec dependencies (by extension id) instead of
  aborting the export as cross-project references. Undeclared ones still abort, with an "Add as dependency" button.
  Note: today's nuspec `dependency id` is the `RootNamespace`; switching to the extension id changes exported packages
  — check how `ExtensionCatalog.StageFromFileAsync` / the registry read it first.

## Phases

### Phase 0 — "Project Settings" → "Composition Settings" (independent, can ship first)

The window title is already "Composition Settings"; layouts are keyed by `Config.Title`
(`LayoutHandling.cs:328`), so saved layouts are not affected.

- Rename `ProjectSettingsWindow` → `CompositionSettingsWindow` (file and class); update `WindowManager.cs:65`,
  `:108`, `WindowManager.MenuBar.cs:17`, `AppMenuBar.cs:357`, `GraphToolCluster.cs:42/83/94`
  (`DrawProjectSettingsButton` → `DrawCompositionSettingsButton`).
- User-visible strings: tooltip `GraphToolCluster.cs:97` ("Project Settings"), `SettingsWindow.cs:355`
  ("Also see the Project Settings window"), `CustomComponents.Buttons.cs:487` ("has project settings"),
  `RecordingSession.cs:97` ("this project's recording settings"), `NavigationSidebar.cs:9` comment.
- Help topic: `HelpUiID("ProjectSettings")` and the category ids `ProjectSettings_*` (`:220-225`) →
  `CompositionSettings*`. Update `.help/references/topics/ui-topics.md` (id, term, keep "Project Settings" as a
  synonym so old wording still finds it), rename `.help/references/topics/ui/ProjectSettings.md`, the
  `[ui:ProjectSettings|…]` link in `ui/Settings.md`, the `ui:ProjectSettings` mentions in
  `.help/references/video-analysis/*.md` (8 files), then regenerate the indices with `.help/scripts/analysis_to_index.py`
  instead of editing `topics.json` / `mentions*.json` by hand. Check whether the `ProjectSettings_*` ids have topic
  entries or are only used as anchors.
- Docs and manual tests that say "Project Settings" (case-insensitive grep, 2026-12-05):
  `.help/docs/` — `using/Audio.md`, `using/ExportExecutables.md`, `using/Recording.md`,
  `getting-started/MigratingFromTooll3.md`, `contributing/DocumentationStructure.md`;
  `.tests-manual/` — beat-lock-phase-model, bpm-change-media-clips, detachable-timeline,
  duplicate-combine-settings-transfer, output-setup-flow-outliner, player-export-stripping, player-startup-dialog,
  recording-audio, soundtrack-native-audio, timeline-audio-clips, video-audio-playback. Release notes of shipped
  versions stay as they are; add one line to `.help/release-notes/v4.4.md`.
- Active plans that name `ProjectSettingsWindow` (DetachableTimeline, PlayerExportCleanup, ReplaceBass,
  TimeClipEvaluation, VideoProxyMedia, AudioProcessingGraph): update the class name.
- **Keep serialized names**: the `.t3` key `"ProjectSettings"` (`CompositionSettings.cs:228`, `:309`) and
  `AudioSources.ProjectSoundTrack` stay. Renaming them needs a `SymbolFormatVersion` bump, and files saved by a new
  editor would lose their settings in 4.4 builds. Add a one-line comment at the writer that the key is the frozen
  serialized name. `SymbolFormatVersion.Changes` is history and is not edited.

Verify: `dotnet build Editor`, open a composition with settings, the toolbar button and TiXL menu open the window,
F1/help on each category resolves, a layout saved before the rename restores the window.

### Phase 1 — data and `CsProjectFile` API

`PackageDependency`, the resolver, `CsProjectFile.Dependencies` / `SetDependencies` / `SetPackageProperty`, delete
`AddOperatorPackageTo`, switch `Duplicate.CanProjectSeePackage` to the resolver. Unit tests (no Editor test project exists; `Tests/`
is the candidate — check what it references) for parsing / writing the item group round trip on a sample `.csproj`, including one with the
self-closing empty group.

### Phase 2 — dialog

`ProjectPropertiesDialog` + Hub context-menu item. Metadata fields, dependency list with Add / Detect / remove,
Apply writes the `.csproj`. Help topic `ui:ProjectProperties` in `ui-topics.md`, a page under `.help/docs/using/`
(sharing / extensions section), release-note line, manual test set `.tests-manual/project-properties.md`
(`added: 2026-12-05`, `added-in-version: 4.4`).

### Phase 3 — checks

Hub badge, warnings on open, `SymbolAnalysis` using the declared lists, Share using declared dependencies.

### Phase 4 — optional: install missing dependencies

"Install" button on a missing row when `ExtensionCatalog` lists the id; staging goes through the existing
`StageChangesAsync` + restart flow. Transitive resolution only if real packages need it.

## Open questions

1. Put `TixlExtensionId` into `OperatorPackage.json` too? It would let read-only packages that are not registry
   installs be resolved by id. It changes the baked `CreatePackageInfo` target, so it needs a project-format
   migration step (`Editor/Migrations/Steps/To<N>_…`). Without it the resolver relies on `InstalledExtensions` and the
   namespace fallback.
2. Should the dialog also edit `Version`, or keep that exclusively in Share (where choosing a version belongs to
   releasing)? Proposal: read-only here.
3. Are `DemosByStill` / `ExamplesByPixtur` loaded as editable projects for most users, or as installed extensions?
   This decides how prominent the "Share with declared editable-project dependencies" path is.

## Follow-up: the wider "Project" terminology

Out of scope here, sized so it can become its own plan. A sweep on 2026-12-05 found:

- `ProjectView`: 398 identifier uses. It is the graph window's view of an opened project *and* its current
  composition; whether it should be renamed is a naming decision of its own.
- `AudioSources.ProjectSoundTrack` (13 uses), serialized: UI label can change, the value cannot without migration.
- 239 UI strings in `Editor/Gui` contain "project"; most of them mean package / folder correctly (Settings → Project
  Directories, MIDI "loaded projects", New Project). Only the ones listed in Phase 0 were found to mean composition.
- Help pages and video-analysis notes use "project settings" for BPM / soundtrack; the deep-link synonyms in Phase 0
  keep those findable.
