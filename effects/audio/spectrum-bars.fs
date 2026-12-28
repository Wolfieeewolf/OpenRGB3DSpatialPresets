name: Spectrum Bars
class: SpectrumBars
category: Audio
description: A bar for every pitch, from the deepest bass to the highest hi-hat
audio_preset: spectrum
audio_media: bands
global: audio brightness size color fps bands
colors: FF3D6E FF9A3C FFE45C 3CE8A0 3A8BFF A65CFF
resolution: 48
slider: roll_speed 0 200 0 unit pct | Roll speed: | Scrolls the bar pattern along the spectrum axis over time.
param: audio_band_count
param: audio_roll_phase
param: size_audio
finish: audio
# Effect
void volumeMain(out vec4 out_color, in vec3 p01)
{
    float band_count = max(u_params[0], 1.0);
    float roll_phase = u_params[1];
    float size_m     = max(u_params[2], 0.35);

    /* Expand axis around centre; size drives how many bands are visible. */
    float span = max(1.0, 0.70 + 0.50 * size_m);
    float axis = clamp(0.5 + (p01.x - 0.5) * span, 0.0, 1.0);
    float axis_rolled = fract(axis + roll_phase + 1.0);

    float u = (floor(axis_rolled * band_count) + 0.5) / band_count;
    float band_value = texture(u_media, vec2(u, 0.5)).r;
    /* Host already applies noise gate + peak_boost to the texture - no second multiply here. */

    /* A light is on when it lies below the band's height. */
    float bt = clamp((band_value - p01.y) / 0.065 + 0.5, 0.0, 1.0);
    float bar = bt * bt * (3.0 - 2.0 * bt);

    /* Thinner radial influence - keeps column look, not radial blob. */
    vec3 c = p01 - vec3(0.5);
    float radial = clamp(length(c) / 0.8660254, 0.0, 1.0);
    float radial_profile = clamp(1.0 - radial * 0.40, 0.60, 1.0);

    float energy = band_value * bar * radial_profile;
    energy = clamp(energy, 0.0, 1.0);

    out_color = vec4(energy, axis_rolled, 0.0, 1.0);
}
