# Name
name: Laser bolts
description: Bolts of light fly past you
section: movie

# Look
swatch: 255 80 48
icon: pen ink 0.1
icon: line 0.06 0.3 0.42 0.42
icon: line 0.58 0.7 0.94 0.82
icon: pen hot 0.1
icon: line 0.5 0.22 0.9 0.34
icon: line 0.1 0.62 0.46 0.74

# Start
seconds: 4
colors: FF1020 FF5030
towards: back

# Playback
space: world
shader: shots
knobs: direction
slider: many 60 | Shots | How many are in the air
slider: pace 45 | Pace | How fast they fly
slider: long 45 | Length | How long each bolt is
slider: spread 20 | Spread | How far they stray from the direction
slider: muzzle 0 | Muzzle flash | Light of the gun at the centre
slider: aim 70 | Near your lights | How much of it goes to where your lights are
slider: room 75 | Room light | How strongly it lights the walls and your things
