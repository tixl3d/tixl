# Lib.flow

## Sub-namespaces

- [Lib.flow.context](context/README.md)
- [Lib.flow.skillQuest](skillquest/README.md)

## Operators

- [**BlendScenes**](BlendScenes.md) — Uses a float index to alpha blend between draw scenes.
- [**ExecRepeatedly**](ExecRepeatedly.md) — Controls how often the connected subgraph is executed per frame.
- [**Execute**](Execute.md) — Executes the connected commands and then restores the graphics context. It can be used for grouping or activating and deactivating parts of graphs.
- [**ExecuteOnce**](ExecuteOnce.md) — Obsolete. Use [Execute] or [RenderTarget] with [Once] connected to IsEnabled.
- [**LoadSoundtrack**](LoadSoundtrack.md) — Does nothing. It only points out that, unlike meshes, images and other assets, audio files are added via the "Playback Settings".
- [**LogMessage**](LogMessage.md) — Prints a message to the console log when evaluated and executes the connected subgraph.
- [**Loop**](Loop.md) — Executes the subgraph multiple times. This can be useful for iterating a drawing function.
- [**Once**](Once.md) — Outputs true for a single update when the Trigger input changed, otherwise false.
- [**ResetSubtreeTrigger**](ResetSubtreeTrigger.md) — Forces the complete connected subtree to be invalidated and re-evaluated when Trigger is set.
- [**Switch**](Switch.md) — Switches between connected command graphs. Can be used to "cut" between scenes.
- [**TimeClip**](TimeClip.md) — Creates a time clip bar within the DopeView of the Timeline, similar to how video editing apps show clips.
- [**TimeClipPlayer**](TimeClipPlayer.md) — Renders timeline Command time clips. With AutoCollect on (default) it executes every unwired time clip in the same composition — no wiring needed. Specific clip outputs can also be wired into it for explicit control.

---

*Auto-generated from the operator library.*
