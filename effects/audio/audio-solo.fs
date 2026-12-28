# Name
name: Audio Solo
class: AudioSolo
category: Audio
description: One part of the music on one controller - pick the lights, then pick what they listen to: bass, kick, voices, hi-hats and so on
audio_preset: beat
global: audio speed brightness size fps color
resolution: 48
speed: 40
instances: 6
pattern_label: Mode:
pattern_key: solo
pattern: Glow | Simple: all of the lights swell and sink with the sound.
pattern: Meter | The lights fill up from one end, as far as it is loud.
pattern: Middle out | The lights fill from the middle to both ends.
pattern: Runner | Every hit starts at one end and runs along to the other.
pattern: Sparkle | The louder it is, the more lights twinkle.
combo: runs 0 @solo:1,2,3 | Runs: | Which way it goes along the lights
option: The long way | Along the longest side of the lights you picked.
option: Left and right
option: Up and down
option: Front and back
combo: starts 0 @solo:1,3 | Starts at: | Which end it comes from
option: Left, floor or front
option: Right, ceiling or back
combo: solo_colour 0 | Colour: | What picks the colour
option: Along the lights | Your colours lie side by side along the lights.
option: How loud | Quiet is the first colour, loud the last.
option: Every hit another | The colour moves on with every hit.
slider: onset_trigger 5 95 25 unit pct @solo:3 | Hit trigger: | How hard a hit must be. Raise it to skip the quiet ones.
slider: rest 0 100 12 unit pct | Rest glow: | How much light stays on when this part is silent (0 = dark)
param: motion_clock
param: pattern
param: size_star
param: audio_fill
param: audio_pulse_speed
param: combo runs
param: combo starts
param: combo solo_colour
param: unit rest
colors: 2E6BFF 26E0D0 7CFF5C FFD23A FF4B3A
finish: light

# Effect
/* After the 9 params above come the five newest hits, age and strength of each, then the number of each. */
int asMode() { return int(clamp(u_params[1], 0.0, 4.0) + 0.5); }
float asAge(int i) { return u_params[9 + 2 * i]; }
float asHit(int i) { return 0.5 + 0.5 * clamp(u_params[10 + 2 * i], 0.0, 1.0); }
float asNumber(int i) { return floor(u_params[19 + i] + 0.5); }

/* How far along the lights this is, 0..1. */
float asAlong(vec3 p01)
{
    int way = int(clamp(u_params[5], 0.0, 3.0) + 0.5);
    if(way == 0) way = u_shape.x >= max(u_shape.y, u_shape.z) ? 1 : (u_shape.y >= u_shape.z ? 2 : 3);
    float along = way == 1 ? p01.x : (way == 2 ? p01.y : p01.z);
    return u_params[6] > 0.5 ? 1.0 - along : along;
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = asMode();
    float t = u_params[0];
    float size = clamp(u_params[2], 0.35, 2.5);
    float loud = clamp(u_params[3], 0.0, 1.0);
    float rest = clamp(u_params[8], 0.0, 1.0);
    float along = asAlong(p01);
    vec3 q = p01 * u_shape.xyz;

    /* The last hit moves the colours on, without a jump. */
    float step_ = asAge(0) >= 0.0 ? asNumber(0) - 1.0 + smoothstep(0.0, 0.25, asAge(0)) : 0.0;
    float drift = vfxNoise3(q * 2.0 / size + vec3(0.0, 0.5 * t, 0.3 * t));
    float v = 0.0;
    float white = 0.0;
    float place = along;
    if(mode == 0)
    {
        /* Deep and soft: a cloud in it that wanders with Speed, so it never looks like a lamp with a dimmer. */
        v = 1.5 * pow(loud, 1.3) * mix(0.65, 1.2, drift);
        place = clamp(along + 0.35 * (drift - 0.5), 0.0, 1.0);
        white = 0.35 * smoothstep(0.75, 1.0, loud) * drift;
    }
    else if(mode == 1 || mode == 2)
    {
        float far_ = mode == 1 ? along : abs(2.0 * along - 1.0);
        float top = loud * (1.08 + 0.03 * sin(5.0 * t)) * sqrt(size);
        float edge = 0.09;
        float body = smoothstep(-edge, edge, top - far_) * smoothstep(0.0, 0.06, loud);
        float tip = exp(-pow((top - far_) / (1.2 * edge), 2.0)) * smoothstep(0.02, 0.15, loud);
        v = 0.85 * body + 0.8 * tip;
        white = 0.35 * tip;
        place = far_;
    }
    else if(mode == 3)
    {
        float wide = 0.13 * size;
        KEEP_LOOP for(int i = 0; i < 5; ++i)
        {
            float age = asAge(i);
            if(age < 0.0) continue;
            float head = (0.35 + 4.0 * u_params[4]) * age * 1.3 - 0.1;
            float off = along - head;
            float runner = exp(-pow(off / (off > 0.0 ? 0.5 * wide : wide), 2.0));
            float tail = off < 0.0 ? 0.45 * exp(off / (2.2 * wide)) : 0.0;
            float one = 1.6 * max(runner, tail) * asHit(i) * smoothstep(-0.02, 0.10, age) * exp(-0.6 * age);
            white = max(white, 0.4 * runner * min(one, 1.0));
            v = max(v, one);
        }
    }
    else
    {
        /* Every spot fades in and out at its own pace; how many of them are on follows the sound. */
        vec3 spot = q / max(0.09 * size, 0.6 * min(u_light_gap, 0.1));
        float own = vfxHash31(floor(spot) + 11.0);
        float wave = 0.5 + 0.5 * sin(6.2831853 * (own * 7.0 + (0.5 + own) * 0.9 * t));
        float on = smoothstep(1.02 - 0.85 * loud, 1.15 - 0.55 * loud, 0.55 * own + 0.45 * wave + 0.25 * loud);
        v = 1.7 * on * loud;
        white = 0.5 * on * wave * loud;
        place = own;
    }
    int how = int(clamp(u_params[7], 0.0, 2.0) + 0.5);
    float hue = 0.02 + 0.96 * clamp(place, 0.0, 1.0);
    if(how == 1) hue = 0.02 + 0.96 * (mode == 0 || mode == 4 ? loud : clamp(v, 0.0, 1.0));
    else if(how == 2) hue = vfxLoop01(2.0 * 0.381966 * step_ + 0.12 * place);
    v += 0.35 * rest * mix(0.6, 1.2, drift);
    out_color = vec4(1.0 - exp(-1.5 * v), hue, clamp(white, 0.0, 0.6), 1.0);
}
