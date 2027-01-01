# TiXL Debug Protocol — Driving the Editor from an Agent

Agent-neutral reference for the editor's TCP debug bridge. It lets any tool (Claude, Codex,
ChatGPT, plain scripts) launch the editor, build and inspect graphs, set parameters, take
screenshots, hot-reload projects, and run the visual reference test suite — no UI clicking.

Server code: `Editor/App/DebugProtocol/DebugServer.cs`. Typed .NET client:
`Tests/TiXL.DebugClient/`. xUnit tests that use it: `Tests/Editor.IntegrationTests/`.

## Launching

```
Editor/bin/Debug/net10.0/TiXL.exe --debug-server 9042 --window 1600x900 --no-splash --no-reopen
```

On Linux the executable is `Editor/bin/Debug/net10.0/TiXL`; add `TIXL_VULKAN_VALIDATION=1` to see validation
errors in the log.

- **Launch with the build folder as the working directory.** Several paths are resolved relative to it.
  The visual suite's reference images are not among them: they resolve from the executable's folder, and a
  missing reference reports `FAILED (reference missing)`.
- `--debug-server <port>` starts the bridge (localhost only). Without the flag it is off, but a
  running editor can start or stop it under Settings → Diagnostics → Debug Bridge (port saved, default 9042).
- `--window WxH` forces a predictable windowed size; `--no-splash` skips the splash screen.
- `--no-reopen` starts in the project hub instead of reopening the last project. Scripted sessions
  should pass it for a predictable start; a bridge alone doesn't prevent the reopen.
- Startup until the port accepts connections takes roughly 10–20 s. Poll with retries.
- A running server shows a blinking IO icon in the app title bar; its tooltip lists recent
  protocol messages — useful when a human is watching an agent session.

## Transport

JSON lines over TCP on `127.0.0.1:<port>`. One request per line, one response per line:

```json
{"id":"1","method":"getVersion"}
{"id":"1","ok":true,"frame":1234,"playbackFrame":56,"structureVersion":7,"result":{...}}
```

- `id` is echoed back; process responses in order (the server answers sequentially).
- Every response envelope carries `frame`, `playbackFrame` and `structureVersion`
  (bumped on any graph-structure change) — use them to detect progress.
- Failures come back as `"ok":false` with an `error` object (`code`, `detail`). Malformed lines
  (`PARSE_ERROR`) and a missing or non-string `method` (`INVALID_REQUEST`) are answered with an
  error; the connection stays open.
- **Check support with `getVersion.methods`, not `protocolVersion`.** The version number does not
  track every added command; `methods` lists exactly what this build handles.
- A malformed id (`childId`, `outputId`, …) is an `INVALID_PARAM` error, never a fallback to a
  default target. Omitting an optional id still selects the default.

## Methods

Read surface: `ping`, `getVersion`, `getPaths`, `getStructureVersion`, `getMetrics`, `getContext`,
`getLogTail` (`minLevel`, `maxCount`), `getGraphState`, `getOutput`, `screenshot` (`path`,
optional `target`: `output` = the output window's texture, the default; `ui` = the **whole editor
window as rendered** — windows, panels, canvases — copied from the back buffer on the next frame).
Use `target: "ui"` to verify UI work; it needs no OS screen grab and doesn't care which window is
in front (a fullscreen presentation viewer, for instance). UI captures are written opaque — the back
buffer's alpha is render residue and would make the PNG see-through.

Control surface: `openProject` (`name`), `newProject`, `select` (`childId`), `setInput`
(`childId`, `inputName`, `value`), `addOp`, `connect`, `deleteOp`, `pin`, `pumpFrames`
(`count`), `layoutSelection` (runs the G layout action on the current selection; returns `changed` and
the grown `selectedIds`), `disconnectSelection` (Alt+D, keeps the selected nodes),
`deleteSelection` (runs the Del action on the current selection, `disconnect: true`
for Ctrl+Del; returns `deleted` and the `selectedIds` picked afterwards), `resetView`, `reload`, `moveOperators` (`symbolIds` of one project, target `namespace`; the editor's operator move with helper code and rollback, one undo step; `MOVE_REFUSED` carries the editor's message), `undo`, `redo`, `setTime`, `setPlayback`, `shutdown`,
`outputSetup` (`entity`: a setup entity's display name to select, e.g. `"Surface 1"`; `mode`: the
strip's toolbar tab — `Board`, `Straight`, `Output`; either optional), `openWindow` (`name`: a window's
type name such as `SettingsWindow`, `ParameterWindow`; optional `section` picks a settings category, e.g.
`Midi`) — shows the window so a `screenshot` with `target: "ui"` can verify panel work without a mouse.
It does what the outliner click and the tab click do, so Board ↔ space folds can be driven without a
mouse. Every fold logs one `[fold] metrics …` line at Debug level (read it with `getLogTail`): the
rectified surface's on-screen centre path as mean distance from the window centre, path length over
the chord (1.00 = a straight line) and the largest deviation from the chord.

