# Name
name: Audio Sprites
class: AudioSprites
category: Audio
description: Lights that move with the music - one that glides round your room, one that runs along your strips on the beat, dots that zip about, bubbles, or a calm flow
audio_preset: beat
global: audio speed brightness size fps color surface bands
resolution: 48
speed: 40
instances: 6
pattern_label: Mode:
pattern_key: sprites
pattern: Lofi | Simple: soft lights glide round and breathe with the music. No jumps.
pattern: Beat travel | A light runs along your lights, and every beat pushes it on.
pattern: Beat dots | Dots sit on your lights and zip to another one with every beat.
pattern: Beat bubbles | Every beat lets go a few bubbles at your lights that swell, float up and fade.
pattern: Flow | Streams of light run through the room, faster and brighter as the music swells.
combo: route 0 @sprites:0,1 | Route: | Which way the lights go
option: Along your lights | From light to light, along every strip and on to the next device.
option: Round the room | In a circle round you, up and down a little.
option: All over | Through the whole room, high and low.
combo: sprite_colour 0 | Colour: | How your colours are used
option: Each its own | Every light has a colour of its own.
option: By place | The colour changes on the way through the room.
option: Every beat another | The colours move on with every beat.
slider: how_many 1 8 3 @sprites:0,1,2,3 | How many: | How many lights there are
slider: tail 0 100 50 unit pct @sprites:0,1,2 | Tail: | How long a tail they pull
slider: stride 5 100 30 unit pct @sprites:1 | Step: | How far one beat pushes them
slider: onset_trigger 5 95 25 unit pct @sprites:1,2,3 | Beat trigger: | How hard a beat must hit. Raise it to skip the quiet ones.
slider: rest 0 100 15 unit pct | Room light: | A soft glow behind it all that follows the music (0 = dark)
param: motion_clock
param: pattern
param: size_star
param: audio_fill
param: audio_tboost
param: audio_beat_run
param: combo route
param: combo sprite_colour
param: raw how_many
param: unit tail
param: unit stride
param: unit rest
colors: FFB36B FF6FA3 9B7BFF 5BC8FF 7CF0C0
finish: light

# Effect
/* After the 12 params above come the five newest beats, age and strength of each, then the number of each.
   Everything is measured in true proportions (p01 * u_shape.xyz). */
const float kTurn = 6.2831853;

float spAge(int i) { return u_params[12 + 2 * i]; }
float spHit(int i) { return 0.55 + 0.45 * clamp(u_params[13 + 2 * i], 0.0, 1.0); }
float spBeat(int i) { return floor(u_params[22 + i] + 0.5); }
float spRand(float i, float k, float salt) { return vfxHash31(vec3(i, mod(k, 311.0), salt)); }

/* The route, once round for s = 0..1, and it ends where it starts. */
vec3 spRoute(float s, float who)
{
    int route = int(clamp(u_params[6], 0.0, 2.0) + 0.5);
    s = fract(s);
    if(route == 0 && u_light_count > 1)
    {
        /* The places come in the order of the lights: along the strip there, and the same way back. */
        float n = float(u_light_count) - 1.0;
        float at = (1.0 - abs(2.0 * s - 1.0)) * n;
        int i = int(min(floor(at), n - 1.0));
        return mix(u_lights[i].xyz, u_lights[i + 1].xyz, at - float(i));
    }
    float a = kTurn * s;
    if(route == 2)
    {
        return 0.5 + 0.44 * vec3(sin(2.0 * a + who), sin(3.0 * a + 1.7 * who), cos(a));
    }
    /* Close to the walls, where the lights are: a circle blown up towards a square. */
    vec2 round_ = vec2(cos(a), sin(a));
    round_ /= mix(1.0, max(abs(round_.x), abs(round_.y)), 0.7);
    return vec3(0.5 + 0.46 * round_.x, 0.5 + 0.34 * sin(2.0 * a + 2.1 * who), 0.5 + 0.46 * round_.y);
}

/* One of the lights, another one with every beat. */
vec3 spLight(float who, float beat)
{
    float r = spRand(who, beat, 5.0);
    if(u_light_count > 0) return vfxLightPlace(r);
    return vec3(r, spRand(who, beat, 6.0), spRand(who, beat, 7.0));
}

