# Reactive

Looks that start where you press a key, a mouse button or a gamepad button (`global: presses`). The plugin reads the devices and tells the body only where each press was and when, never which key: `u_press_count`, `u_press_info` and `u_presses` (see `resources/shaders/effects/field.glsl` in the plugin). Everything else is in these files.

| File | Description |
|------|-------------|
| `press-waves.fs` | Ripples that bounce off the walls, blasts, walls of light |
| `press-pulse.fs` | One clean pulse from every press: a ring, a filled wave, a shock or a tap, in many shapes |
| `press-glow.fs` | Keys that glow, ink that spreads, sparks that fly |
