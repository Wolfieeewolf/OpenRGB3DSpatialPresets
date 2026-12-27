# Name
name: Snowstorm
description: Snow, from a few soft flakes to a storm that blows past you
section: movie

# Look
swatch: 168 200 240
icon: pen dim 0.05
icon: line 0.08 0.3 0.6 0.18
icon: line 0.3 0.62 0.92 0.48
icon: line 0.06 0.86 0.5 0.76
icon: pen none 0
icon: brush hot
icon: ellipse 0.62 0.1 0.16 0.16
icon: ellipse 0.14 0.42 0.18 0.18
icon: ellipse 0.66 0.64 0.2 0.2
icon: ellipse 0.38 0.3 0.12 0.12

# Start
seconds: 8
colors: 5A78B4 A8C8F0 FFFFFF
towards: right

# Playback
space: world
shader: blizzard
knobs: direction
slider: many 60 | Snow | How much there is
slider: wind 55 | Wind | 0 = it falls softly, 100 = a storm along the direction
slider: aim 50 | Near your lights | How much of it goes to where your lights are
slider: room 55 | Room light | How strongly it lights the walls and your things
