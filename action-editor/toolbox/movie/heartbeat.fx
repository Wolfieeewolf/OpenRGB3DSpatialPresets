# Name
name: Heartbeat
description: The room beats like a heart and closes in on you
section: movie

# Look
swatch: 176 0 18
icon: brush ink
icon: ellipse 0.14 0.18 0.4 0.4
icon: ellipse 0.46 0.18 0.4 0.4
icon: poly 0.16 0.46 0.84 0.46 0.5 0.9
icon: pen hot 0.07
icon: line 0.24 0.5 0.4 0.5
icon: line 0.4 0.5 0.48 0.32
icon: line 0.48 0.32 0.56 0.64
icon: line 0.56 0.64 0.62 0.5
icon: line 0.62 0.5 0.78 0.5

# Start
seconds: 6
colors: 2A0004 B00012 FF3030

# Playback
space: world
shader: heartbeat
slider: pace 45 | Pace | How fast it beats
slider: panic 0 | Panic | How much faster it gets towards the end
slider: close 60 | Closing in | How much of the light stays at the walls
