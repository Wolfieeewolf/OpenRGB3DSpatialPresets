# Name
name: Neon tube
description: A glowing tube winds through the room
section: movie

# Look
swatch: 96 64 255
icon: pen hot 0.05
icon: line 0.18 0.55 0.82 0.45
icon: pen none 0
icon: brush ink
icon: ellipse 0.5 0.5 0.55 0.28

# Start
seconds: 8
colors: F967FB 6040FF
towards: right

# Playback
space: world
shader: tubes
knobs: direction
slider: strands 0 | Tubes | How many there are
slider: coil 30 | Coil | 0 = they wander, 100 = they wind round you
slider: thick 50 | Width | How thick they are
slider: room 50 | Room light | How strongly it lights the walls and your things
