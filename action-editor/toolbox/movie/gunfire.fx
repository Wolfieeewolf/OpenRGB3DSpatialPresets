# Name
name: Gunfire
description: A gun fires and bullets whip past you
section: movie

# Look
swatch: 255 200 96
icon: brush hot
icon: poly 0.06 0.5 0.34 0.36 0.26 0.14 0.48 0.32 0.62 0.12 0.62 0.36 0.94 0.5 0.62 0.62 0.62 0.86 0.46 0.68 0.26 0.86 0.34 0.62
icon: brush ink
icon: ellipse 0.34 0.38 0.26 0.24

# Start
seconds: 3
colors: FF7A10 FFC860 FFF0D0
towards: back

# Playback
space: world
shader: shots
knobs: direction
slider: many 60 | Shots | How fast it fires
slider: pace 90 | Pace | How fast the bullets fly
slider: long 10 | Length | How long their streaks are
slider: spread 35 | Spread | How far they stray from the direction
slider: muzzle 60 | Muzzle flash | Light of the gun at the centre
slider: aim 60 | Near your lights | How much of it goes to where your lights are
slider: room 50 | Room light | How strongly it lights the walls and your things
