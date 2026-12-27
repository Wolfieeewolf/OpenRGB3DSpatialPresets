# Name
name: Simple fire
description: Heat that rises and flickers, for a strip or a single device
section: pixel

# Look
swatch: 255 90 20
icon: gradv 0.22 0.14 0.22 0.72 hot dim
icon: round 0.22 0.14 0.22 0.72 0.1
icon: gradv 0.52 0.32 0.22 0.54 hot dim
icon: round 0.52 0.32 0.22 0.54 0.1

# Playback
space: world

# Effect
t = time_ms * 0.001 * max(0.05, speed)
rise = 1 - height
flicker = fbm(nx * 5, height * 3 - t * 1.6, nz * 5, 3)
flicker = smoothstep(0.25, 0.75, flicker)
heat = clamp(rise * (0.25 + 0.95 * flicker), 0, 1)
if heat < 0.02
off
end
intensity = intensity * heat
paint(heat)
