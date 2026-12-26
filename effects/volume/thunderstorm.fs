# Name
name: Thunderstorm
class: Thunderstorm
category: Volume
description: Lightning that grows down from rolling clouds, strikes the floor and lights the whole room, with rain falling through it
resolution: 44
speed: 40
global: speed brightness frequency detail size fps color surface bands thickness
slider: storm 0 100 45 unit pct | Storm: | How often lightning strikes (0 = clouds and rain only)
slider: aim 0 100 80 unit pct | Near your lights: | How often a strike runs through your lights (0 = anywhere)
slider: forks 0 100 65 unit pct | Forks: | How far the side branches reach (0 = one clean bolt)
slider: room_light 0 100 60 unit pct | Room light: | How strongly a strike lights the rest of the room (0 = only the bolt itself)
slider: clouds 0 100 55 unit pct | Clouds: | How deep the clouds hang under the ceiling (0 = clear sky)
slider: rain 0 100 40 unit pct | Rain: | How much rain falls (0 = dry)
param: atlas_sx
param: atlas_sy
param: atlas_sz
param: room_xmin
param: room_ymin
param: room_zmin
param: room_xmax
param: room_ymax
param: room_zmax
param: size_star
param: unit storm
param: unit forks
param: unit room_light
param: unit clouds
param: unit rain
param: unit aim
param: motion_clock
param: ndetail
param: gthickness
colors: 1B2A6B 4338CA 7C6CFF 9CC8FF EAF3FF
finish: light

# Effect
/* Everything is measured in true proportions, so a step of 1 is as long in every direction.
   particleMain works out two strikes once a frame, 32 pieces each:
     0..15 the main channel, 16..27 three branches of four pieces, 28 where it hits the floor,
     29..31 lightning hidden in the clouds.
   a = where a piece starts, the light it gives the room
   b = where it ends, how bright it is itself
   c = how white hot it is, the light it gives the clouds only
   d = where the light it gives ends: four long pieces do for the whole channel */
const float kStroke = 0.60; /* seconds from the first step down to the stroke */

vec3 tsScale() { return vec3(u_params[0], u_params[1], u_params[2]); }
vec3 tsPlace(vec3 p01) { return (p01 - 0.5) * tsScale(); }
vec3 tsLow() { return tsPlace(vec3(u_params[3], u_params[4], u_params[5])); }
vec3 tsHigh() { return tsPlace(vec3(u_params[6], u_params[7], u_params[8])); }
float tsTime() { return u_params[16] * 2.0; }
float tsRand(float seed, float n) { return vfxHash21(vec2(seed, n)); }

/* Straight lines between random corners, each finer set half as wide: the jagged way air breaks down. */
float tsJag(float u, float seed)
{
    float sum = 0.0;
    float amp = 0.5;
    float corners = 3.0;
    for(int o = 0; o < 3; ++o)
    {
        float x = u * corners;
        float i = floor(x);
        sum += amp * (mix(tsRand(seed, i + corners * 7.0), tsRand(seed, i + 1.0 + corners * 7.0), x - i) * 2.0 - 1.0);
        amp *= 0.55;
        corners *= 2.0;
    }
    return sum;
}

/* Whether this strike, or this branch of one, goes for a light. */
bool tsAims(float seed) { return u_light_count > 0 && tsRand(seed, 12.0) < clamp(u_params[15], 0.0, 1.0); }

