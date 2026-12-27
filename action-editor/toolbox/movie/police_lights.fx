# Name
name: Police lights
description: Turning lights sweep over the walls
section: movie

# Look
swatch: 8 48 255
icon: gradh 0.1 0.36 0.8 0.3 ink hot
icon: pie 0.12 0.2 0.76 0.8 0 180
icon: brush dim
icon: rect 0.08 0.62 0.84 0.16

# Start
seconds: 6
colors: FF0818 0830FF

# Playback
space: world
shader: beacons
slider: pace 50 | Pace | How fast they turn
slider: apart 70 | Apart | How far the two lamps are from each other
slider: wide 40 | Width | How wide the beams are
slider: room 40 | Glow | How much they light the rest of the room
