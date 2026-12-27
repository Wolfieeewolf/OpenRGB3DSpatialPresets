# Name
name: Neon cables
description: Loose glowing cables wander through the room
section: movie

# Look
swatch: 128 64 255
icon: pen hot 0.05
icon: line 0.12 0.35 0.88 0.55
icon: line 0.15 0.55 0.85 0.40
icon: line 0.18 0.70 0.82 0.65
icon: pen none 0
icon: brush ink
icon: ellipse 0.5 0.5 0.55 0.32

# Start
seconds: 8
colors: 26BFFF 8040FF FF40A0
towards: right

# Playback
space: world
shader: tubes
knobs: direction
slider: strands 100 | Cables | How many there are
slider: coil 15 | Coil | 0 = they wander, 100 = they wind round you
slider: thick 35 | Width | How thick they are
slider: room 50 | Room light | How strongly it lights the walls and your things
