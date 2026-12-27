# Name
name: Fly-by
description: Something big and bright roars past you
section: movie

# Look
swatch: 80 160 255
icon: pen dim 0.08
icon: line 0.06 0.36 0.4 0.42
icon: line 0.04 0.56 0.4 0.54
icon: line 0.1 0.76 0.42 0.64
icon: pen none 0
icon: brush hot
icon: ellipse 0.44 0.34 0.4 0.34

# Start
seconds: 2.5
colors: 2040FF 50A0FF FFFFFF
towards: back

# Playback
space: world
shader: flyby
knobs: direction
slider: size 55 | Size | How big it is
slider: high 45 | Height | How high over you it passes
slider: tail 55 | Tail | How long its tail is
slider: sparks 45 | Sparks | How many sparks it drops
slider: room 75 | Room light | How strongly it lights the walls and your things
