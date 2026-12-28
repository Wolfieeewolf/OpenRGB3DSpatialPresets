# Name
name: Audio Stage
class: AudioStage
category: Audio
description: Splits the band over your lights - bass at the floor, hi-hats at the ceiling, singing and tune in between, wherever your lights are
audio_preset: stage
global: audio speed brightness size fps color surface
resolution: 48
speed: 40
instances: 3
pattern_label: Mode:
pattern_key: stage
pattern: Glow | Simple: every part of the band lights up its own lights.
pattern: Meters | Every part fills its lights from the middle to both sides.
pattern: Clouds | Every part has a cloud of light that grows and drifts as it plays.
combo: lows 0 | Bass is at: | The hi-hats are at the other end, the rest is in between
option: The floor
option: The ceiling
option: The left
option: The right
option: The front
option: The back
option: The middle | Bass in the middle of your lights, hi-hats all round the outside.
slider: share 0 100 70 unit pct | Share the lights: | 100 gives every part about as many lights as the next one, 0 goes by distance alone
slider: melt 5 100 40 unit pct | Melt together: | How far the parts run into each other (low = clear borders)
slider: rest 0 100 15 unit pct | Rest glow: | How much light stays on when a part is silent (0 = dark)
param: motion_clock
param: pattern
param: size_star
param: combo lows
param: unit share
param: unit melt
param: unit rest
param: audio_part kick
param: audio_part bass
param: audio_part melody
param: audio_part vocals
param: audio_part snare
param: audio_part hats
colors: FF2E3D FF9A2E FFE24A 35E08C 3AA0FF B06CFF
finish: light

# Effect
/* From low to high, kick and bass, melody, vocals, snare, hi-hats. */
float stPart(int i)
{
    if(i == 0) return clamp(max(u_params[7], 0.85 * u_params[8]), 0.0, 1.0);
    return clamp(u_params[8 + i], 0.0, 1.0);
}
/* How far from the bass end this is, 0..1. */
float stFrom(vec3 p01)
{
    int lows = int(clamp(u_params[3], 0.0, 6.0) + 0.5);
    if(lows < 2)
    {
        /* One flat thing, a keyboard say, has no floor and ceiling: from left to right then. */
        float up = u_shape.y < 0.25 * max(u_shape.x, u_shape.z) ? (u_shape.x >= u_shape.z ? p01.x : p01.z) : p01.y;
        return lows == 0 ? up : 1.0 - up;
    }
    if(lows == 2) return p01.x;
    if(lows == 3) return 1.0 - p01.x;
    if(lows == 4) return p01.z;
    if(lows == 5) return 1.0 - p01.z;
    return clamp(length((p01 - 0.5) * u_shape.xyz) / (0.5 * length(u_shape.xyz)), 0.0, 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = int(clamp(u_params[1], 0.0, 2.0) + 0.5);
    float t = u_params[0];
    float size = clamp(u_params[2], 0.35, 2.5);
    float melt = clamp(u_params[5], 0.05, 1.0);
    float rest = clamp(u_params[6], 0.0, 1.0);
    vec3 q = p01 * u_shape.xyz;

    /* Lights are never spread evenly. How many of them are nearer to the bass than this place is? The nearest ones
       are always the bass, the farthest always the hi-hats. */
    float from = stFrom(p01);
    if(u_light_count > 0)
    {
        vec3 below = vec3(0.0);
        float low = 1.0;
        float high = 0.0;
        KEEP_LOOP for(int k = 0; k < 24; ++k)
        {
            float f = stFrom(vfxLightPlace((float(k) + 0.5) / 24.0));
            low = min(low, f);
            high = max(high, f);
        }
        KEEP_LOOP for(int k = 0; k < 24; ++k)
        {
            below += smoothstep(-0.04, 0.04, vec3(from, low, high) - stFrom(vfxLightPlace((float(k) + 0.5) / 24.0)));
        }
        from = mix(from, clamp((below.x - below.y) / max(below.z - below.y, 1.0), 0.0, 1.0), clamp(u_params[4], 0.0, 1.0));
    }
    float at = clamp(from, 0.0, 1.0) * 5.0 - 0.5;

    vec3 sum = vec3(0.0);
    float white = 0.0;
    KEEP_LOOP for(int i = 0; i < 5; ++i)
    {
        float part = stPart(i);
        float off = abs(at - float(i));
        if((i == 0 && at < 0.0) || (i == 4 && at > 4.0)) off = 0.0;
        float mine = 1.0 - smoothstep(0.5 - 0.5 * melt, 0.5 + 0.5 * melt, off);
        if(mine <= 0.0) continue;
        float cloud = vfxNoise3(q * 2.2 / size + vec3(3.1 * float(i), 0.35 * t, 0.5 * t));
        float v;
        float hot = 0.0;
        if(mode == 0)
        {
            v = 1.6 * pow(part, 1.3) * mix(0.7, 1.15, cloud);
            hot = 0.3 * smoothstep(0.8, 1.0, part);
        }
        else if(mode == 1)
        {
            /* Sideways, or up and down where the parts lie side by side. */
            float side = u_params[3] > 1.5 && u_params[3] < 5.5 ? abs(2.0 * p01.y - 1.0) : max(abs(2.0 * p01.x - 1.0), abs(2.0 * p01.z - 1.0) * 0.8);
            float gap = part * 1.1 * sqrt(size) - side;
            float tip = exp(-pow(gap / 0.14, 2.0));
            v = (0.9 * smoothstep(-0.12, 0.12, gap) + 0.6 * tip) * smoothstep(0.0, 0.08, part);
            hot = 0.35 * tip * part;
        }
        else
        {
            float grown = smoothstep(0.80 - 0.62 * part, 1.02 - 0.55 * part, cloud);
            v = 2.0 * grown * part;
            hot = 0.4 * grown * grown * part;
        }
        v = (v + 0.30 * rest * mix(0.6, 1.2, cloud)) * mine;
        vfxAddLight(sum, v, 0.02 + 0.24 * float(i) + 0.05 * (cloud - 0.5) * step(0.5, float(i)));
        white = max(white, hot * mine);
    }
    out_color = vec4(1.0 - exp(-1.4 * sum.x), clamp(vfxLightHue(sum), 0.0, 1.0), clamp(white, 0.0, 0.6), 1.0);
}
