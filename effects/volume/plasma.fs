# Name
name: Plasma
class: Plasma
category: Volume
description: Glowing plasma: living filaments all around you, a globe whose arcs reach out to your lights, waves that roll out past you, and the classic patterns
resolution: 48
speed: 40
global: speed brightness frequency detail size fps color surface bands thickness
pattern_label: Pattern:
pattern_key: pattern_type
pattern: Around you | Glowing filaments that twist and drift through the whole room.
pattern: Plasma globe | A hot core; its arcs reach out and touch your lights.
pattern: Plasma waves | Torn shells of plasma roll out from the middle and past you.
pattern: Classic | Layered sines in X/Y plus mild radial and Z terms.
pattern: Swirl | A swirl that turns, with waves through the depth.
pattern: Ripple | Radial rings from center.
pattern: Organic | Coupled flows with nested sines.
pattern: Noise | High-frequency grain.
pattern: CubeFire | Rising tongues with floor heat.
slider: arcs 0 100 55 unit pct @pattern_type:1 | Arcs: | How many arcs reach out of the core
slider: wild 0 100 50 unit pct | Wildness: | How much the plasma twists and tears (0 = calm)
slider: gas 0 100 45 unit pct | Glow between: | How much the gas between the bright parts glows
slider: core 0 100 55 unit pct @pattern_type:1,2 | Core: | How bright the middle is
slider: aim 0 100 50 unit pct | Near your lights: | How much the plasma gathers on your lights (0 = all over the room)
slider: room_light 0 100 40 unit pct | Room light: | How strongly the plasma lights your walls and things
param: motion_clock
param: pattern
param: size_star
param: ndetail
param: gthickness
param: freq_n
param: unit arcs
param: unit wild
param: unit gas
param: unit core
param: unit aim
param: unit room_light
colors: 1B0F8F 5A22FF B030FF FF3FA8 FF9E7A
finish: light

# Effect
/* What one kind of plasma gives here - light, how hot it is (its place on the colours), how white. */
struct Plasma
{
    float light;
    float heat;
    float white;
};

/* Knots of plasma: each sits on one of your lights for a while, then on another. 0..1. */
float plKnots(vec3 p01, float t, float size)
{
    float aim = clamp(u_params[10], 0.0, 1.0);
    if(u_light_count <= 0 || aim <= 0.0) return 0.0;
    float wide = 0.17 * sqrt(size);
    float sum = 0.0;
    KEEP_LOOP for(int i = 0; i < 6; ++i)
    {
        float who = float(i) * 5.31;
        float clock = t * mix(0.11, 0.19, vfxHash11(who + 0.9)) + vfxHash11(who + 3.3);
        float s = fract(clock);
        vec3 off = (p01 - vfxLightPlace(vfxHash11(who + 2.71 * mod(floor(clock), 311.0) + 1.1))) * u_shape.xyz / wide;
        sum += exp(-dot(off, off)) * smoothstep(0.0, 0.3, s) * smoothstep(1.0, 0.7, s);
    }
    return aim * (1.0 - exp(-1.6 * sum));
}

/* Its light on the walls and on your things: x = light, y = place on the colours. */
vec2 plWash(vec3 p01, float t)
{
    vec3 q = (p01 - 0.5) * u_shape.xyz;
    vec3 to_wall = (0.5 - abs(p01 - 0.5)) * u_shape.xyz;
    float wall = max(exp(-9.0 * min(to_wall.x, min(to_wall.y, to_wall.z))), vfxLightsNear(p01));
    float slow = vfxNoise3(q * 1.7 + vec3(2.0, 0.25 * t, 7.0));
    return vec2(0.34 * clamp(u_params[11], 0.0, 1.0) * wall * (0.25 + slow), smoothstep(0.25, 0.75, vfxNoise3(q * 1.3 + vec3(9.0, 4.0, 0.20 * t))));
}

/* A filament: a thin hot line with a glow round it. */
float plLine(float off, float wide) { return exp(-off * off / (wide * wide)) + 0.22 * exp(-abs(off) / (2.2 * wide)); }