/* The main channel: 0 in the clouds, 1 on the floor. */
vec3 tsChannel(float u, float seed)
{
    vec3 lo = tsLow();
    vec3 hi = tsHigh();
    vec3 size = hi - lo;
    vec2 from = lo.xz + size.xz * vec2(mix(0.15, 0.85, tsRand(seed, 1.0)), mix(0.15, 0.85, tsRand(seed, 2.0)));
    vec2 to = lo.xz + size.xz * vec2(mix(0.12, 0.88, tsRand(seed, 3.0)), mix(0.12, 0.88, tsRand(seed, 4.0)));
    float swing = 0.34 * min(size.y, max(size.x, size.z));
    vec2 at = mix(from, to, u) + vec2(tsJag(u, seed + 0.31), tsJag(u, seed + 0.67)) * swing * min(1.0, 5.0 * (1.0 - u));
    if(tsAims(seed))
    {
        /* Moved over as a whole, so that it runs right through the light. */
        vec3 light = tsPlace(vfxLightPlace(tsRand(seed, 13.0)));
        float by = clamp((hi.y - 0.04 * size.y - light.y) / max(0.96 * size.y, 1e-3), 0.0, 1.0);
        at += light.xz - mix(from, to, by)
            - vec2(tsJag(by, seed + 0.31), tsJag(by, seed + 0.67)) * swing * min(1.0, 5.0 * (1.0 - by));
    }
    at = clamp(at, lo.xz, hi.xz);
    return vec3(at.x, mix(hi.y - 0.04 * size.y, lo.y, u), at.y);
}

/* One smooth rise and a long fade in two parts, never down and up again: a strike is one flash, not a flicker. */
float tsStroke(float s)
{
    if(s <= 0.0) return 0.0;
    return smoothstep(0.0, 0.12, s) * (0.62 * exp(-s * 4.0) + 0.38 * exp(-s * 1.15)) * smoothstep(4.0, 2.6, s);
}

