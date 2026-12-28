name: Audio Paint Brush
class: AudioPaintBrush
category: Audio
description: Ribbons of light swing through the room - the bass, the voices and the drums each pull their own way
audio_preset: spectrum
global: audio speed brightness detail size color bands thickness fps
resolution: 48
rainbow: true
slider: chaos 0 150 45 unit pct | Phase chaos: | How far apart the ribbons swing.
slider: ribbon_count 1 4 3 | Ribbons: | How many ribbons there are.
param: audio_bass
param: audio_mid_val
param: audio_hi_val
param: audio_tboost
param: gthickness
param: size_audio
param: detail_norm
param: hue_scroll_s
param: cent chaos
param: raw ribbon_count
finish: audio
# Effect
float softband(float d, float w)
{
    float hw = max(w, 0.010);
    float t = 1.0 - smoothstep(0.0, hw, abs(d));
    return t * t;
}
void volumeMain(out vec4 out_color, in vec3 p01)
{
    float bass = clamp(u_params[0], 0.0, 1.0);
    float mid = clamp(u_params[1], 0.0, 1.0);
    float treble = clamp(u_params[2], 0.0, 1.0);
    float tboost = fract(u_params[3] * 0.1591549) * 6.2831853;
    float thick = max(u_params[4], 0.015);
    float size_m = clamp(u_params[5], 0.35, 2.0);
    float detail = clamp(u_params[6], 0.05, 1.0);
    float hue_scroll = fract(u_params[7]);
    float chaos = clamp(u_params[8], 0.0, 1.5);
    float n_rib = clamp(u_params[9], 1.0, 4.0);

    vec3 p = (p01 - 0.5) * 2.0;
    float half_w = max(max(0.10, thick * mix(1.3, 0.6, detail)), 2.0 * min(u_light_gap, 0.12)); /* wide enough for LEDs that sit far apart */
    float best = 0.0;
    float best_h = 0.0;
    float audio = max(bass, max(mid, treble));
    /* Size 100 should sweep most of the room; audio fattens the orbit. */
    float amp = (0.58 + 0.42 * bass + 0.22 * mid + 0.12 * audio) * size_m;

    for(int r = 0; r < 4; r++)
    {
        float fr = float(r);
        float slot_on = 1.0 - step(n_rib, fr);
        float phase = fr * 1.57 + chaos * fr * 0.7;
        float best_seg = 0.0;
        float best_u = 0.0;
        vec3 from = vec3(0.0);
        for(int i = 0; i < 12; i++)
        {
            float u = float(i) / 11.0;
            float a = tboost + u * 6.2831853 + phase;
            vec3 c = vec3(
                sin(a * (1.0 + 0.35 * fr) + mid * 1.2) * amp,
                sin(a * (1.3 + 0.2 * fr) + bass * 2.0 + phase) * amp * (0.55 + 0.35 * bass),
                cos(a * (0.85 + 0.25 * fr) + treble * 1.5) * amp);
            /* The ribbon runs straight from one point to the next. */
            vec3 along = c - from;
            float at = i == 0 ? 1.0 : clamp(dot(p - from, along) / max(dot(along, along), 1e-5), 0.0, 1.0);
            float d = i == 0 ? length(p - c) : length(p - mix(from, c, at));
            from = c;
            float glow = max(softband(d, half_w * (1.0 + 0.40 * treble)), 0.55 * exp(-d / (3.0 * half_w))); /* and its light on what is near */
            if(glow > best_seg)
            {
                best_seg = glow;
                best_u = i == 0 ? u : u - (1.0 - at) / 11.0;
            }
        }
        float seg = best_seg * slot_on;
        best = max(best, seg);
        if(seg >= best - 1e-5)
            best_h = vfxLoop01(2.0 * best_u + fr * 0.33 + 2.0 * hue_scroll); /* once round the ribbon */
    }

    float gain = 0.50 + 1.10 * audio;
    float intensity = clamp(best * gain, 0.0, 1.0);
    out_color = vec4(intensity, best_h, 0.0, 1.0);
}
