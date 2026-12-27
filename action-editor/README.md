# Action Editor Tools

`.fx` tools under `toolbox/<section>/`. The ones in `movie/` are real 3D effects: each `.fx` names a shader (`.fs`)
beside it and brings its own sliders. How to write one: the plugin's `Documentation/effect-event-maker.md`.

User files (same paths the plugin writes under AppData):

- `action-editor/gradients.json`
- `action-editor/colors.json`
- `action-editor/curves.json`

These appear next to `toolbox/` after the first save in the editor - not inside `toolbox/`.

Authoring palette only. Finished timelines go to:

- `triggers/effects/` - Trigger actions
- `movie-sync/effects/<category>/` - Movie Sync looks
