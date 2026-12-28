# Name
name: Picture Room
class: PictureRoom
category: Media
description: Your picture or GIF all round the room - round the walls, shining in from one side like a screen, over you like a sky, or only its colours
global: media speed brightness size@picture:0,1,2 fps surface
resolution: 48
speed: 40
pattern_label: Mode:
pattern_key: picture
pattern: Round you | The picture runs round your walls.
pattern: Screen | It shines in from one side, sharp there and softer further into the room.
pattern: Sky | It lies over you like a dome, up to the top of the room.
pattern: Colours only | Simple: clouds in the colours of your picture drift through the room.
combo: screen_side 0 @picture:1 | Shines in from:
option: The front
option: The back
option: The left
option: The right
option: The ceiling
option: The floor
combo: drift_way 0 @picture:0,1,2 | Moves: | Speed says how fast
option: To the left
option: To the right
option: Up
option: Down
option: To and fro
option: Stands still
combo: past_edge 0 @picture:0,1,2 | Next to it: | What comes where the picture ends
option: Its mirror image | No seam to see.
option: The picture again
option: Nothing | One picture that ends softly.
slider: picture_sharp 0 100 55 pct | Sharpness: | Low is soft and calm, high shows small details when you have many lights
slider: vivid 0 100 45 unit pct | Vivid: | Stronger colours and darker shadows, photos look better on lights this way
slider: waves 0 100 0 unit pct @picture:0,1,2 | Waves: | The picture sways as if it was under water
slider: spill 0 100 50 unit pct @picture:1 | Fades into the room: | How much softer and dimmer it gets further away (0 = the same all through the room)
slider: gif_speed 0 300 100 pct | GIF speed: | 100 is as the GIF was made, 0 holds the picture
param: motion_clock
param: pattern
param: size_star
param: combo screen_side
param: combo drift_way
param: combo past_edge
param: unit vivid
param: unit waves
param: unit spill
finish: rgb

