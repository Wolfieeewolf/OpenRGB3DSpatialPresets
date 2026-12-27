# Name
name: Portal
description: A burning ring opens in the air and throws sparks
section: movie

# Look
swatch: 255 160 48
icon: pen hot 0.05
icon: ellipse 0.5 0.5 0.45 0.45
icon: ellipse 0.5 0.5 0.22 0.22
icon: pen none 0
icon: brush ink
icon: ellipse 0.5 0.5 0.35 0.35

# Start
seconds: 8
colors: 7A1400 F05000 FFA030 FFF0C0
towards: back

# Playback
space: world
shader: portal
knobs: direction
slider: size 50 | Size | How big the ring is
slider: spin 55 | Spin | How fast it turns
slider: sparks 60 | Sparks | How many fly off
slider: aim 45 | Near your lights | How much of it goes to where your lights are
slider: room 60 | Room light | How strongly it lights the walls and your things
