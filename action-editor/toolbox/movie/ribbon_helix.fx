# Name
name: Neon coil
description: Glowing tubes wind round you like a coil
section: movie

# Look
swatch: 32 160 255
icon: pen hot 0.05
icon: ellipse 0.5 0.2 0.35 0.12
icon: ellipse 0.5 0.5 0.35 0.12
icon: ellipse 0.5 0.8 0.35 0.12
icon: pen none 0
icon: brush ink
icon: ellipse 0.5 0.5 0.4 0.55

# Start
seconds: 8
colors: 53FF60 20A0FF
towards: right

# Playback
space: world
shader: tubes
knobs: direction
slider: strands 40 | Tubes | How many there are
slider: coil 100 | Coil | 0 = they wander, 100 = they wind round you
slider: thick 50 | Width | How thick they are
slider: room 50 | Room light | How strongly it lights the walls and your things
