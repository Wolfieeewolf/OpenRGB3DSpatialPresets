# Name
name: Rolling fog
description: Fog creeps over the floor and climbs the walls
section: movie

# Look
swatch: 64 96 122
icon: brush dim
icon: round 0.06 0.2 0.7 0.16 0.08
icon: brush ink
icon: round 0.22 0.42 0.72 0.18 0.08
icon: brush hot
icon: round 0.06 0.66 0.78 0.18 0.08

# Start
seconds: 12
colors: 20384E 5A8AA8 C8E8F0
towards: right

# Playback
space: world
shader: fog
knobs: direction
slider: high 45 | Height | How high it stands
slider: wind 45 | Wind | How fast it drifts along the direction
slider: glow 55 | Glow | How strongly something shines inside it
