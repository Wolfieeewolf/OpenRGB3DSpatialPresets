# Name
name: Embers
description: Glowing embers whirl up past you
section: movie

# Look
swatch: 255 154 48
icon: pen hot 0.05
icon: ellipse 0.3 0.7 0.08 0.08
icon: ellipse 0.55 0.45 0.07 0.07
icon: ellipse 0.72 0.25 0.06 0.06
icon: pen none 0
icon: brush ink
icon: ellipse 0.5 0.5 0.5 0.5

# Start
seconds: 10
colors: 5A0C00 E04A00 FF9A30 FFE0A0
towards: right

# Playback
space: world
shader: embers
knobs: direction
slider: many 55 | Embers | How many there are
slider: wind 15 | Wind | How far they are blown along the direction
slider: aim 50 | Near your lights | How much of it goes to where your lights are
slider: room 60 | Room light | How strongly it lights the walls and your things
