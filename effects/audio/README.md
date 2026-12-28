# Audio

FFT-driven volumetric field effects. Each file uses `global: audio` and `finish: audio` (or `finish: light`), and the settings show "Listen to" for the channel it follows. All use `volumeMain(out vec4, in vec3 p01)`.

Prefer `resolution: 40`–`48` and the shared `vfx*` functions for soft edges when rewriting helpers. Keep beat / spectrum math; do not paste third-party Shadertoy sources.

| File | Description |
|------|-------------|
| `audio-level.fs` | The room fills with light as it gets louder |
| `audio-paint-brush.fs` | Ribbons that swing with bass, voices and drums |
| `audio-pulse.fs` | A wave for every beat: ring, ripples, both ways, starburst |
| `audio-chill.fs` | Background and gaming: drift, aurora, lanterns, game mood |
| `audio-club.fs` | Dance music: dance floor, lasers, tunnel, build and drop |
| `audio-concert.fs` | Rock and pop: stage wash, spotlights, flame jets, crowd |
| `audio-party.fs` | Disco and fun: chasing bulbs, mirror ball, confetti, jelly blobs |
| `audio-solo.fs` | One part of the music on one controller: glow, meter, middle out, runner, sparkle |
| `audio-sprites.fs` | Lights that move with the music: lofi, beat travel, beat dots, beat bubbles, flow |
| `audio-stage.fs` | Bass at the floor lights, hi-hats at the ceiling lights, the rest in between |
| `audio-strip-visualizer.fs` | Spectrum bars or scrolling spectrogram (strip-first) |
| `bass-punch.fs` | Every kick hits the room: thump, shockwave, air push, ground crack |
| `note-sparkle.fs` | Every note lights up: twinkles, fireflies, rising notes, halo, chord |
| `spectrum-bars.fs` | Spectrum bar graph across the zone |