/* u = how far down the bolt a piece is. x = light, y = itself, z = heat. */
vec3 tsLit(float s, float u, float branch)
{
    float reached = kStroke * 0.95 * pow(u, 0.8);
    float down = smoothstep(reached - 0.02, reached + 0.05, s);
    float tip = down * exp(-max(s - reached, 0.0) * 9.0);
    float leader = (0.10 * down + 0.35 * tip) * smoothstep(kStroke + 0.35, kStroke, s);
    /* The bright stroke starts at the floor and runs up. */
    float since = s - kStroke - 0.10 * (1.0 - u);
    float stroke = tsStroke(since * mix(1.0, 1.7, branch)) * mix(1.0, 0.42, branch);
    float heat = smoothstep(0.0, 0.08, since) * exp(-max(since, 0.0) * 2.4);
    return vec3(stroke + 0.05 * leader, stroke + leader, max(heat, 0.15 * tip));
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float storm = clamp(u_params[10], 0.0, 1.0);
    float forks = clamp(u_params[11], 0.0, 1.0);
    int strike = i / 32;
    int k = i % 32;
    if(storm <= 0.0) return;
    float cycle = mix(13.0, 7.5, storm);
    float clock = tsTime() / cycle + 0.5 * float(strike) + 0.12;
    vec3 size = tsHigh() - tsLow();

    if(k >= 29)
    {
        /* Hidden in the clouds: soft lumps of light that swell and sink. */
        float own = clock * 1.6 + 0.37 * float(k - 29);
        float seed = floor(own) * 3.7 + float(i) * 11.3;
        float s = fract(own) * cycle / 1.6;
        float on = step(tsRand(seed, 5.0), 0.35 + 0.45 * storm);
        vec3 at = tsLow() + size * vec3(tsRand(seed, 6.0), 0.93, tsRand(seed, 7.0));
        a = vec4(at, 0.0);
        b = vec4(at + vec3(0.02), 0.0);
        d.xyz = b.xyz;
        c = vec4(0.15, on * 0.30 * smoothstep(0.0, 0.35, s) * exp(-s * 1.8), 0.0, 0.0);
        return;
    }

    float seed = floor(clock) * 5.3 + float(strike) * 71.0;
    float s = fract(clock) * cycle;
    if(tsRand(seed, 9.0) > 0.70 + 0.30 * storm) return;
    if(k < 16)
    {
        float u0 = float(k) / 16.0;
        float u1 = float(k + 1) / 16.0;
        vec3 lit = tsLit(s, u0, 0.0);
        a = vec4(tsChannel(u0, seed), (k % 4 == 0) ? tsLit(s, u0 + 0.125, 0.0).x : 0.0);
        d.xyz = tsChannel(u0 + 0.25, seed);
        b = vec4(tsChannel(u1, seed), lit.y);
        c.x = lit.z;
    }
    else if(k < 28)
    {
        if(forks <= 0.0) return;
        float branch = float((k - 16) / 4);
        float n = float((k - 16) % 4);
        float bs = seed + 17.0 * (branch + 1.0);
        float from = (3.0 + 3.0 * branch + floor(2.0 * tsRand(bs, 1.0))) / 16.0;
        vec3 root = tsChannel(from, seed);
        /* Away from the bolt, towards the roomier side, and down. */
        float turn = 6.2831853 * tsRand(bs, 2.0);
        vec2 out_way = vec2(cos(turn), sin(turn));
        vec2 middle = 0.5 * (tsLow().xz + tsHigh().xz);
        out_way *= dot(out_way, middle - root.xz) < 0.0 ? -1.0 : 1.0;
        vec3 way = normalize(vec3(out_way.x, -0.75, out_way.y));
        if(tsAims(bs))
        {
            vec3 to_light = tsPlace(vfxLightPlace(tsRand(bs, 13.0))) - root;
            way = length(to_light) > 0.05 ? normalize(to_light) : way;
        }
        way *= size.y * mix(0.35, 0.80, tsRand(bs, 3.0)) * forks;
        vec3 start = vec3(tsJag(0.0, bs + 0.2), 0.5 * tsJag(0.0, bs + 0.4), tsJag(0.0, bs + 0.6));
        vec3 ends[2];
        for(int e = 0; e < 2; ++e)
        {
            float u = (n + float(e)) / 4.0;
            vec3 wander = vec3(tsJag(u, bs + 0.2), 0.5 * tsJag(u, bs + 0.4), tsJag(u, bs + 0.6)) - start;
            ends[e] = clamp(root + way * u + wander * 0.22 * size.y * forks, tsLow(), tsHigh());
        }
        vec3 lit = tsLit(s, from + 0.45 * n / 4.0, 1.0);
        float thin = 1.0 - 0.18 * n;
        a = vec4(ends[0], 0.0);
        b = vec4(ends[1], lit.y * thin);
        c.x = lit.z * 0.8;
    }
    else
    {
        /* The floor glows where it was hit. */
        vec3 at = tsChannel(1.0, seed);
        float hit = tsStroke((s - kStroke) * 0.8);
        a = vec4(at, 0.8 * hit);
        b = vec4(at + vec3(0.0, 0.03, 0.0), 1.2 * hit);
        d.xyz = b.xyz;
        c.x = exp(-max(s - kStroke, 0.0) * 1.8);
    }
}

/* Clouds: 0..1, thick at the ceiling and torn below. */
float tsCloud(vec3 q, float top, float deep)
{
    float t = tsTime();
    float under = (top - q.y) / max(deep, 1e-3);
    if(under > 1.35) return 0.0;
    vec3 drift = vec3(0.10 * t, -0.02 * t, 0.06 * t);
    vec3 at = q * vec3(1.5, 2.2, 1.5) * mix(0.6, 1.4, clamp(u_params[17], 0.0, 1.0)) + drift;
    at += 0.7 * (vfxNoise3(at * 0.8 + 3.1) - 0.5);
    float puff = vfxFbm3(at, 3.0);
    return smoothstep(0.30, 0.72, puff + 0.42 - 0.62 * under);
}

