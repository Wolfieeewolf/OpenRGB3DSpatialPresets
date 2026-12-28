# Name
name: Audio Equalizer
class: AudioEqualizer
category: Audio
description: Every pitch of the music in its own place - bars that stand all round you, hills that roll through the room, trails of sound, or a simple glow
audio_preset: spectrum
audio_media: spectrum
global: audio speed@equalizer:1,2 brightness size@equalizer:0,1 fps color surface
resolution: 48
speed: 40
pattern_label: Mode:
pattern_key: equalizer
pattern: Bars | A bar for every pitch, with a cap that falls slowly. In a room they stand all round you.
pattern: Hills | The music as a landscape that rolls through your room, newest sounds first.
pattern: Trails | Every sound runs on through your lights and fades. Also good on one strip.
pattern: Glow | Simple: every light has its own pitch and glows when it plays.
combo: pitch_way 0 @equalizer:0,2,3 | Low to high: | Which way the pitches run, from deep bass to the highest hi-hat
option: Automatic | Round you in a room, along the longest side of a desk or a single device.
option: Round you | Bass in front, the highest notes behind you, the same on both sides.
option: Left to right
option: Front to back
option: Floor to ceiling
option: From the middle out
combo: pitch_order 0 @equalizer:0,1,2,3 | Order: | Where the bass is
option: Bass first
option: Bass last
option: Bass in the middle
option: Bass at both ends
combo: bar_base 0 @equalizer:0,2 | Starts at: | Where the bars stand, or where the trails begin
option: The bottom
option: The top
option: The middle
combo: hill_from 0 @equalizer:1 | Rolls in from:
option: The front
option: The back
option: The left
option: The right
combo: tint_by 0 @equalizer:0,1 | Colours go: | Along the pitches, or up the bars like a meter
option: Along the pitches
option: Up the bars
slider: how_many 4 64 24 @equalizer:0,3 | Bars: | How many bars. With few lights there are fewer, so every bar gets some.
slider: room_light 0 100 15 unit pct | Room light: | A soft glow behind it all that follows the music (0 = dark)
param: pattern
param: size_star
param: audio_roll
param: combo pitch_way
param: combo pitch_order
param: combo bar_base
param: combo hill_from
param: combo tint_by
param: raw how_many
param: unit room_light
colors: FF2E3D FF9A2E FFE24A 35E08C 3AA0FF B06CFF
finish: light

# Effect
/* The picture of the music is 64 pitches wide. Its top row is now (red) and the caps (green), the 72 below are the past. */
const float kRows = 73.0;
const float kPast = 64.0;

