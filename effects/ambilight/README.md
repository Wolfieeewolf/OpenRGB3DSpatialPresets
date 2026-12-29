# Ambilight

Looks made of what is on your screens (`global: screens`). The plugin captures them, cuts black bars off and hands the body up to four: `u_screen_count`, `screenPlace`, `screenAt`, `screenSoft` and the others in `resources/shaders/effects/field.glsl` in the plugin. Everything else is in these files.

| File | Description |
|------|-------------|
| `screen-mirror.fs` | The screen wrapped round the room, its closest edge, its real light, spread over your lights, or only its mood |
