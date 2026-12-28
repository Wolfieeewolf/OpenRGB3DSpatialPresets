name: Audio Level
class: AudioLevel
category: Audio
description: Your room fills up with light as the music gets louder
audio_preset: level
global: audio speed brightness size path fps bands color
colors: 2ED96B FFD23A FF3B3B
resolution: 48
speed: 40
slider: wave_amount 0 50 12 unit pct | Waves: | How much the top of the light sloshes about.
slider: edge_soft 2 50 12 unit pct | Edge softness: | How softly the light ends at the top.
param: audio_fill
param: cent wave_amount
param: cent edge_soft
param: path_axis
param: size_star
param: motion_clock
finish: audio
# Effect
void volumeMain(out vec4 out_color, in vec3 p01)
{
    float level = clamp(u_params[0], 0.0, 1.0);
    float edge = max(u_params[2], 0.01);
    int path_axis = int(floor(u_params[3] + 0.5));
    float t = u_params[5];
    vec3 p = path_axis == 0 ? p01.xyz : (path_axis == 2 ? p01.zyx : p01.yxz); /* x is the way it fills */

    /* Waves run both ways across the top, higher when it is loud. */
    vec2 at = p.yz * 6.2831853 / clamp(u_params[4], 0.35, 2.5);
    float wave = 0.5 * sin(at.x + 2.6 * t) + 0.3 * sin(1.7 * at.y - 2.1 * t) + 0.2 * sin(1.3 * (at.x + at.y) + 3.4 * t);
    float top = level * (1.0 + 0.5 * edge) + clamp(u_params[1], 0.0, 0.5) * smoothstep(0.0, 0.25, level) * (0.4 + 0.6 * level) * wave;
    float off = (top - p.x) / edge;
    float body = smoothstep(-0.5, 0.5, off) * smoothstep(0.0, 0.04, level);
    float crest = exp(-off * off) * smoothstep(0.02, 0.2, level);

    /* A meter: the first colour at the start, the last one at the far end. */
    out_color = vec4(clamp(0.75 * body + 0.35 * crest, 0.0, 1.0), clamp(p.x, 0.0, 1.0), 0.0, 1.0);
}
