# Name
name: Fire
description: Flames that burn round you, under your lights or in one place
section: movie

# Look
swatch: 255 138 24
icon: gradv 0.2 0.1 0.6 0.8 dim ink
icon: poly 0.5 0.06 0.66 0.34 0.8 0.42 0.82 0.7 0.68 0.92 0.32 0.92 0.18 0.7 0.24 0.44 0.38 0.5
icon: brush hot
icon: poly 0.52 0.46 0.64 0.68 0.6 0.88 0.4 0.88 0.36 0.7

# Start
seconds: 8
colors: 6A0600 C81E00 FF4A00 FF8A18 FFC24A FFEBC0

# Playback
space: world
shader: fire
slider: fire 60 | Fire | How high and strong it burns
slider: around 100 | Around you | 0 = one fire at the centre, 100 = along the walls with you inside
slider: embers 50 | Embers | How many embers fly up
slider: aim 40 | Near your lights | How much of it goes to where your lights are
slider: room 60 | Room light | How strongly it lights the walls and your things
