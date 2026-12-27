# Name
name: Explosion
description: A fireball swells and burns out, with sparks thrown past you
section: movie

# Look
swatch: 255 90 0
icon: pen hot 0.05
icon: ellipse 0.5 0.5 0.12 0.12
icon: pen none 0
icon: brush ink
icon: ellipse 0.5 0.5 0.42 0.42
icon: ellipse 0.5 0.5 0.62 0.62

# Start
seconds: 2.5
colors: 3A0A00 C81E00 FF5A00 FFB040 FFF0C8

# Playback
space: world
shader: explosion
slider: fire 65 | Fireball | How big and bright the burning gas is
slider: sparks 70 | Sparks | How many sparks fly
slider: aim 50 | Near your lights | How much of it goes to where your lights are
slider: room 70 | Room light | How strongly it lights the walls and your things
