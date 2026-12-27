# Name
name: Room glow
description: The walls glow in your colours, in slow clouds
section: movie

# Look
swatch: 32 128 208
icon: pen hot 0.04
icon: ellipse 0.5 0.5 0.7 0.7
icon: pen none 0
icon: brush ink
icon: ellipse 0.5 0.5 0.45 0.45

# Start
seconds: 10
colors: 103070 2080D0 80D0FF

# Playback
space: world
shader: glow
slider: layers 0 | Layers | 0 = clouds, 100 = the colours lie from floor to ceiling
slider: breathe 20 | Breathing | How much it swells and sinks
