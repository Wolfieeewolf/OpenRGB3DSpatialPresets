# Name
name: White flash
description: The whole room lights up at once and fades
section: movie

# Look
swatch: 255 240 216
icon: pen hot 0.05
icon: ellipse 0.5 0.5 0.55 0.55
icon: pen none 0
icon: brush ink
icon: ellipse 0.5 0.5 0.35 0.35

# Start
seconds: 1
colors: FFB060 FFF0D8 FFFFFF

# Playback
space: world
shader: flash
slider: glow 45 | Afterglow | How slowly it fades
slider: white 70 | White | How white it is at its brightest
