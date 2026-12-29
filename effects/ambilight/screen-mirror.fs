# Name
name: Screen Mirror
class: ScreenMirror
category: Ambilight
description: What is on your screen lights the room - wrapped round it, from its closest edge, like real light, spread over your lights, or only its mood
global: screens brightness fps surface
resolution: 48
smoothing: 15
pattern_label: Mode:
pattern_key: mirror
pattern: Wrap around | The classic. The picture opens up and wraps round the room, its middle behind the screen and its edges out by you.
pattern: Closest edge | Every light shows the edge of the screen it is closest to, like lights stuck behind a TV.
pattern: Real light | The whole screen shines, and what is nearest to a light counts most. Soft and natural.
pattern: Across your lights | The whole picture spread over your lights, good for one keyboard or panel.
pattern: Mood | Simple: one calm colour for everything, the main one on the screen.
slider: highlights 0 100 0 unit pct | Highlights only: | Turns the background off, so only bright and colourful things light the room: lightsabers, spells, fire, explosions. Higher lets less through
slider: picture_sharp 0 100 60 pct @mirror:0,1,3 | Sharpness: | Low is soft and calm, high shows small details when you have many lights
slider: fade 0 100 0 unit pct | Fades with distance: | How much dimmer it gets further from the screen (0 = the same everywhere)
slider: vivid 0 100 0 unit pct | Vivid: | Stronger colours and darker shadows
slider: less_white 0 100 0 unit pct | Less white: | Takes the white out of every colour. At 100 white and grey are off and only the pure colour is left
slider: ignore_dark 0 100 0 unit pct | Hide dim light: | Black is always off. This turns off murky, dim parts too: at 50 a light stays off until its colour is about half as bright as it can be
slider: trim_red 0 100 100 unit pct | Red: | Lower it when your lights look too red
slider: trim_green 0 100 100 unit pct | Green: | Lower it when your lights look too green
slider: trim_blue 0 100 100 unit pct | Blue: | Lower it when your lights look too blue
param: pattern
param: unit fade
param: unit vivid
param: unit less_white
param: unit ignore_dark
param: unit trim_red
param: unit trim_green
param: unit trim_blue
param: unit highlights
finish: rgb

