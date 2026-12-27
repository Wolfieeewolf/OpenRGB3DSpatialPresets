# Name
name: Hyperspace jump
description: Stars stretch into lines and you fly through a tunnel of light
section: movie

# Look
swatch: 154 208 255
icon: gradr 0.3 0.3 0.4 0.4 hot dim
icon: ellipse 0.38 0.38 0.24 0.24
icon: pen hot 0.06
icon: line 0.38 0.38 0.08 0.1
icon: line 0.62 0.38 0.92 0.12
icon: line 0.36 0.62 0.1 0.9
icon: line 0.64 0.62 0.9 0.88
icon: pen ink 0.05
icon: line 0.5 0.32 0.5 0.06
icon: line 0.5 0.68 0.5 0.94
icon: line 0.32 0.5 0.06 0.5
icon: line 0.68 0.5 0.94 0.5

# Start
seconds: 10
colors: 1230B0 3A7BFF 9AD0FF F2F8FF

# Playback
space: world
shader: hyperspace
slider: before 40 | Before the jump | How much of the clip you drift among the stars first (0 = already flying)
slider: after 25 | After the jump | How much of the clip is left when you drop out of it (0 = keep flying)
slider: pace 50 | Pace | How fast you fly
slider: tunnel 65 | Tunnel | How strong the tunnel of light is
slider: aim 60 | Near your lights | How much of it goes to where your lights are
