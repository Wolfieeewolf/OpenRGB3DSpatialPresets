# Name
name: Lightning
description: Lightning strikes at the start of the clip and lights the room
section: movie

# Look
swatch: 156 200 255
icon: pen hot 0.05
icon: line 0.35 0.15 0.55 0.45
icon: line 0.55 0.45 0.4 0.8
icon: line 0.55 0.45 0.75 0.7
icon: pen none 0
icon: brush ink
icon: ellipse 0.5 0.5 0.4 0.5

# Start
seconds: 4
colors: 1B2A6B 4338CA 9CC8FF EAF3FF

# Playback
space: world
shader: lightning
slider: often 0 | More strikes | 0 = one strike, higher = again and again
slider: forks 65 | Forks | How far the branches reach
slider: clouds 45 | Clouds | How deep the clouds hang
slider: aim 80 | Near your lights | How much of it goes to where your lights are
slider: room 70 | Room light | How strongly it lights the walls and your things