/* Filaments are where torn sheets of noise cross zero: on a wall or a strip that is a line that wanders. */
Plasma plAround(vec3 at, float t, float fine, float thick, float wild, float gas, float gap, float knot)
{
    vec3 torn = vfxDomainWarp(at, t * 0.35, 0.25 + 1.10 * wild);
    vec3 drift = vec3(0.30, -0.48, 0.38) * t;
    float wide = max(0.075 * thick, 0.16 * gap);
    float big = plLine((vfxNoise3(torn + drift) * 2.0 - 1.0) * (1.0 - 0.50 * knot), wide);
    float small = plLine(vfxNoise3(torn * 2.1 - drift * 1.4 + 9.7) * 2.0 - 1.0, wide * 1.5);
    float cloud = smoothstep(0.25, 0.80, vfxFbm3(at * 0.8 - drift * 0.6 + 3.1, 2.0));
    cloud = max(cloud, knot);
    float vein = big * (0.35 + 0.65 * cloud) + mix(0.15, 0.55, fine) * small * cloud;
    float light = (1.40 + 0.70 * knot) * vein + gas * (0.10 + 0.50 * cloud * cloud);
    float slow = smoothstep(0.28, 0.70, vfxNoise3(at * 0.95 + vec3(5.0, t * 0.30, 1.0)));
    return Plasma(light, 0.85 * slow + 0.22 * clamp(vein, 0.0, 1.0), 0.55 * smoothstep(0.80, 1.5, big + 0.5 * small * cloud));
}

/* The core stands in the middle of your lights. Each arc lives for a while on one of them, then finds another. */
Plasma plGlobe(vec3 here, float t, float reach, float size, float fine, float thick, float arcs, float wild, float gas, float core,
               float gap)
{
    int count = int(mix(2.0, 14.0, arcs) + 0.5);
    float wide = max(0.034 * thick * sqrt(size) * reach, 0.32 * gap);
    float bend = (0.05 + 0.32 * wild) * reach;
    float away = length(here) / reach;
    vec3 sum = vec3(0.0);
    float white = 0.0;
    KEEP_LOOP for(int i = 0; i < count; ++i)
    {
        float who = float(i) * 7.13;
        float clock = t * mix(0.22, 0.42, vfxHash11(who + 0.7)) + vfxHash11(who + 2.1);
        float trip = floor(clock);
        float s = clock - trip;
        float seed = who + trip * 3.37;
        float pull = 1.0 - clamp(u_params[10], 0.0, 1.0);
        vec3 to = u_light_count > 0 && vfxHash11(seed + 8.3) >= pull * pull ? vfxLightPlace(vfxHash11(seed + 0.3))
                                    : vec3(vfxHash11(seed + 0.3), vfxHash11(seed + 1.9), vfxHash11(seed + 4.7));
        to = (to - 0.5) * u_shape.xyz;
        float len = max(length(to), 0.02);
        float u = clamp(dot(here, to) / (len * len), 0.0, 1.0);
        vec3 off = here - to * u;
        /* The arc bends more in its middle; its foot creeps about on what it touches. */
        vec3 way = vec3(u * mix(1.6, 5.0, fine) * len / reach - t * 1.6, who, t * 0.9);
        vec3 curve = vec3(vfxNoise3(way), vfxNoise3(way + 17.0), vfxNoise3(way + 41.0)) * 2.0 - 1.0;
        off -= curve * bend * (sin(u * 3.14159) + 0.25 * u);
        float alive = smoothstep(0.0, 0.16, s) * smoothstep(1.0, 0.80, s);
        float out_to = smoothstep(0.0, 0.22, s) * 1.2;
        float d = length(off);
        float line = plLine(d, wide) * alive * smoothstep(out_to, out_to - 0.2, u) * mix(0.75, 1.0, u);
        /* Where it lands the light blooms and crawls outwards in torn bits. */
        float from = length(here - to);
        float land = from / (2.4 * wide);
        float crawl = smoothstep(0.45, 0.75, vfxNoise3(here * mix(3.0, 7.5, fine) / reach + vec3(who, -t * 1.3, t * 0.8)));
        line += (0.50 * exp(-land * land) + 0.55 * crawl * exp(-from / (0.30 * reach))) * alive * smoothstep(0.12, 0.30, s);
        vfxAddLight(sum, line, 0.42 * u + 0.62 * vfxHash11(seed + 6.1));
        white = max(white, exp(-d * d / (wide * wide) * 2.0) * alive * 0.45);
    }
    float mist = smoothstep(0.25, 0.80, vfxFbm3(here / reach * 1.7 + vec3(0.0, -t * 0.25, t * 0.15), 2.0));
    float haze = gas * (0.06 + 0.34 * mist) * mix(1.0, 0.55, clamp(away, 0.0, 1.0));
    float heart = core * exp(-away * away / (0.05 * size));
    float arc = 1.5 * sum.x;
    float light = arc + haze + 1.5 * heart;
    float heat = (arc * vfxLightHue(sum) + haze * 0.35 * mist + 1.5 * heart * 0.50) / max(light, 1e-4);
    return Plasma(light, heat, white + 0.6 * heart);
}

