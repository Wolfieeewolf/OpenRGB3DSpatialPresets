# Name
name: Balls
description: Four glowing balls that go from wall to wall
section: pixel

# Look
swatch: 80 140 255
icon: brush hot
icon: ellipse 0.1 0.14 0.4 0.4
icon: brush ink
icon: ellipse 0.5 0.46 0.4 0.4

# Playback
space: world
knobs: pulse

# Effect
rad = clamp(pulse * 0.8, 0.25, 0.55)
t = time_ms * 0.00035 * max(0.05, speed)
best = 1
which = 0
i = 0
while i < 4
ph = i / 4
cx = 0.5 + 0.5 * sin((t + ph) * 6.2831853)
cy = 0.5 + 0.5 * cos((t * 1.2 + ph) * 6.2831853)
cz = 0.5 + 0.5 * sin((t * 0.85 + ph * 1.7) * 6.2831853)
ddx = nx - cx
ddy = ny - cy
ddz = nz - cz
diag = max(0.00001, sqrt(span_x * span_x + span_y * span_y + span_z * span_z))
eps = diag * 0.02
if span_x <= eps
ddx = 0
end
if span_y <= eps
ddy = 0
end
if span_z <= eps
ddz = 0
end
far = sqrt(ddx * ddx + ddy * ddy + ddz * ddz)
if far < best
best = far
which = ph
end
i = i + 1
end
if best > rad
off
end
intensity = intensity * smoothstep(rad, rad * 0.25, best)
paint(which + 0.125)