Snapshots (of the focused composition, so `openProject` with the symbol's `symbolId` first and `pumpFrames` once):
`setSnapshotEnabled` (`childIds`, optional `enabled`) switches snapshot control for those ops, with all their
parameters. `saveSnapshot` (optional `title`, `replaceExisting: true` to delete the composition's other snapshots
first) captures the enabled ops and writes the `.var` file; it returns the snapshot's `id`, `childIds` and
`parameterCount`. Parameters at their default are not stored. `getSnapshots` lists the snapshots and the
`enabledChildIds`; `applySnapshot` (`snapshot`: id or title) applies one. Existing snapshots are not updated when
ops are enabled later, so enable first, then save.

SkillQuest: `syncSkillQuest` (`direction`: `import` or `export`) runs the Skill Map Editor's sync with the
`skillquest` content repository. It reports created stubs, applied tours and skipped levels only as log lines,
so read `getLogTail` afterwards. A level's solution is the single snapshot of its symbol: enable the ops the
player may change, set them to the solved values, `saveSnapshot` with `replaceExisting`, then set the start values.

Rendering: `startRender` (`path` absolute, `durationSecs`, optional `startSecs`, `fps`, `exportAudio`, `codec`) exports the
pinned `Texture2D` output to a video file through the same path as the render window, without touching the
composition's saved render settings or version number. It returns at once with the `frameCount`; the export advances
one frame per editor frame, so poll `getRenderStatus` (`isExporting`, `progress`, `frameIndex`, `message`) until
`isExporting` is false — a successful start says nothing about the export's outcome. `cancelRender` stops it. Check the result with `ffprobe` / `ffmpeg`. Audio ops only stay in
the export if they were evaluated just before it, so wire an `[AudioBus]` into the rendered chain.

Audio input: `getAudioInputs` lists the capture devices with the `active` one and its `level`; `setAudioInput` (`device`)
makes the composition analyse that device (an unknown name is `NOT_FOUND`), and an empty name goes back to its own
audio. The device list stays empty until the audio engine has started, so poll `getAudioInputs` until it fills. The change is in memory but
gets saved with the project, so reset it when done. `startAudioRecording` / `stopAudioRecording` write the input to a WAV
and return its path. To test without a microphone, play a known file into a PipeWire null sink and capture its monitor.

Parameter shapes are defined in `DebugServer.cs` — read the handler when unsure. Notes:

- **Never guess the settings folder — ask `getPaths`.** It is version-suffixed
  (`~/.config/TiXL4.4-alpha`, `%APPDATA%\TiXL4.4-alpha`), so the previous release's folder usually sits
  right beside it, and the editor also logs the one it opened. Editing the wrong one is silent: settings
  appear not to apply and planted files are never found. `getPaths` returns `settings`, `log`, `temp` and
  `projects`.

- **Start from what the user is looking at.** `getContext` returns the focused
  composition, `selectedChildren` (ids + names) and `outputView` (the op the output
  window shows, whether it is pinned, and the evaluation-start op if that differs).
  When the user says "this looks broken", read that first and probe those ids -
  don't rebuild the chain from a screenshot description.

- `reload` works on **editable projects only** (synchronous recompile; MSBuild errors come
  back in a `COMPILE_FAILED` detail). Built-in packages like `Lib` need an editor restart.
- `getUpdateStats` counts the output slots below the focused composition (nested symbols included) that ran
  their update in the previous frame: `instances`, `outputs`, `outputsUpdated`, `updates` (an output pulled
  twice counts twice), and the same per symbol name in `bySymbol`, largest first. Instances are not created on
  the way. With playback paused, everything it reports is work done although nothing changed: the cost that
  caching would save. Combine with `getFrameSamples` for CPU time.
- `releaseGpuResources` does what the main menu's Free GPU Memory does: every render target that can rebuild its
  content releases its textures and re-renders when next pulled. It runs at the start of the next frame, so
  `pumpFrames` before reading `getMetrics`.
- `setVSync` (`value`: bool, optional) switches the user's Use VSync setting and returns `useVSync`; without
  `value` it only reports. Restore the previous value after a measurement — the setting is saved.
  `setTargetFrameRate` (`value`: fps, 0 = every refresh) works the same way for the Frame Rate setting.
- `runBenchmark` (optional `note`, stored with the result: say what is uncommitted on top of the build's commit)
  starts the Benchmark window's suite and returns at once; the run advances one measured frame per editor frame
  (30–40 s). Poll `getBenchmarkStatus` (`isRunning`, `progress`, `resultPath`) until `isRunning` is false. The
  finished status adds `comparison`: the previous run of the same label (OS, backend, configuration), GPU and power source, and
  per test `previousMs`, `currentMs` (duration at the test's Reference), `changePercent`, `verdict`
  (`Unchanged`, `Improved`, `Regressed`, `NotComparable`; changes count above 10 % and 0.05 ms) and `testChanged`.
  `getBenchmarkHistory` (optional `label`, e.g. `linux-vulkan-debug`) lists saved runs newest first with `commit`,
  `note` and `referenceMs` per test. The run switches VSync off and restores it at the end.
- `exportOperatorDocs` does what Development Tools → Documentation → Export as WIKI does: it rewrites the
  operator pages and `index.json` under `.help/docs/operators/` from the loaded symbols and returns `exported`,
  `failed` (pages or indices that could not be written; see the log) and the absolute `folder`. Run it after
  adding or renaming operators, before refreshing the video-analysis vocabulary.
- `stallMainThread` sleeps on the main thread to exercise the stall overlay (`StallWatchdog`).
  With an `estimateKey` it runs inside a `MainThreadActivity` scope, so the second run with the
  same key shows estimated progress. The overlay is presented by another thread, so neither
  `screenshot` nor `screenshotWindow` can capture it; they only run once the stall is over.
- `shutdown` is fire-and-forget — the response may never arrive.
- `screenshot` writes JPEG for `.jpg`/`.jpeg` and PNG otherwise, and only answers ok once the file is written
  (`SCREENSHOT_FAILED` otherwise, e.g. a missing folder). Only one `target: "ui"` capture can be pending:
  a second one before the first replies gets `SCREENSHOT_BUSY`.
- `setBypass` answers `BYPASS_NOT_APPLIED` when the op ignored the change — an op whose main output is
  not connected can't be bypassed.
- `layoutSelection` right after `connect` in the same frame may arrange from the old layout; `pumpFrames`
  (`count: 1`) in between.
- Requests already queued still run after their client disconnects.
- `getOutput` with a forced update only works for simple leaf evaluation and can
  double-evaluate; prefer the select-then-read pattern below.
- `getOutput` picks the output by `outputId` (guid), `outputName`, or defaults to the
  first output. Pass `update: true` to force a pull for outputs nothing displays.
- `getOutput` on a `MeshGeometry` slot returns a numeric summary instead of the
  data: point/face/corner/part counts, bounds, `boundaryEdges` /
  `nonManifoldEdges` (0/0 = watertight), signed `volume` (parts of a fracture
  must sum to the input's volume) and the attribute list. Use it to validate
  geometry ops without screenshots. Add `dumpObj: "<path>"` to also write the
  geometry as OBJ (one object per part, `# cut` before IsCut faces) for offline
  analysis of exactly which edges are open.
- `getOutput` on a `Geometry` slot (the unified CPU geometry) returns point, vertex and primitive counts, polygons vs
  curves (and how many are closed), part count, `boundaryEdges` (polygon edges with one face; 0 = closed), bounds, the vertex counts of the first 16 curves and the attribute
  list with domain and type info. `readCount` (and `readOffset`) adds the points with their `handleIn`/`handleOut`
  offsets, e.g. to check that subdivided points run along each curve.
- `getOutput` on a `Texture2D` slot returns its shape (size, format, mips, array size, bind/option
  flags, disposed) - enough to see whether an op produced a texture at all.
- `getOutput` on a `BufferWithViews` (GPU) or `StructuredList` (CPU) slot returns size, stride and
  element count. Add `readCount` (and optionally `readOffset`) to also get the elements: a 64-byte
  stride is decoded as a `Point` (`position`, `f1`, `orientation`, `color`, `scale`, `f2`), anything
  else as one float array per element. A GPU read flushes and waits for the GPU - fine for a probe.
  Compare the same query across machines (e.g. Mac vs Linux) to find the first op whose values differ.
- `getOutput update:true` with `pullResolution` (`{"X":256,"Y":256}`) pulls at that size through one
  long-lived probe context, the way a second view at another size would. Use it to test resolution caching
  across views.
- `probePull` (`childId`, `pullResolution`) pulls that op's first output at the given size at the start of every
  frame, through the same probe context: a second view that pulls continuously, which a request round trip
  (about 3 frames) can't imitate. Call it without `childId` to stop; the reply lists the texture `sizes` the
  pulls produced.
- `getOutput update:true` starts a fresh invalidation tick before pulling, so
  upstream changes propagate through the chain. Ops upstream with `Async` on
  still return their *previous* result while a job runs - set `Async` false on
  the whole chain when a probe must read a deterministic value right away.
- Rebuilding `Lib` right after a `shutdown`: the editor can rewrite operator
  `.cs` files on exit, which leaves them older than the previous DLL and makes
  MSBuild skip the compile. `touch` the edited files before building, and check
  that the built DLL actually changed.

## Shader printf on Vulkan

When a compute or pixel shader seems to do nothing on Linux or macOS, the validation layer can print from
inside it. Add `printf("...", values)` to the shader (Slang emits the debug-printf extension), write a layer
settings file

```
khronos_validation.enables = VK_VALIDATION_FEATURE_ENABLE_DEBUG_PRINTF_EXT
khronos_validation.printf_to_stdout = true
```

and start the editor with `TIXL_VULKAN_VALIDATION=1 VK_LAYER_SETTINGS_PATH=<that file>`. The output lands
on the editor's stdout, not in the log, and without a `\n` every message joins the previous line. Guard the
printf with a thread check (`if (id.x == 0 && id.y == 0)`), or one dispatch floods the buffer. Reading a
texel the previous frame wrote (`Packed[uint2(5, 5)]`) and printing it tells whether writes persist in the
image - which separates a dispatch that does nothing from a readback copy that does nothing.

## Looking at the graph

The graph canvas can be driven like a user would scroll and zoom it. All positions are canvas
units - the same space as `posX`/`posY` in `getGraphState`.

- `select` takes `childId`, `childIds` (array), or both; `add: true` extends the selection
  instead of replacing it. Without ids it clears the selection. The result reports
  `selectedCount` and any ids that were `notFound`.
- `getGraphView` returns `scale`, `scrollX`/`scrollY` (canvas position of the window's top-left
  corner), the `visibleArea` rectangle, and the graph window's screen rect.
- `setGraphView` - absolute: `area` (`minX`,`minY`,`maxX`,`maxY`) to fit, or `centerX`/`centerY`
  and/or `scale`. Relative: `zoomBy` (factor around the view center), `scrollByX`/`scrollByY`.
  Absolute and relative values combine in one call.
- `focusGraphView` frames `childIds` if given, otherwise the selection, otherwise - or with
  `all: true` - the whole graph. `padding` (canvas units, default 100). `includeMissing: true`
  adds the stand-ins of operators whose symbol is missing; their ids also work in `childIds`.
- Both apply instantly by default so a capture right after is deterministic; pass `smooth: true`
  for the damped transition a user would see. Fitting an area needs the graph window's size, so
  `area` and `focusGraphView` answer with `appliesNextFrame` - `pumpFrames` (a few) before
  reading `getGraphView` or capturing.
- `getGraphState` lists operators whose symbol could not be found as `missingChildren`
  (`childId`, `symbolId`, `displayName`, position) with their `missingConnections`. They are not
  part of `children` / `connections`.

**Capturing the editor UI.** `screenshot` writes the output texture; `screenshotWindow` writes the
editor window's client area as the user sees it (`.png` or `.jpg` by extension). `region: "graph"`
crops to the graph canvas. It captures the last presented frame, so `pumpFrames` after view or
selection changes first. Windows-only (`PrintWindow`), and it fails while the window is minimized.

**A minimized editor stalls the bridge.** An editor launched from a background shell can come
up minimized; its frame loop pauses, so requests time out while the process still reports as
responding. Restore it without stealing focus - P/Invoke `ShowWindow(hwnd, 4)` from PowerShell - and retry.

## Hand-over and blocking dialogs

- `setAgentState` (`state`: `busy` | `ready` | `""`, optional `note`) drives the bridge
  icon in the app bar: magenta while an agent works, **green when it reports `ready`**.
  Send `ready` with a one-line note at the end of every verification round, before
  handing back to the user; any later request flips it to `busy` automatically.
- A modal message box (e.g. "can't create Input Definition for <Type>" when an op uses
  a Core type that isn't registered in `SymbolPackage.TypeRegistration.cs`) blocks the
  main thread, and with it the whole bridge: requests queue until the user closes it.
  There is no protocol call to dismiss it - register the type, or ask the user.

## Evaluation model (the part everyone trips over)

The editor is pull-based: **an operator only evaluates when something displays it each
frame**. Setting an input does not run the graph.

1. **Select to evaluate.** After building or changing a graph, `select` the op whose output
   you care about — the UI preview then pulls it every frame. Only then do `getOutput` /
   `screenshot` reflect current values.
2. **Pump frames after every change.** `pumpFrames` with count 10–25 after `setInput` /
   `select` / `openProject` before reading anything back.
3. **Trigger inputs need a flank.** A bool trigger fires on a false→true transition across
   frames: set `false`, pump, set `true`, pump. Setting `true` on an already-true input
   does nothing.
4. **Auto-save landmine.** `setInput` on symbols marks projects modified and the editor
   auto-saves. Do experiments in the **`_agentTests`** project (empty, fast to
   load, lives in the user projects folder outside the repo, and being editable it
   hot-reloads via `reload`), never in `Lib`, never in `playground`, never in a real
   user project. `playground` is the user's own scratch graph - probe chains left
   there are the agent's clutter in a graph someone is working in.
5. **The output camera persists — call `resetView` when screenshots look empty.**
   The view camera of a project's output window survives sessions; if it was ever
   dragged away, everything at the origin renders out of frame and screenshots
   show only the grid. `resetView` reframes the origin.
6. **Don't stack ops.** `addOp` without `posX`/`posY` starts a new row below the lowest
   op already in the graph (left-aligned, 200 px gap); `getGraphState` reports each
   child's `posX`/`posY`. Lay a chain out along that row with explicit `posX` steps
   from the returned position, and never reuse fixed coordinates across probe runs —
   the previous run's ops are still there, and a stack of ops on one spot is
   unreadable for the person reviewing the graph.
7. **`addOp` can steal the output view.** After adding an op, `screenshot` may fail
   with `NO_OUTPUT` because the new (non-renderable) op got focused. `pin` a
   renderable op (e.g. the draw op) to restore the output window.
8. **Hand-edited files vs. running editor.** Never hand-edit `.t3` / `.t3ui` / operator
   `.csproj` files while the editor has them loaded — it rewrites them on save. Close or
   cycle the editor first.

## Wire formats and addressing

- Values use Newtonsoft defaults: `Vector2/3/4` as `{"X":..,"Y":..}`, `List<int>` as
  `{"Values":[...]}` (see `Core/Model/SymbolPackage.TypeRegistration.cs`).
- `openProject` accepts a short-name prefix; created projects display as
  `"<name> (<namespace>)"`.
- Address ops by `childId` (GUID) from `getGraphState`; symbol names can be ambiguous
  after a symbol exists in two loaded packages — prefer ids then.

## Cycling the editor after a code change

Operator packages hot-reload via `reload`, but Editor/Core changes need a restart:

1. Send `shutdown` (fire-and-forget; the response may not arrive). Debug builds close
   immediately; teardown takes ~2–10 s — poll with `pgrep -x TiXL`. Never match on the full
   command line: `pgrep -f <path>` and `pkill -f <pattern>` also match the shell running them,
   so the wait never ends and the kill takes out your own command.
2. `dotnet build` the affected project. Never build the configuration of a still-running
   editor (Debug incremental is safe once it exited).
3. Relaunch with the flags above and wait for the port.

**Rebuild operator packages in both configurations.** Which one a Debug editor loads has differed
between setups, and a package left behind runs the previous code — or, after a change to a public Core API,
fails with `MissingFieldException` / `MissingMethodException` and takes the editor down. Build `Operators/Lib`,
`Operators/Video`, … with and without `-c Release`. A stack trace from the running editor is the quickest
check: its line numbers will match the old source.

## Running the visual reference test suite

- Quick protocol/graph checks: `dotnet test Tests/Editor.IntegrationTests --filter "Category!=VisualSuite"`.
- Full visual suite (~98 tests): `--filter "Category=VisualSuite"`. Requires a running or
  auto-launched editor (`TIXL_DEBUG_PORT` env var attaches to an existing one on that port).
- Individual tests carry stable hash ids (`#id` suffix in result lines). Known-flaky tests
  are muted via the `IgnoredTestIds` input on `[ExecuteTests]` — merge, don't replace, the
  existing list.
  `Tests/Editor.IntegrationTests/VisualSuiteTests.cs` shows the full
  select → flank-trigger → poll-results flow.
