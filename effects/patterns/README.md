# Patterns

Each `.kernel` file is a pattern that plays through the whole room. The plugin uses it in two places: the **Patterns** effect, and **Pattern** under Colours and patterns, where it colours any other effect.

The header has `name:`, `index:` (its place in the list; every number once) and `colors:` (its own colours, dark to bright, up to 8). Below that are a few lines of GLSL that run at every light and set:

- `k`: how bright it is there, from -1 (dark) to 1.
- `tone`: which of the colours, from 0 to 1. Leave it out and it goes with the brightness.

What the lines can use:

| Word | Meaning |
|------|---------|
| `s01` | 0..1 along the way the pattern runs (**Layout**). Round the walls it starts over without a seam |
| `t01`, `u01` | 0..1 across it: normally up, and away from the wall |
| `tall` | `t01 * tall` measures like `s01`, for shapes that must stay round |
| `r` | how many repeats fit along the way; `s01 * r` counts them. Round the walls it is a whole number |
| `q` | the place itself (x, y, z); 1 is as long as one repeat. For noise, without any seam |
| `gap` | how far your lights are apart, in repeats: keep shapes at least that wide |
| `ph`, `tsec` | clocks that follow Speed |
| `u_phase` | `fract(s01 * r + ph)` |

Also there: `TWO_PI`, `fractf()`, `hash11()`, `smstep()` and the plugin's `vfx…` functions, such as `vfxNoise3()`, `vfxHash21()` and `vfxLoop01()`.

Patterns change smoothly: fade things in and out, never flash. The ideas come from strip libraries such as Pixelblaze, WLED and FastLED; the code must be your own.