/* Shells that swell out of the middle, torn by the same moving noise as the filaments. */
Plasma plWaves(vec3 here, float t, float reach, float size, float fine, float thick, float wild, float gas, float core)
{
    vec3 at = here / reach;
    float away = length(at);
    float tear = vfxFbm3(at * mix(1.6, 3.2, fine) + vec3(0.0, 0.0, t * 0.30), 3.0) - 0.5;
    float ring = away * 1.7 / size + tear * 2.4 * wild - t * 0.42;
    float shell = floor(ring + 0.5);
    float d = (ring - shell) / (0.17 * sqrt(thick));
    /* Steep in front, a long glowing tail behind. */
    float front = d > 0.0 ? exp(-d * d) : exp(d * 0.75);
    float veins = plLine(vfxNoise3(at * mix(3.0, 6.0, fine) + vec3(t * 0.4, 0.0, -t * 0.3)) * 2.0 - 1.0, 0.22 * thick);
    float light = front * (0.75 + 0.60 * veins) + gas * (0.10 + 0.40 * smoothstep(-0.2, 0.3, tear));
    float heart = core * exp(-away * away / (0.07 * size));
    float tone = vfxLoop01(shell * 0.37 + 0.25) * 0.75 + 0.25 * front;
    return Plasma(light + 0.9 * heart, mix(tone, 0.70, clamp(heart, 0.0, 1.0)),
                  0.55 * smoothstep(0.7, 1.0, front) * veins + 0.4 * heart);
}