/* How much of a falling drop is here. */
float tsRain(vec3 q, float amount)
{
    float t = tsTime();
    float cell = 0.24;
    vec2 home = floor(q.xz / cell);
    float lane = vfxHash21(home + 0.5);
    if(lane > amount) return 0.0;
    vec2 middle = (home + 0.30 + 0.40 * vec2(vfxHash21(home + 3.7), vfxHash21(home + 8.1))) * cell;
    float side = length(q.xz - middle) / 0.055;
    float gap = 1.3;
    float along = fract((q.y + t * mix(1.5, 2.1, vfxHash21(home + 5.9))) / gap + lane * 7.0) * gap;
    /* A round front below, a tail above. */
    float drop = smoothstep(0.0, 0.06, along) * exp(-along * 7.0);
    return drop * exp(-side * side);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = tsPlace(p01);
    vec3 lo = tsLow();
    vec3 hi = tsHigh();
    float tall = max(hi.y - lo.y, 1e-3);
    float size = clamp(u_params[9], 0.35, 2.5);
    float spread = clamp(u_params[12], 0.0, 1.0);
    float clouds = clamp(u_params[13], 0.0, 1.0);
    float rain = clamp(u_params[14], 0.0, 1.0);

    /* Never so thin that it slips between the lights. */
    float thick = max(0.045 * size * clamp(u_params[18], 0.3, 3.0), 0.09 * u_light_gap);
    float bolt = 0.0;
    float heat = 0.0;
    float room = 0.0;  /* light that gets here from every piece */
    float sheet = 0.0; /* and from the lightning inside the clouds */
    KEEP_LOOP for(int i = 0; i < 64; ++i)
    {
        vec4 a = particle(i, 0);
        vec4 b = particle(i, 1);
        vec4 c = particle(i, 2);
        if(a.w + b.w + c.y < 0.002) continue;
        vec3 from = q - a.xyz;
        if(b.w > 0.0)
        {
            vec3 way = b.xyz - a.xyz;
            vec3 off = from - way * clamp(dot(from, way) / max(dot(way, way), 1e-6), 0.0, 1.0);
            /* Bright core, soft glow of the air around it. */
            float x = dot(off, off) / (thick * thick);
            float near = b.w * (1.0 / (1.0 + x * x) + 0.16 / (1.0 + 0.10 * x));
            bolt = max(bolt, near);
            heat = max(heat, c.x * near);
        }
        if(a.w + c.y > 0.0)
        {
            /* A glowing line lights a place by the angle it fills, over how far off it is. */
            vec3 way = particle(i, 3).xyz - a.xyz;
            float len = max(length(way), 1e-4);
            float along = dot(from, way) / len;
            float off = sqrt(max(dot(from, from) - along * along, 0.0) + 0.06);
            float seen = (atan((len - along) / off) + atan(along / off)) / off;
            room += a.w * seen;
            sheet += c.y * seen;
        }
    }

    float cloud = (clouds > 0.0) ? tsCloud(q, hi.y, tall * mix(0.12, 0.60, clouds)) : 0.0;
    float drops = (rain > 0.0) ? tsRain(q, rain) : 0.0;
    /* In a narrow box a strike is close to everything: less light, or all of it goes white. */
    float reach = room * spread * mix(0.30, 1.05, clamp(min(hi.x - lo.x, hi.z - lo.z), 0.0, 1.0));

    /* The night, the clouds and the rain shine back what reaches them. */
    float light = 5.0 * bolt
                + 0.55 * reach
                + cloud * (0.05 + 0.16 * cloud + 0.60 * (room + 7.0 * sheet))
                + drops * (0.45 + 1.2 * reach) * (1.0 - 0.8 * cloud);
    float shown = pow(1.0 - exp(-light), 0.70);
    float of_bolt = clamp(5.0 * bolt / max(light, 1e-4), 0.0, 1.0);
    /* Cold violet in the dark, blue white in the light. */
    float tone = mix(mix(0.22 * cloud, 0.95, clamp(1.4 * reach + 0.5 * drops, 0.0, 1.0)), mix(0.60, 1.0, shown), of_bolt);
    out_color = vec4(shown, tone, clamp(1.3 * heat + 0.25 * clamp(reach, 0.0, 1.0), 0.0, 1.0), 1.0);
}