int eqPick(int param, float most) { return int(clamp(u_params[param], 0.0, most) + 0.5); }
/* Quiet noise stays dark. */
float eqClean(float v) { return v * smoothstep(0.04, 0.16, v); }
vec2 eqNow(float pitch, float wide)
{
    float u = clamp(pitch, 0.0, 1.0) * 63.0 + 0.5;
    vec4 a = textureLod(u_media, vec2((u - wide) / 64.0, 0.5 / kRows), 0.0);
    vec4 b = textureLod(u_media, vec2(u / 64.0, 0.5 / kRows), 0.0);
    vec4 c = textureLod(u_media, vec2((u + wide) / 64.0, 0.5 / kRows), 0.0);
    vec2 most = max(a.rg, max(b.rg, c.rg));
    return vec2(eqClean(most.x), eqClean(most.y));
}
/* age 0 is now, 1 the oldest. Glides from row to row. */
float eqPast(float pitch, float age)
{
    float row = max(clamp(age, 0.0, 1.0) * kPast - u_params[2], 0.0);
    return eqClean(textureLod(u_media, vec2((clamp(pitch, 0.0, 1.0) * 63.0 + 0.5) / 64.0, (1.5 + row) / kRows), 0.0).r);
}
float eqOrder(float along)
{
    int order = eqPick(4, 3.0);
    along = clamp(along, 0.0, 1.0);
    if(order == 1) return 1.0 - along;
    if(order == 2) return abs(2.0 * along - 1.0);
    if(order == 3) return 1.0 - abs(2.0 * along - 1.0);
    return along;
}
/* The light belongs on walls and things, the air only gets a breath of it. */
float eqThere(vec3 p01)
{
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    return mix(0.08, 1.0, max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01)));
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = eqPick(0, 3.0);
    float size = clamp(u_params[1], 0.35, 2.5);

    /* From the first light to the last one each way, so every pitch has lights. */
    vec3 low = u_light_count > 0 ? u_lights_low.xyz : vec3(0.0);
    vec3 high = u_light_count > 0 ? u_lights_high.xyz : vec3(1.0);
    vec3 span = max(high - low, 0.0) * u_shape.xyz;
    vec3 at = clamp((p01 - low) / max(high - low, 1e-3), 0.0, 1.0);
    float longest = max(span.x, max(span.y, span.z));
    bvec3 has = greaterThan(span, vec3(0.15 * longest));
    float gap = min(max(u_light_gap, 0.02), 0.2);

    /* Which way the pitches run. */
    int way = eqPick(3, 5.0);
    if(mode == 1) way = eqPick(6, 3.0) < 2 ? 2 : 3;
    else if(way == 0)
    {
        bool room = has.y && min(span.x, span.z) > 0.5 * max(span.x, span.z);
        way = room ? 1 : (max(span.x, span.z) < 0.25 * span.y ? 4 : (span.x >= span.z ? 2 : 3));
    }
    float along = at.x;
    float run = span.x;
    if(way == 1)
    {
        vec2 flat_at = (at.xz - 0.5) * 2.0;
        along = abs(atan(flat_at.x, -flat_at.y)) / 3.14159265;
        run = span.x + span.z;
    }
    else if(way == 3) { along = at.z; run = span.z; }
    else if(way == 4) { along = at.y; run = span.y; }
    else if(way == 5)
    {
        vec3 off = (at - 0.5) * span;
        off.y = has.x || has.z ? 0.0 : off.y;
        vec2 far = has.x || has.z ? span.xz : span.xy;
        along = 2.0 * length(off) / max(length(far), 1e-3);
        run = 0.5 * longest;
    }

    /* And which way the bars stand. A strip has no such way: then a light only glows. */
    float up = at.y;
    float tall = has.y ? span.y : 0.0;
    if(way == 4)
    {
        up = span.x >= span.z ? at.x : at.z;
        tall = max(span.x, span.z);
        if(tall <= 0.15 * longest) tall = 0.0;
    }
    else if(tall <= 0.0 && way == 2 && has.z) { up = at.z; tall = span.z; }
    else if(tall <= 0.0 && way == 3 && has.x) { up = at.x; tall = span.x; }
    int base = mode == 1 ? 0 : eqPick(5, 2.0);
    if(base == 1) up = 1.0 - up;
    else if(base == 2) { up = abs(2.0 * up - 1.0); tall *= 0.5; }
    float edge = clamp(0.5 * gap / max(tall, 1e-3), 0.04, 0.16);

    float pitch = eqOrder(along);
    float tint = pitch;
    float v = 0.0;
    float white = 0.0;
    if(mode == 0 || mode == 3)
    {
        float bars = floor(clamp(u_params[8], 4.0, clamp(run / (0.5 * gap), 4.0, 64.0)));
        float cell = min(floor(pitch * bars), bars - 1.0);
        float middle = (cell + 0.5) / bars;
        vec2 now = eqNow(middle, 16.0 / bars);
        tint = mix(pitch, middle, 0.7);
        if(mode == 3 || tall <= 0.0)
        {
            v = 1.25 * pow(now.x, 1.2);
            white = 0.35 * smoothstep(0.75, 1.0, now.x);
        }
        else
        {
            float reach = min(pow(now.x, 1.3) * 1.1 * mix(1.0, size, 0.5), 1.0);
            float cap = min(pow(now.y, 1.3) * 1.1 * mix(1.0, size, 0.5), 1.0);
            float body = smoothstep(reach + edge, reach - edge, up) * smoothstep(0.0, 0.1, reach);
            float tip = exp(-pow((up - cap) / edge, 2.0)) * smoothstep(0.05, 0.2, cap);
            v = body * mix(0.55, 1.0, up / max(reach, 0.05)) + 0.75 * tip;
            white = 0.45 * tip;
            /* A dark line between two bars, where there are lights enough to show it. */
            float apart = smoothstep(2.5 * gap, 5.0 * gap, run / bars);
            v *= 1.0 - apart * smoothstep(0.30, 0.48, abs(fract(pitch * bars) - 0.5));
            if(eqPick(7, 1.0) == 1) tint = up;
        }
    }
    else if(mode == 1)
    {
        int from = eqPick(6, 3.0);
        float age = from < 2 ? at.z : at.x;
        if(from == 1 || from == 3) age = 1.0 - age;
        if(!(from < 2 ? has.z : has.x)) age = 0.0;
        float hill = eqPast(pitch, age);
        float fade = 1.0 - 0.4 * age;
        if(tall <= 0.0 || (from < 2 ? !has.z && !has.y : !has.x && !has.y))
        {
            v = 1.25 * pow(hill, 1.2) * fade;
        }
        else if(!has.y)
        {
            /* Flat things show the hills from above. */
            v = 1.25 * pow(hill, 1.2) * fade;
            up = hill;
        }
        else
        {
            float top = min(hill * mix(1.0, size, 0.5), 1.0);
            float ridge = exp(-pow((up - top) / (1.4 * edge), 2.0)) * smoothstep(0.03, 0.15, top);
            v = (1.2 * ridge + 0.95 * sqrt(top) * smoothstep(top + edge, top - edge, up)) * fade;
            white = 0.35 * ridge * top;
        }
        if(eqPick(7, 1.0) == 1) tint = clamp(up, 0.0, 1.0);
    }
    else if(tall > 0.0)
    {
        float now = eqPast(pitch, up);
        v = 1.3 * pow(now, 1.15) * (1.0 - 0.7 * up);
        white = 0.35 * smoothstep(0.75, 1.0, now) * smoothstep(0.15, 0.0, up);
    }
    else
    {
        /* One strip: the sounds run along it, each in the colour of its pitch. */
        float age = base == 2 ? abs(2.0 * along - 1.0) : (base == 1 ? 1.0 - along : along);
        vec3 sum = vec3(0.0);
        KEEP_LOOP for(int i = 0; i < 9; ++i)
        {
            float mine = float(i) / 8.0;
            vfxAddLight(sum, pow(eqPast(mine, age), 1.3), eqPick(4, 3.0) == 1 ? 1.0 - mine : mine);
        }
        v = 1.2 * sum.x * (1.0 - 0.7 * age);
        tint = vfxLightHue(sum);
    }

    float loud = 0.0;
    KEEP_LOOP for(int i = 0; i < 6; ++i) loud += eqNow((float(i) + 0.5) / 6.0, 4.0).x / 6.0;
    vec3 sum = vec3(0.0);
    vfxAddLight(sum, clamp(v, 0.0, 1.0), clamp(tint, 0.0, 1.0));
    vfxAddLight(sum, 0.45 * u_params[9] * loud, clamp(tint, 0.0, 1.0));
    out_color = vec4((1.0 - exp(-1.9 * sum.x)) * eqThere(p01), clamp(vfxLightHue(sum), 0.0, 1.0), clamp(white, 0.0, 0.6), 1.0);
}
