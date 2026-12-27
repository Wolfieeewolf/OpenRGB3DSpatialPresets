# Name
name: Scan beam
description: A sheet of light sweeps the room from one side to the other
section: movie

# Look
swatch: 0 176 224
icon: pen hot 0.05
icon: line 0.15 0.5 0.85 0.5
icon: pen none 0
icon: brush ink
icon: ellipse 0.5 0.5 0.6 0.22

# Start
seconds: 2
colors: 003A60 00B0E0 A0FFFF
towards: right

# Playback
space: world
shader: scan
knobs: direction
slider: wide 35 | Width | How thick the sheet is
slider: back 0 | Back again | How often it turns round
slider: lines 45 | Lines | Fine lines that glow on where it has been