float finalizePlasma01(float raw, float bias, float gain)
{
    float v = (raw + 6.0) / 12.0;
    v = clamp(v + bias, 0.0, 1.0);
    if(gain > 0.01 && abs(gain - 1.0) > 0.001)
        v = pow(v, gain);
    return clamp(v, 0.0, 1.0);
}
/* The six patterns made of waves: 0..1. */
float classicPlasma(vec3 p01, float clock_in, float freq_scale_e, float freq_n, int pattern_type)
{
    float prog = clock_in * (0.90 + 0.45 * freq_n);
    /* Soften spatial freq so sparse rooms keep broad lobes. */
    float fs = freq_scale_e * 0.72;
    float coord1 = p01.x;
    float coord2 = p01.y;
    float coord3 = p01.z;
    float plasma_value = 0.5;

    if(pattern_type == 3)
    {
        plasma_value =
            sin((coord1 + prog * 0.55) * fs * 8.0) +
            sin((coord2 + prog * 0.48) * fs * 6.5) +
            sin((coord1 + coord2 + prog * 0.38) * fs * 5.0) +
            cos((coord1 - coord2 + prog * 0.62) * fs * 5.5) +
            sin(sqrt(coord1 * coord1 + coord2 * coord2) * fs * 4.2 + prog * 0.42) +
            cos(coord3 * fs * 3.4 + prog * 0.28);
        plasma_value = finalizePlasma01(plasma_value, 0.02, 1.05);
    }
    else if(pattern_type == 4)
    {
        /* Ideas only (kaleido / swirlpool feel): polar fold + Z lift for sparse rooms. */
        float angle = atan(coord2 - 0.5, coord1 - 0.5);
        float radius = sqrt((coord1 - 0.5) * (coord1 - 0.5) + (coord2 - 0.5) * (coord2 - 0.5));
        float fold = abs(fract(angle / 6.2831853 * 3.0 + prog * 0.08) - 0.5) * 2.0;
        plasma_value =
            sin(angle * 3.0 + radius * fs * 7.5 + prog * 0.70) +
            sin(angle * 2.0 - radius * fs * 5.5 + prog * 0.52) +
            cos(angle * 5.0 + radius * fs * 3.6 - prog * 0.60) +
            0.85 * sin(fold * 6.2831853 + radius * fs * 4.0 - prog * 0.45) +
            sin(coord3 * fs * 4.2 + prog * 0.35) +
            cos((angle * 2.0 + coord3 * fs * 2.8) + prog * 0.40);
        plasma_value = finalizePlasma01(plasma_value, -0.02, 1.18);
    }
    else if(pattern_type == 5)
    {
        float dist_from_center = length(p01 - 0.5);
        plasma_value =
            sin(dist_from_center * fs * 9.0 - prog * 0.95) +
            sin(dist_from_center * fs * 13.0 - prog * 0.72) +
            cos(dist_from_center * fs * 6.5 + prog * 0.55) +
            sin((coord1 + coord2) * fs * 4.0 + prog * 0.28) * 0.45 +
            cos(coord3 * fs * 3.2 - prog * 0.18) * 0.40;
        plasma_value = finalizePlasma01(plasma_value, 0.03, 1.15);
    }
    else if(pattern_type == 6)
    {
        float flow1 = sin(coord1 * fs * 6.5 + sin(coord2 * fs * 9.0 + prog * 0.35) + prog * 0.18);
        float flow2 = cos(coord2 * fs * 7.0 + cos(coord3 * fs * 8.5 + prog * 0.40));
        float flow3 = sin(coord3 * fs * 5.5 + sin(coord1 * fs * 10.0 + prog * 0.22));
        float flow4 = cos((coord1 + coord2) * fs * 4.5 + sin(prog * 0.45));
        float flow5 = sin((coord2 + coord3) * fs * 4.0 + cos(prog * 0.52));
        plasma_value = flow1 + flow2 + flow3 + flow4 + flow5;
        plasma_value = finalizePlasma01(plasma_value, 0.05, 0.92);
    }
    else if(pattern_type == 7)
    {
        float n1 = sin((coord1 + prog * 0.18) * fs * 22.0) *
                   sin((coord2 + prog * 0.12) * fs * 28.0) *
                   sin((coord3 + prog * 0.22) * fs * 18.0);
        float n2 = sin((coord1 * 2.0 + coord2 + prog * 0.30) * fs * 12.0) *
                   cos((coord2 * 1.5 + coord3 + prog * 0.35) * fs * 14.0);
        float n3 = cos((coord1 + coord2 * 1.8 + coord3) * fs * 9.0 + prog * 0.55);
        plasma_value = n1 * 0.45 + n2 * 0.40 + n3 * 0.25;
        plasma_value = finalizePlasma01(plasma_value, 0.0, 1.35);
    }
    else
    {
        /* Ideas only (perlin/doom fire wind): lateral sway + rising tongues. */
        float y = coord2 - prog * 0.18;
        float wind = 0.12 * sin(prog * 0.55 + coord2 * 3.0);
        float turb = 0.22 * sin((coord1 * 2.6 + coord3 * 2.2) * fs * 6.0 + prog * 1.1);
        float xw = coord1 + wind + turb * sin(y * fs * 7.5 + prog * 0.55);
        float zw = coord3 + wind * 0.7 + turb * cos(y * fs * 7.0 - prog * 0.48);
        float tongues =
            sin(xw * fs * 10.0 + prog * 0.90) +
            cos(zw * fs * 8.5 - prog * 0.70) +
            0.7 * sin((xw + zw) * fs * 6.5 + y * fs * 11.0 - prog * 1.4) +
            0.55 * cos(y * fs * 12.0 + prog * 0.42) +
            0.35 * sin((xw - zw) * fs * 5.0 + y * fs * 8.0 - prog * 1.05);
        float floor_heat = pow(clamp(1.0 - coord2, 0.0, 1.0), 0.50);
        plasma_value = tongues * (0.35 + 0.65 * floor_heat) + 1.35 * floor_heat;
        plasma_value = pow(clamp((plasma_value + 3.0) / 6.0, 0.0, 1.0), 0.68);
    }
    return plasma_value;
}

