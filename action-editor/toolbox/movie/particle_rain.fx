# Name
name: Rain
description: Rain falls through the room and splashes on the floor
section: movie

# Look
swatch: 140 190 255
icon: pen hot 0.04
icon: line 0.3 0.15 0.3 0.85
icon: line 0.5 0.1 0.5 0.9
icon: line 0.7 0.2 0.7 0.8
icon: pen none 0
icon: brush ink
icon: ellipse 0.5 0.5 0.55 0.55

# Start
seconds: 8
colors: 16305A 3C78C8 8CBEFF E0F0FF
towards: right

# Playback
space: world
shader: rain
knobs: direction
slider: many 60 | Rain | How hard it rains
slider: wind 15 | Wind | How far it is blown along the direction
slider: splash 60 | Splashes | How high drops jump up again
slider: aim 60 | Near your lights | How much of it goes to where your lights are
slider: room 55 | Room light | How strongly it lights the walls and your things