# Effect
/* The box from the first light to the last one, so a desk gets the whole picture too. */
vec3 pcLow() { return u_light_count > 0 ? u_lights_low.xyz : vec3(0.0); }
vec3 pcHigh() { return u_light_count > 0 ? u_lights_high.xyz : vec3(1.0); }
/* Never finer than the gap between two lights, or a moving picture sparkles. */
float pcGap() { return clamp(0.4 * u_light_gap, 0.01, 0.12); }
/* The light belongs on walls and things, the air only gets a breath of it. */
float pcThere(vec3 p01)
{
    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    return mix(0.10, 1.0, max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01)));
}
float pcAspect()
{
    vec2 s = vec2(textureSize(u_media, 0));
    return clamp(s.x / max(s.y, 1.0), 0.2, 5.0);
}
/* Past its edge the picture is mirrored (no seam), starts again, or ends softly. */
vec3 pcAt(vec2 uv, int edge)
{
    float shown = 1.0;
    if(edge == 0) uv = 1.0 - abs(2.0 * fract(0.5 * uv) - 1.0);
    else if(edge == 1) uv = fract(uv);
    else
    {
        vec2 past = max(abs(uv - 0.5) - 0.5, 0.0);
        shown = exp(-length(past) * 7.0);
        uv = clamp(uv, 0.0, 1.0);
    }
    vec2 half_texel = 0.5 / vec2(textureSize(u_media, 0));
    if(edge != 1) uv = clamp(uv, half_texel, 1.0 - half_texel);
    return textureLod(u_media, vec2(uv.x, 1.0 - uv.y), 0.0).rgb * shown;
}
vec3 pcSoft(vec2 uv, vec2 wide, int edge)
{
    vec3 c = 0.25 * pcAt(uv, edge);
    KEEP_LOOP for(int i = 0; i < 6; ++i)
    {
        float a = 1.0471976 * float(i) + 0.4;
        c += 0.125 * pcAt(uv + wide * vec2(cos(a), sin(a)), edge);
    }
    return c;
}
/* Photos are paler than lights can be. */
vec3 pcVivid(vec3 c, float vivid)
{
    float grey = dot(c, vec3(0.30, 0.59, 0.11));
    c = max(mix(vec3(grey), c, 1.0 + 1.2 * vivid), 0.0);
    float most = max(c.r, max(c.g, c.b));
    c *= mix(1.0, 0.55 + 0.75 * most, vivid);
    return min(c, 1.0);
}
int pcPick(int param, float most) { return int(clamp(u_params[param], 0.0, most) + 0.5); }

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = pcPick(1, 3.0);
    float t = u_params[0];
    float size = clamp(u_params[2], 0.35, 2.5);
    int edge = pcPick(5, 2.0);
    float vivid = clamp(u_params[6], 0.0, 1.0);
    vec3 low = pcLow();
    vec3 span = max(pcHigh() - low, 0.0) * u_shape.xyz;
    vec3 at = clamp((p01 - low) / max(pcHigh() - low, 1e-3), 0.0, 1.0);
    vec3 q = (at - 0.5) * span;
    float longest = max(span.x, max(span.y, span.z));
    bool lying = span.y < 0.15 * longest;
    float aspect = pcAspect();

    if(mode == 3)
    {
        /* Every place looks at a slowly wandering spot of the picture, places close by at nearly the same one. */
        vec3 s = q * 1.1 / max(0.6 * longest, 1e-3);
        vec2 spot = vec2(vfxNoise3(s * 1.7 + vec3(0.0, 0.23 * t, 4.0)), vfxNoise3(s * 1.7 + vec3(9.0, 2.0, 0.19 * t)));
        spot = clamp((spot - 0.5) * 1.7 + 0.5, 0.0, 1.0);
        vec3 c = pcVivid(pcSoft(spot, vec2(0.10), 0), vivid);
        out_color = vec4(c * pcThere(p01), 1.0);
        return;
    }

    vec2 uv;
    float wide;            /* one picture, measured like the room */
    float dim = 1.0;
    float blur = 0.0;
    if(mode == 0 && !lying)
    {
        float off;
        float way = 2.0 * (u_shape.x + u_shape.z);
        float s = vfxAlongWalls(p01, off) / way;
        float tall = max(span.y, 0.2 * longest);
        /* Whole pictures only (pairs when mirrored), so it closes. */
        float many = way / (aspect * tall * size);
        many = edge == 0 ? 2.0 * max(floor(0.5 * many + 0.5), 1.0) : max(floor(many + 0.5), 1.0);
        /* One picture alone has the front wall as its middle. */
        uv = edge == 2 ? vec2((fract(s - 0.5 * u_shape.x / way + 0.5) - 0.5) * way / (aspect * tall * size) + 0.5, 0.0) : vec2(s * many, 0.0);
        uv.y = (at.y - 0.5) / size + 0.5;
        wide = way / many;
    }
    else if(mode == 2)
    {
        /* Seen from below the middle, so the walls carry the lower half of the sky and the ceiling the top. */
        float reach = max(0.5 * max(span.x, span.z), 1e-3);
        vec3 d = lying ? vec3(q.x, 0.0, q.z) / reach : vec3(q.x, (at.y - 0.02) * reach, q.z) / reach;
        float down = lying ? length(d.xz) : 2.0 * acos(clamp(d.y / max(length(d), 1e-3), 0.0, 1.0)) / 3.14159265;
        vec2 dir = d.xz / max(length(d.xz), 1e-3);
        uv = 0.5 + 0.5 * dir * down * vec2(1.0, aspect) / (max(aspect, 1.0) * size);
        wide = 2.0 * reach * size;
    }
    else
    {
        int side = mode == 0 ? 5 : pcPick(3, 5.0);
        if(lying && side < 4) side = 5;
        vec2 on;
        float away;
        vec2 room;
        if(side < 2) { on = q.xy; away = side == 0 ? at.z : 1.0 - at.z; room = span.xy; if(side == 1) on.x = -on.x; }
        else if(side < 4) { on = q.zy; away = side == 2 ? at.x : 1.0 - at.x; room = span.zy; if(side == 2) on.x = -on.x; }
        else { on = vec2(q.x, -q.z); away = side == 5 ? at.y : 1.0 - at.y; room = span.xz; }
        if(lying || mode == 0) away = 0.0;
        float spill = clamp(u_params[8], 0.0, 1.0);
        /* It covers the whole side. Light from a screen spreads, so further away its middle fills the room. */
        wide = max(max(room.x, room.y * aspect), 0.2 * longest) * size;
        uv = 0.5 + on * mix(1.0, 0.65, spill * away) / vec2(wide, wide / aspect);
        blur = 0.22 * spill * away;
        dim = mix(1.0, exp(-1.8 * away), spill);
    }

    int way = pcPick(4, 5.0);
    float run = 0.13 * t;
    vec2 drift = way == 0 ? vec2(run, 0.0) : (way == 1 ? vec2(-run, 0.0) : (way == 2 ? vec2(0.0, -run) : (way == 3 ? vec2(0.0, run) :
                 (way == 4 ? vec2(0.22 * sin(0.7 * t), 0.08 * sin(0.45 * t + 1.0)) : vec2(0.0)))));
    if(edge == 2)
    {
        /* One picture leaves on one side and comes in again on the other. */
        drift = way < 4 ? (fract(drift * 0.5 + 0.5) - 0.5) * 2.6 * step(0.001, abs(drift)) : drift;
    }
    uv += drift;
    float waves = 0.10 * clamp(u_params[7], 0.0, 1.0);
    uv += waves * vec2(sin(6.0 * uv.y + 1.7 * t), cos(5.0 * uv.x + 1.3 * t));

    vec2 soft = vec2(1.0, aspect) * max(blur, pcGap() / max(wide, 0.05));
    vec3 c = pcVivid(pcSoft(uv, min(soft, vec2(0.35)), edge), vivid);
    out_color = vec4(c * dim * pcThere(p01), 1.0);
}