# Effect
/* The light belongs on walls and things, the air only gets a breath of it. */
float smThere(vec3 p01)
{
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    return mix(0.10, 1.0, max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01)));
}
/* Corner i of the box the lights are in, seen from screen k. */
vec3 smCorner(int k, int i)
{
    vec3 low = u_light_count > 0 ? u_lights_low.xyz : vec3(0.0);
    vec3 high = u_light_count > 0 ? u_lights_high.xyz : vec3(1.0);
    return screenPlace(k, mix(low, high, vec3(float(i % 2), float((i / 2) % 2), float(i / 4))));
}
/* The picture there. Its wave rolls out from the middle of the screen, so far places show what was. */
vec4 smAt(int k, vec2 uv, float away)
{
    return screenWave(k) > 0.0 ? screenSoft(k, uv, away) : screenAt(k, uv);
}
/* The middle of the picture is behind the screen, its edges are out in front, and nothing in between jumps. */
vec2 smWrapped(vec3 q, vec2 size)
{
    vec3 d = q / vec3(size, max(size.x, size.y));
    d /= max(length(d), 1e-4);
    d.z -= 1.0;
    return 0.5 + 0.5 * d.xy / max(length(d), 1e-3);
}
/* Straight out from the middle. Beside the screen it is the edge, before and behind it what is right there. */
vec2 smOut(vec3 q, vec2 size)
{
    vec2 d = q.xy / size;
    return 0.5 + 0.47 * d / max(1.0, max(abs(d.x), abs(d.y)));
}
vec4 smEdge(int k, vec2 uv, float away)
{
    vec4 c = vec4(0.0);
    KEEP_LOOP for(int i = 0; i < 3; ++i) c += smAt(k, mix(uv, vec2(0.5), 0.15 * float(i)), away) / 3.0;
    return c;
}
/* How much something jumps out: bright and colourful does, white, pale and dim things hardly do. */
float smPunch(vec3 c)
{
    float most = max(c.r, max(c.g, c.b));
    return most * 0.15 + 0.85 * (most - min(c.r, min(c.g, c.b)));
}
/* What it takes to be a highlight. In a picture that is colourful all over it takes more. */
float smBar(int k, float away, float only)
{
    float mean = 0.0;
    KEEP_LOOP for(int i = 0; i < 24; ++i)
        mean += smPunch(screenSoft(k, (vec2(float(i % 6), float(i / 6)) + 0.5) / vec2(6.0, 4.0), away).rgb) / 24.0;
    return only * min(0.26 + 1.1 * mean, 0.62);
}
float smPass(vec3 c, float bar) { return smoothstep(bar, bar + 0.18, smPunch(c)); }
/* A saber is white inside with colour round it: the colour is what should glow. */
vec3 smPure(vec3 c)
{
    float most = max(c.r, max(c.g, c.b));
    vec3 pure = c - 0.75 * min(c.r, min(c.g, c.b));
    return pure * most / max(max(pure.r, max(pure.g, pure.b)), 1e-3);
}
/* The highlights round this spot of the picture, each with a glow about a fifth of the screen wide. */
vec4 smGlow(int k, vec2 uv, vec2 size, float away, float bar)
{
    vec3 sum = vec3(0.0);
    float lit = 0.0;
    float all = 0.0;
    vec2 pixel = vec2(1.0, size.x / size.y) / 32.0;
    KEEP_LOOP for(int i = 0; i < 49; ++i)
    {
        vec2 off = vec2(float(i % 7), float(i / 7)) - 3.0;
        float w = exp(-0.16 * dot(off, off));
        vec4 c = screenSoft(k, uv + off * pixel, away);
        float pass = w * smPass(c.rgb, bar);
        sum += c.rgb * pass;
        lit += pass;
        all += w;
    }
    /* A thin saber is enough to light up fully. */
    return lit > 1e-4 ? vec4(smPure(sum / lit), 1.0) * min(4.0 * lit / all, 1.0) : vec4(0.0);
}
/* All of the screen: near parts count most, or with `mood` the colourful ones. */
vec4 smShine(int k, vec3 q, vec2 size, float away, bool mood, float bar)
{
    vec4 sum = vec4(0.0);
    float all = 0.0;
    float lit = 0.0;
    float blur = 0.12 * dot(size, size);
    KEEP_LOOP for(int i = 0; i < 60; ++i)
    {
        vec2 uv = (vec2(float(i % 10), float(i / 10)) + 0.5) / vec2(10.0, 6.0);
        vec4 c = screenSoft(k, uv, away);
        vec3 off = q - vec3((uv - 0.5) * 2.0 * size, 0.0);
        float near = 1.0 / (dot(off, off) + blur);
        float most = max(c.r, max(c.g, c.b));
        float w = mood ? 0.08 + (most - min(c.r, min(c.g, c.b))) + 0.25 * most : near * near;
        float pass = bar > 0.0 ? smPass(c.rgb, bar) : 1.0;
        sum += c * w * pass;
        lit += w * c.a * pass;
        all += w * c.a;
    }
    /* Zones choose which parts shine, they don't make it dimmer. */
    float shown = bar > 0.0 ? min(12.0 * lit / max(all, 1e-5), 1.0) : 1.0;
    vec3 c = sum.rgb / max(lit, 1e-5);
    return lit > 1e-5 ? vec4(bar > 0.0 ? smPure(c) : c, 1.0) * shown : vec4(0.0);
}
vec2 smAcross(int k, vec3 q)
{
    vec3 low = vec3(1e6);
    vec3 high = vec3(-1e6);
    KEEP_LOOP for(int i = 0; i < 8; ++i)
    {
        vec3 c = smCorner(k, i);
        low = min(low, c);
        high = max(high, c);
    }
    vec3 span = high - low;
    vec3 at = (q - 0.5 * (low + high)) / max(span, vec3(0.02));
    /* On a desk the top of the picture is the side towards the screen. */
    bool lying = span.y < 0.15 * max(span.x, span.z);
    return clamp(0.5 + vec2(at.x, lying ? -at.z : at.y), 0.0, 1.0);
}
vec3 smGrade(vec3 c)
{
    float vivid = clamp(u_params[2], 0.0, 1.0);
    c = max(mix(vec3(dot(c, vec3(0.30, 0.59, 0.11))), c, 1.0 + 1.2 * vivid), 0.0);
    float most = max(c.r, max(c.g, c.b));
    c *= mix(1.0, 0.55 + 0.75 * most, vivid);
    c -= clamp(u_params[3], 0.0, 1.0) * min(c.r, min(c.g, c.b));
    float dim = clamp(u_params[4], 0.0, 1.0);
    if(dim > 0.0) c *= smoothstep(0.8 * dim, 0.8 * dim + 0.15, max(c.r, max(c.g, c.b)));
    return min(c, 1.0) * clamp(vec3(u_params[5], u_params[6], u_params[7]), 0.0, 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = int(clamp(u_params[0], 0.0, 4.0) + 0.5);
    float fade = clamp(u_params[1], 0.0, 1.0);
    vec3 sum = vec3(0.0);
    float all = 0.0;
    float shown = 0.0;
    KEEP_LOOP for(int k = 0; k < u_screen_count; ++k)
    {
        vec3 q = screenPlace(k, p01);
        vec2 size = screenHalf(k);
        float off = length(q);
        float farthest = 0.05;
        KEEP_LOOP for(int i = 0; i < 8; ++i) farthest = max(farthest, length(smCorner(k, i)));
        float away = clamp(off / farthest, 0.0, 1.0);

        float only = clamp(u_params[8], 0.0, 1.0);
        float bar = only > 0.0 ? smBar(k, away, only) : 0.0;
        vec4 c;
        if(mode == 2 || mode == 4) c = smShine(k, q, size, away, mode == 4, bar);
        else
        {
            vec2 uv = mode == 0 ? smWrapped(q, size) : (mode == 1 ? smOut(q, size) : smAcross(k, q));
            c = mode == 1 ? smEdge(k, uv, away) : smAt(k, uv, away);
            if(only > 0.0) c = mix(c, smGlow(k, uv, size, away, bar), smoothstep(0.0, 0.15, only));
        }

        /* Dimmer with distance, and a soft end where the reach stops short of the room. */
        float reach = screenReach(k);
        float along = off / max(reach * farthest, 0.01);
        float strength = 1.0 - fade * smoothstep(0.0, 1.0, along);
        if(reach < 0.995) strength *= 1.0 - smoothstep(0.7, 1.0, along);
        /* Between two screens the nearer one has more to say. */
        float near = length(vec3(max(abs(q.xy) - size, 0.0), q.z)) + 0.1;
        float w = c.a * strength / (near * near);
        sum += smGrade(c.rgb / max(c.a, 1e-3)) * strength * screenBright(k) * w;
        all += w;
        shown = max(shown, c.a);
    }
    out_color = vec4(all > 1e-6 ? sum / all * shown * smThere(p01) : vec3(0.0), 1.0);
}
