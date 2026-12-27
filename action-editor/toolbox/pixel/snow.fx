# Name
name: Simple snow
description: Flakes that fall over a strip or a single device
section: pixel

# Look
swatch: 220 235 255
icon: pen hot 0.06
icon: line 0.22 0.28 0.38 0.28
icon: line 0.3 0.16 0.3 0.4
icon: line 0.62 0.42 0.78 0.42
icon: line 0.7 0.3 0.7 0.54
icon: line 0.42 0.72 0.58 0.72
icon: line 0.5 0.6 0.5 0.84

# Playback
space: world

# Effect
u = nx
v = nz
if height == nx
u = nz
v = ny
end
if height == nz
v = ny
end
# Two flakes for each column of lights, each at its own pace
one = hash01_mix(floor(u * 12), floor(v * 12), 17)
two = hash01_mix(floor(u * 12), floor(v * 12), 91)
t = time_ms * 0.001 * max(0.05, speed)
fall_a = fmod(t * (0.13 + 0.12 * one) + two, 1)
fall_b = fmod(t * (0.1 + 0.14 * two) + one + 0.45, 1)
flake_a = gauss(height - 1 + fall_a, 0.07) * smoothstep(0, 0.1, fall_a) * smoothstep(1, 0.92, fall_a)
flake_b = 0.6 * gauss(height - 1 + fall_b, 0.05) * smoothstep(0, 0.1, fall_b) * smoothstep(1, 0.92, fall_b)
light = max(flake_a, flake_b)
if light < 0.02
off
end
intensity = intensity * min(1, light)
paint(one)