float spHue(float who, vec3 at)
{
    int how = int(clamp(u_params[7], 0.0, 2.0) + 0.5);
    if(how == 1) return vfxLoop01(0.9 * at.x + 0.7 * at.y + 0.5 * at.z);
    float own = 2.0 * 0.381966 * who;
    if(how == 2) own += 0.25 * u_params[5];
    return vfxLoop01(own);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = int(clamp(u_params[1], 0.0, 4.0) + 0.5);
    float t = u_params[0];
    float size = clamp(u_params[2], 0.35, 2.5);
    float loud = clamp(u_params[3], 0.0, 1.0);
    float clock = u_params[4];
    float many = clamp(floor(u_params[8] + 0.5), 1.0, 8.0);
    float tail = clamp(u_params[9], 0.0, 1.0);
    float rest = clamp(u_params[11], 0.0, 1.0);
    float reach = 0.5 * length(u_shape.xyz);
    vec3 q = p01 * u_shape.xyz;
    /* Never so small that it slips between two lights. */
    float wide = max(0.13 * reach * size, 0.9 * min(u_light_gap, 0.25));

    vec3 sum = vec3(0.0);
    float white = 0.0;
    if(mode < 3)
    {
        float hop = spAge(0) >= 0.0 ? smoothstep(0.0, 0.30, spAge(0)) : 1.0;
        float beat = spAge(0) >= 0.0 ? spBeat(0) : 0.0;
        KEEP_LOOP for(int i = 0; i < 8; ++i)
        {
            float who = float(i);
            if(who >= many) continue;
            float s = who / many;
            float wave = 0.0;
            if(mode == 0) s += 0.3 * clock;
            else if(mode == 1) s += 0.1 * clock + 0.5 * u_params[10] * u_params[5];
            float pull = tail * (mode == 0 ? 0.10 : 0.16);
            vec3 from = spLight(who, beat);
            vec3 to = spLight(who, beat + 1.0);
            vec3 last = vec3(0.0);
            float best = 0.0;
            /* The light itself, and where it just was. */
            KEEP_LOOP for(int k = 0; k < 7; ++k)
            {
                float back = float(k) / 6.0;
                vec3 at;
                if(mode == 2)
                {
                    float e = max(hop - 0.8 * tail * back * (1.0 - hop), 0.0);
                    at = mix(from, to, e);
                    at += (0.5 - at) * 0.5 * e * (1.0 - e); /* a little way into the room */
                }
                else at = spRoute(s - pull * back, who);
                vec3 here = at * u_shape.xyz;
                /* Straight from one place to the next. */
                vec3 along = here - last;
                float on = k == 0 ? 1.0 : clamp(dot(q - last, along) / max(dot(along, along), 1e-5), 0.0, 1.0);
                float far_ = length(q - (k == 0 ? here : mix(last, here, on)));
                last = here;
                float dim_ = 1.0 - 0.85 * back;
                float w = wide * mix(0.6, 1.0, dim_);
                best = max(best, dim_ * (exp(-pow(far_ / w, 2.0)) + 0.22 * exp(-far_ / (1.6 * w))));
                if(k == 0) wave = exp(-pow(far_ / (0.6 * w), 2.0));
            }
            float v = mode == 0 ? best * (0.55 + 0.85 * loud) : best * (0.75 + 0.55 * loud);
            /* On the beat it swells. */
            if(mode == 1 && spAge(0) >= 0.0) v *= 1.0 + 0.5 * smoothstep(0.0, 0.10, spAge(0)) * exp(-3.0 * spAge(0));
            vfxAddLight(sum, 1.5 * v, spHue(who, p01));
            white = max(white, 0.45 * wave * min(v, 1.0));
        }
    }
    else if(mode == 3)
    {
        KEEP_LOOP for(int i = 0; i < 5; ++i)
        {
            float age = spAge(i);
            if(age < 0.0) continue;
            float beat = spBeat(i);
            /* The oldest makes room gently when a new one comes. */
            float stay = 1.0 - smoothstep(2.6, 4.0, float(i) - 1.0 + smoothstep(0.0, 0.18, spAge(0)));
            KEEP_LOOP for(int k = 0; k < 8; ++k)
            {
                float who = float(k);
                if(who >= many) continue;
                float r = spRand(who, beat, 9.0);
                vec3 at = spLight(who, beat);
                float up = age * (0.10 + 0.16 * r);
                at.y += up;
                at.xz += 0.05 * vec2(sin(2.0 * t + kTurn * r), cos(1.7 * t + 9.0 * r)) * min(age, 1.0);
                float big = wide * (0.7 + 0.8 * r) * (0.5 + 1.1 * (1.0 - exp(-2.2 * age)));
                float off = length(q - at * u_shape.xyz);
                /* A skin of light with a glow inside, and a spot where it catches the light. */
                float skin = exp(-pow((off - big) / (0.38 * big), 2.0));
                float inside = 0.55 * smoothstep(1.15 * big, 0.3 * big, off);
                float v = 1.4 * max(skin, inside) * smoothstep(0.0, 0.14, age) * exp(-0.9 * age) * stay * spHit(i);
                vfxAddLight(sum, v, spHue(who + 3.0 * beat, p01));
                white = max(white, 0.4 * exp(-pow(length(q - at * u_shape.xyz - 0.45 * big) / (0.4 * big), 2.0)) * min(v, 1.0));
            }
        }
    }
    else
    {
        /* Two streams that cross and never look the same twice. The clock runs faster when it is loud. */
        vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
        float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
        vec3 f = q * 1.6 / (reach * size);
        float bend = vfxNoise3(f * 0.9 + vec3(0.0, 0.15 * t, 0.5 * clock));
        float bend2 = vfxNoise3(f * 1.1 + vec3(7.0, 0.4 * clock, 0.12 * t));
        float s1 = 0.5 + 0.5 * sin(3.2 * (f.x + 0.6 * f.y) + 7.0 * bend - 4.0 * clock);
        float s2 = 0.5 + 0.5 * sin(2.7 * (f.z - 0.7 * f.y) + 7.0 * bend2 + 3.3 * clock);
        float a = pow(s1, 3.0);
        float b = pow(s2, 3.0);
        float strength = (0.35 + 1.1 * loud) * mix(0.10, 1.0, wall);
        vfxAddLight(sum, 1.3 * a * strength, spHue(0.0, p01) * 0.7 + 0.3 * bend);
        vfxAddLight(sum, 1.1 * b * strength, spHue(1.0, p01) * 0.7 + 0.3 * bend2);
        white = 0.35 * a * b * loud * wall;
    }

    float drift = vfxNoise3(q * 1.3 + vec3(0.0, 0.3 * t, 5.0));
    float wash = rest * (0.05 + 0.25 * loud) * (0.4 + 1.0 * drift);
    float light = sum.x + wash;
    float tone = (sum.x * vfxLightHue(sum) + wash * spHue(0.0, vec3(drift))) / max(light, 1e-4);
    out_color = vec4(1.0 - exp(-1.5 * light), clamp(tone, 0.0, 1.0), clamp(white, 0.0, 0.6), 1.0);
}
