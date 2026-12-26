# Volume

Soft 3-D field effects. Each `.fs` file implements `volumeMain(out vec4 out_color, in vec3 p01)` where `p01` is the LED position normalized to `[0,1]³` within the occupancy atlas.

## Atlas / VFX

- Prefer `resolution: 40`–`48` (engine max **64**; default assist is 32). Denser atlas = cleaner shells on the room grid overlay without changing LED point-eval.
- The host injects the shared `vfx*` functions (`resources/shaders/effects/vfx.glsl` in the plugin). Prefer `vfxCoreRim` / `vfxShell` / `vfxSoftBand` / `vfxFbm3` / `vfxHash*` for soft edges and noise instead of one-off helpers.
- Keep look math; do not paste Shadertoy / CC BY-NC-SA sources (see repo CREDITS and plugin shader-conversion.md). Ideas-only `# Source:` lines are fine.

- Many moving things (bubbles, sparks, stars): work each one out once a frame in `particleMain` and read it back with `particle(i, 0..3)`. See `bouncing-ball.fs` and the plugin's `Documentation/effects-engines.md`.
- Thousands of sparks, flames or dust: `particles: 6144` draws what `particleMain` gives as glowing particles that light the room. See `noise_fire_column.fs`.
- Real light: `finish: light` fades to black the way light does, and `speed: 40` makes a look move at once.
- Go where the lights are: `vfxLightPlace` and `vfxLightsNear` know the user's setup. New looks have **Near your lights** (`aim`) and **Room light** (`room_light`) sliders, with the same names everywhere. See `rotating-cone.fs`.

## Output

- `out_color.r` = intensity (brightness gate)
- `out_color.g` = gradient / palette driver (meaning varies by `finish:`)
- `out_color.b` = gloss / highlight driver for **Style: Rich** (Flat ignores it and stays colour × intensity)
- `finish:` selects the host coloring pipeline (`light`, `hex`, `atlas`, `depth`, `surface`, `rgb`, `audio`). With `light`, the three are how much light, its place on the colours and how white hot

## Colors (Source × Style)

Effect Colors panel:

| Axis | Options | Notes |
|------|---------|--------|
| **Source** | Look / Custom / Rainbow | Look = authored `colors:` ramp; Custom = your stops; Rainbow = spectrum |
| **Style** | Flat / Rich | Flat = simple fills (Basic); Rich = shade + highlights. Both stay available. |

Default for volume looks is **Look + Rich**. Flat and Rainbow Basic remain one click away. Hue/Sat tint Look and Custom; Reset to Look restores authored stops.

Globals (Speed / Size / Scale / Detail / Thickness / …) plus each look’s `slider:` / `param:` cover tweaks. Add a look slider when globals cannot express a distinct knob. A knob only some modes use gets `@mode_key:0,2` (entries counted from 0) before the first `|` of its `slider:` line, after the start value of its `combo:` or behind its `global:` name (`path@mode:0,1`): it then shows only in those modes. The smoke test checks these.
