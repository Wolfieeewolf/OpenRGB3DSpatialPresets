# Name
name: Confetti
description: Specks in random colours glow up and fade
section: volume

# Look
swatch: 255 80 160
icon: brush hot
icon: rect 0.18 0.18 0.16 0.16
icon: brush ink
icon: rect 0.62 0.32 0.16 0.16
icon: brush dim
icon: rect 0.36 0.66 0.16 0.16

# Playback
space: axis

# Effect
spd = max(0.05, speed)
period = max(60, floor(max(60, period_ms) / spd + 0.5))
local = max(0, time_ms)
epoch = floor(local / period)
roll = hash_byte(xor(seed, 12648430), epoch * period, period, 0)
density = clamp(min_intensity, 0.05, 0.95)
if roll > density
off
end
pick = hash_byte(xor(seed, 12648430), epoch * period, period, 8)
intensity = intensity * sin(fmod(local, period) / period * 3.14159265)
paint(pick)
