# Movie Sync authoring

## Sidecar cues

Place `Movie.movie_sync.json` next to the video. Each cue's `effect_id` must exist in the Movie Sync catalog (`movie-sync/catalog.json`).

**Author while watching (VLC):** install `movie-sync/vlc/openrgb_movie_sync_author.lua` as a VLC extension (plus the shared `openrgb_sdk.lua` module), keep OpenRGB's SDK server started and Movie Sync's Script API on, mark start/end on the playhead, pick a catalog look, and save. See [vlc/README.md](../vlc/README.md). Hand-editing JSON is still fine.

## Looks

1. Author in **Action Editor** → **Save for → Movie Sync** → pick a category
2. Or drop `*.action.json` under `movie-sync/effects/<category>/`
3. Reload the Movie Sync catalog in the effect UI

```text
movie-sync/
  catalog.json
  effects/
    action/
    space/
    nature/
    mood/
  vlc/
```

Looks use the same file format as trigger actions (`openrgb3d.action` v5):

- `movie-sync/effects/_template.action.json`
- `triggers/effects/_template.action.json`

Tools (`.fx`): `action-editor/toolbox/`. For scenes use the **Movie** section: those effects fill the room round you. The basic ones (`solid`, `wipe`, `pulse`) stay flat.

Good ones to start from: `action/explosion`, `space/hyperspace` and `nature/thunderstorm` under `movie-sync/effects/`.