/* A wave pattern as glowing plasma: in true proportions, torn by moving noise, with hot lines along the crests. */
vec4 wavePlasma(vec3 p01, float freq_n, int pattern_type)
{
    float t = u_params[0];
    float size = clamp(u_params[2], 0.35, 2.5);
    float fine = clamp(u_params[3], 0.0, 1.0);
    float thick = clamp(u_params[4], 0.3, 3.0);
    float wild = clamp(u_params[7], 0.0, 1.0);
    float gas = clamp(u_params[8], 0.0, 1.0);
    vec3 at = (p01 - 0.5) * u_shape.xyz;
    at = vfxDomainWarp(at * 3.0, t * 0.7, 0.75 * wild) / 3.0 + 0.5;
    /* The flames still have to know how high they are. */
    if(pattern_type == 8) at.y = mix(p01.y, at.y, 0.35);
    float waves = mix(1.0, 3.2, freq_n) * mix(0.90, 1.50, fine) / size;
    float v = classicPlasma(at, t * (pattern_type == 6 ? 6.0 : 2.6), waves, freq_n, pattern_type);
    /* Each pattern swings over its own range. */
    vec2 swing = pattern_type == 7 ? vec2(0.27, 0.50) : pattern_type == 8 ? vec2(0.50, 0.98) : vec2(0.22, 0.80);
    float high = clamp((v - swing.x) / (swing.y - swing.x), 0.0, 1.0);
    float knot = plKnots(p01, t * 2.6, size);
    high = mix(high, 0.62 + 0.25 * (high - 0.5), 0.8 * knot);
    float body = high * high * (3.0 - 2.0 * high);
    float wide = 0.055 * thick;
    float crest = plLine(high - 0.62, wide) + mix(0.2, 0.7, fine) * plLine(high - 0.28, wide * 0.8);
    float light = mix(0.12, 0.85, gas) * body + 0.75 * crest * (0.35 + 0.65 * body) + 0.06 * gas;
    float place = vfxLoop01(high + 0.75 * (p01.x + p01.y + p01.z) + 0.10 * t);
    vec2 wash = plWash(p01, t * 2.6);
    place = mix(place, wash.y, wash.x / max(light + wash.x, 1e-4));
    light += wash.x;
    return vec4(1.0 - exp(-2.4 * light), place, 0.30 * smoothstep(0.75, 1.2, crest) * body, 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int pattern_type = int(u_params[1] + 0.5);
    float freq_n = clamp(u_params[5], 0.0, 1.0);
    if(pattern_type >= 3)
    {
        out_color = wavePlasma(p01, freq_n, pattern_type);
        return;
    }
    float t = u_params[0] * mix(1.6, 3.4, freq_n);
    float size = clamp(u_params[2], 0.35, 2.5);
    float fine = clamp(u_params[3], 0.0, 1.0);
    float thick = clamp(u_params[4], 0.3, 3.0);
    float wild = clamp(u_params[7], 0.0, 1.0);
    float gas = clamp(u_params[8], 0.0, 1.0);
    float core = clamp(u_params[9], 0.0, 1.0);
    vec3 here = (p01 - 0.5) * u_shape.xyz;
    float reach = max(0.5 * length(u_shape.xyz), 0.1);
    Plasma p;
    if(pattern_type == 0)
    {
        float scale = mix(1.5, 3.4, fine) / (size * reach);
        p = plAround(here * scale, t, fine, thick, wild, gas, min(u_light_gap * scale, 0.5),
                     plKnots(p01, t, size));
    }
    else if(pattern_type == 1)
        p = plGlobe(here, t, reach, size, fine, thick, clamp(u_params[6], 0.0, 1.0), wild, gas, core, min(u_light_gap, 0.2 * reach));
    else
    {
        /* The waves start at a place that wanders from light to light. */
        if(u_light_count > 0)
        {
            float s = t * 0.13;
            vec3 from = mix(vfxLightPlace(vfxHash11(mod(floor(s), 311.0) + 0.6)), vfxLightPlace(vfxHash11(mod(floor(s) + 1.0, 311.0) + 0.6)),
                            smoothstep(0.1, 1.0, fract(s)));
            here -= (from - 0.5) * u_shape.xyz * clamp(u_params[10], 0.0, 1.0);
        }
        p = plWaves(here, t, reach, size, fine, thick, wild, gas, core);
    }
    /* Arcs that mix end up in the middle of the colours; this keeps both ends in play. */
    if(pattern_type == 1) p.heat = 0.5 + (p.heat - 0.5) * 1.7 + 1.1 * (vfxNoise3(here / reach * 2.6 + vec3(4.0, 8.0, 0.15 * t)) - 0.5);
    vec2 wash = plWash(p01, t);
    p.heat = mix(p.heat, wash.y, wash.x / max(p.light + wash.x, 1e-4));
    p.light += wash.x;
    out_color = vec4(pow(1.0 - exp(-1.5 * p.light), 1.15), clamp(p.heat, 0.0, 1.0), clamp(0.6 * p.white, 0.0, 1.0), 1.0);
}
