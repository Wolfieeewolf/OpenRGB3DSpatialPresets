# Name
name: Wave
class: Wave
category: Volume
description: Soft traveling room wave that stays lit on sparse LED grids (denser atlas + vfx soft edges)
global: speed brightness frequency size scale fps color surface position strip bands thickness edge
resolution: 48
pattern_label: Style:
pattern_key: wave_style
pattern: Sinus (Mega-Cube) | Classic mega-cube style sinusoid in radius and travel.
pattern: Radial (concentric) | Concentric ripples from the horizontal center.
pattern: Linear (flat wave) | Plane wave along the direction slider.
pattern: Ocean drift (waves) | Layered ocean-like motion with softer peaks.
pattern: Gradient wave | Smoother gradient roll without sharp crests.
slider: wave_amplitude 20 200 100 unit pct | Amplitude: | Peak height of the surface
slider: wave_direction_deg 0 360 0 | Wave direction: | Direction of the linear wave
param: motion_clock
param: wave_freq
param: unit wave_amplitude
param: pattern
param: deg wave_direction_deg
param: gthickness
param: size
colors: 0C4A6E 0369A1 0EA5E9 38BDF8 BAE6FD F0F9FF
finish: hex

# Effect
void volumeMain(out vec4 out_color, in vec3 p01)
{
    /* Continuous motion_clock - no progress wrap flash. */
    float travel = u_params[0] * 1.15;
    float freq = max(u_params[1], 0.2) / clamp(u_params[6], 0.4, 2.5); /* Pattern size */
    float amp = max(u_params[2], 0.2);
    int style = int(u_params[3] + 0.5);
    float dir_rad = u_params[4];
    float sigma = max(u_params[5], 0.032);

    vec3 l = p01 * 2.0 - 1.0;
    float r = length(l.xz);
    float wave_pos = cos(dir_rad) * l.x + sin(dir_rad) * l.z;
    float phase = travel;
    float surface_y;

    if(style == 1)
        surface_y = amp * sin(freq * r * 3.0 + travel);
    else if(style == 2)
        surface_y = amp * sin(freq * wave_pos * 4.0 + travel);
    else if(style == 3)
        surface_y = amp * (sin(freq * r + travel) * 0.5 +
                           sin(phase * 0.7 + freq * r * 1.5 + travel * 1.2) * 0.3 +
                           sin(phase * 0.5 + r * 2.0 + travel * 0.8) * 0.2);
    else if(style == 4)
        surface_y = amp * (0.5 + 0.5 * sin(freq * r + wave_pos * 2.0 + travel));
    else
        surface_y = amp * sin(freq * r + wave_pos * 2.0 + travel);

    float d = abs(l.y - surface_y);
    float soft = max(sigma, 0.032);
    float intensity = vfxCoreRim(d, soft);
    float pos_norm = clamp((surface_y / amp + 1.0) * 0.5, 0.0, 1.0);
    out_color = vec4(intensity, pos_norm, clamp(pow(clamp(intensity, 0.0, 1.0), 1.35) * 0.92, 0.0, 1.0), 1.0);
}
