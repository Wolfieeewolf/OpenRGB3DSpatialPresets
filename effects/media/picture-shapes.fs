# Name
name: Picture Shapes
class: PictureShapes
category: Media
description: Your picture or GIF as a real thing in the room - a turning lantern, a tunnel you fly through, pictures that sail past you, or shapes that grow out of the middle
global: media speed brightness size fps surface
resolution: 48
speed: 40
pattern_label: Mode:
pattern_key: thing
pattern: Lantern | A lantern turns in the middle of the room and throws your picture on everything round it.
pattern: Tunnel | You fly through a tunnel with your picture on its walls.
pattern: Sailing by | Copies of your picture sail through the room and light what they pass.
pattern: Growing | Simple: shapes with your picture on them grow out of the middle, one after the other.
combo: lantern_shape 0 @thing:0,3 | Shape:
option: Ball
option: Cube
option: Diamond
option: Drum
combo: fly_way 0 @thing:1,2 | Comes from:
option: The front
option: The back
option: The left
option: The right
slider: how_many 1 6 4 @thing:1,2 | How many: | Pictures round the tunnel, or how many sail by at once
slider: picture_sharp 0 100 55 pct | Sharpness: | Low is soft and calm, high shows small details when you have many lights
slider: vivid 0 100 45 unit pct | Vivid: | Stronger colours and darker shadows, photos look better on lights this way
slider: aim 0 100 60 unit pct @thing:2 | Near your lights: | How much they pass close to your lights (0 = anywhere in the room)
slider: room_light 0 100 40 unit pct @thing:2,3 | Room light: | A soft glow in the colours of the picture behind it all (0 = dark)
slider: gif_speed 0 300 100 pct | GIF speed: | 100 is as the GIF was made, 0 holds the picture
param: motion_clock
param: pattern
param: size_star
param: combo lantern_shape
param: combo fly_way
param: raw how_many
param: unit vivid
param: unit aim
param: unit room_light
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
vec3 pcTurn(vec3 d, float yaw, float tip)
{
    d.xz = mat2(cos(yaw), -sin(yaw), sin(yaw), cos(yaw)) * d.xz;
    d.yz = mat2(cos(tip), -sin(tip), sin(tip), cos(tip)) * d.yz;
    return d;
}
/* Where on the skin of a shape the way `d` comes out: uv, and how near an edge between two faces (1 = on it). */
vec3 pcSkin(vec3 d, int shape)
{
    d /= max(length(d), 1e-4);
    vec3 a = abs(d);
    float round_it = atan(d.z, d.x) / 6.2831853 + 0.5;
    if(shape == 1)
    {
        float most = max(a.x, max(a.y, a.z));
        vec2 f = a.x >= most ? vec2(-sign(d.x) * d.z, d.y) : (a.z >= most ? vec2(sign(d.z) * d.x, d.y) : vec2(d.x, -sign(d.y) * d.z));
        f /= most;
        return vec3(0.5 + 0.5 * f, smoothstep(0.80, 1.0, max(abs(f.x), abs(f.y))));
    }
    if(shape == 2)
    {
        float up = a.y / (a.x + a.y + a.z);
        float side = fract(4.0 * round_it);
        return vec3(side, 0.5 + 0.5 * sign(d.y) * up, max(smoothstep(0.38, 0.5, abs(side - 0.5)), smoothstep(0.12, 0.0, up)));
    }
    if(shape == 3)
    {
        float out_way = length(d.xz);
        if(a.y > out_way) return vec3(0.5 + 0.5 * d.xz / a.y, smoothstep(0.80, 1.0, out_way / a.y));
        return vec3(2.0 * round_it, 0.5 + 0.5 * d.y / out_way, smoothstep(0.80, 1.0, a.y / out_way));
    }
    return vec3(2.0 * round_it, 0.5 + asin(clamp(d.y, -1.0, 1.0)) / 3.14159265, 0.0);
}
/* How far out a place is, 1 on the skin of a shape of size 1. */
float pcOut(vec3 q, int shape)
{
    vec3 a = abs(q);
    if(shape == 1) return max(a.x, max(a.y, a.z)) * 1.15;
    if(shape == 2) return (a.x + a.y + a.z) * 0.68;
    if(shape == 3) return max(length(q.xz), a.y) * 1.08;
    return length(q);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int mode = pcPick(1, 3.0);
    float t = u_params[0];
    float size = clamp(u_params[2], 0.35, 2.5);
    int shape = pcPick(3, 3.0);
    float many = clamp(floor(u_params[5] + 0.5), 1.0, 6.0);
    float vivid = clamp(u_params[6], 0.0, 1.0);
    vec3 low = pcLow();
    vec3 span = max(pcHigh() - low, 0.0) * u_shape.xyz;
    vec3 q = (clamp((p01 - low) / max(pcHigh() - low, 1e-3), 0.0, 1.0) - 0.5) * span;
    float longest = max(max(span.x, max(span.y, span.z)), 1e-3);
    float reach = 0.5 * max(length(span), 1e-3);
    /* A keyboard lies below what hangs over it. */
    if(span.y < 0.15 * longest) q.y -= 0.30 * longest;
    float aspect = pcAspect();
    float gap = pcGap();
    float there = pcThere(p01);
    vec3 c = vec3(0.0);

    if(mode == 0)
    {
        vec3 d = pcTurn(q, 0.55 * t, 0.35 * sin(0.31 * t));
        vec3 skin = pcSkin(d, shape);
        vec2 uv = 0.5 + (skin.xy - 0.5) / size;
        c = pcSoft(uv, vec2(1.0, aspect) * clamp(0.35 * gap / reach, 0.01, 0.2), 0) * (1.0 - 0.65 * skin.z);
        /* Brighter close to it. */
        c *= mix(1.25, 0.9, clamp(length(q) / reach, 0.0, 1.0));
    }
    else if(mode == 1)
    {
        int from = pcPick(4, 3.0);
        vec3 r = from < 2 ? q : vec3(q.z, q.y, q.x);
        float deep = from == 0 || from == 2 ? r.z : -r.z;
        float half_long = 0.5 * max(from < 2 ? span.z : span.x, 0.3 * longest);
        /* It sways a little, like a road in the air. */
        vec2 ring = r.xy - 0.10 * longest * vec2(sin(0.5 * t + 1.5 * deep / half_long), 0.5 * cos(0.4 * t + 1.2 * deep / half_long));
        float round_it = atan(ring.y, ring.x) / 6.2831853 + 0.5;
        vec2 uv = vec2(round_it * 2.0 * ceil(0.5 * many), (deep / half_long - 1.1 * t) * 0.5 / size);
        c = pcSoft(uv, vec2(0.05, 0.05) + 0.4 * gap / reach, 0);
        /* Rings of light run along with it. */
        float ribs = 0.5 + 0.5 * cos(6.2831853 * uv.y);
        c *= mix(0.55, 1.2, smoothstep(0.1, 0.9, ribs));
    }
    else if(mode == 2)
    {
        int from = pcPick(4, 3.0);
        float tall = 0.62 * size * max(min(span.y > 0.15 * longest ? span.y : longest, longest), 0.35 * longest);
        vec2 half_size = 0.5 * tall * vec2(clamp(aspect, 0.6, 1.8), 1.0);
        float glow = max(0.5 * tall, 1.6 * gap);
        float all = 0.0;
        KEEP_LOOP for(int i = 0; i < 6; ++i)
        {
            if(float(i) >= many) continue;
            float turn = 0.16 * t + float(i) / many;
            float trip = floor(turn);
            float on = fract(turn);
            vec3 mid = vec3(vfxHash31(vec3(float(i), trip, 1.0)), vfxHash31(vec3(float(i), trip, 2.0)), vfxHash31(vec3(float(i), trip, 3.0)));
            if(u_light_count > 0 && vfxHash31(vec3(float(i), trip, 4.0)) < u_params[7])
            {
                mid = (vfxLightPlace(mid.x) - low) / max(pcHigh() - low, 1e-3);
            }
            vec3 place = (mid - 0.5) * span;
            if(span.y < 0.15 * longest) place.y -= 0.30 * longest;
            float along = mix(-0.75, 0.75, on);
            if(from == 1 || from == 3) along = -along;
            if(from < 2) place.z = along * max(span.z, 0.3 * longest); else place.x = along * max(span.x, 0.3 * longest);
            place.y += 0.05 * longest * sin(1.1 * t + 2.0 * float(i));
            vec3 r = q - place;
            if(from >= 2) r = r.zyx;
            r = pcTurn(r, 0.5 * sin(0.6 * t + 1.7 * float(i)), 0.25 * sin(0.5 * t + float(i)));
            vec3 past = vec3(max(abs(r.xy) - half_size, 0.0), r.z);
            float near = exp(-dot(past, past) / (glow * glow)) * smoothstep(0.0, 0.12, on) * smoothstep(1.0, 0.88, on);
            if(near < 0.01) continue;
            vec3 pic = pcSoft(0.5 + 0.5 * clamp(r.xy / half_size, -1.0, 1.0), vec2(0.04) + 0.25 * gap / tall, 2);
            c = max(c, pic * near * 1.25);
            all = max(all, near);
        }
        vec3 mood = pcSoft(vec2(0.5), vec2(0.38), 0);
        c += mood * 0.6 * u_params[8] * (1.0 - all);
    }
    else
    {
        vec3 r = pcTurn(q, 0.35 * t, 0.25 * sin(0.23 * t));
        float far = pcOut(r, shape) / reach;
        /* The next one starts when the last is half way. */
        float wave = far * 1.5 / size - 0.45 * t;
        float at = fract(wave);
        float skin_wide = clamp(0.8 * gap / reach, 0.06, 0.25);
        /* A bright front, and a tail behind it that fades towards the middle. */
        float body = smoothstep(1.0, 1.0 - skin_wide, at) * smoothstep(0.05, 0.95, at);
        vec3 skin = pcSkin(r, shape);
        c = pcSoft(skin.xy, vec2(1.0, aspect) * clamp(0.35 * gap / reach, 0.01, 0.2), 0) * 1.25 * body * (1.0 - 0.5 * skin.z);
        vec3 mood = pcSoft(vec2(0.5), vec2(0.38), 0);
        c += mood * 0.6 * u_params[8] * (1.0 - body);
    }
    out_color = vec4(pcVivid(min(c, 1.0), vivid) * there, 1.0);
}
