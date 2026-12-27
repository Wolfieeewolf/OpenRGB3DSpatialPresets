# Name
name: Meteor storm
description: Burning rocks tear through the room and hit the floor
section: movie

# Look
swatch: 255 144 32
icon: pen hot 0.05
icon: line 0.2 0.15 0.7 0.85
icon: line 0.45 0.1 0.85 0.7
icon: pen none 0
icon: brush ink
icon: ellipse 0.5 0.5 0.5 0.5

# Start
seconds: 7
colors: 501000 E03800 FF9020 FFF0D0
towards: right

# Playback
space: world
shader: meteors
knobs: direction
slider: many 55 | Meteors | How many fall
slider: aim 75 | Near your lights | How much of it goes to where your lights are
slider: room 65 | Room light | How strongly it lights the walls and your things
