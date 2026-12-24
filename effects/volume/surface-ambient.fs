# Name
name: Surface Ambient
class: SurfaceAmbient
category: Volume
description: The room's own walls, floor and ceiling become fire, water, slime, lava, embers, ocean or steam
global: speed brightness frequency detail size scale fps color surface position strip bands thickness
resolution: 48
user_colors: 1
sample: room
combo: style 1 | Preset:
option: None (use Motion + colors) | Custom: pick Motion and use Colors and Patterns.
option: Fire | Flames climb the walls from a glowing floor.
option: Water | Water runs down the walls, with light dancing on it.
option: Slime | Thick shiny blobs that slide down.
option: Lava | Dark crust with glowing cracks, flowing slowly.
option: Embers | Glowing coals on the floor and sparks that rise.
option: Ocean | Slow swell with light dancing on it.
option: Steam | Soft puffs that rise and thin out.
combo: motion 0 @style:0 | Motion:
option: Soft field
option: Waterfall
option: Rain
option: Drip
option: Fire rise
option: Waves
option: Pulse
param: surface_mask
param: combo style
param: sa_motion
param: sa_h_pct
param: sa_sigma
param: sa_freq
param: motion_clock
param: sa_feature
param: own_colors
colors: 0C4A6E 0369A1 38BDF8 7DD3FC FEF08A FFFBEB
finish: surface
# Effect
/* One landscape of noise fills the room, so a wall runs on into the floor and the next wall without a seam. A
   material says how it is stretched, how fast it climbs (or falls) and what the noise turns into. */
struct Surface
{
    float up;    /* 0 floor .. 1 ceiling */
    float wall;  /* 1 on a wall */
    float ceil_; /* 1 on the ceiling */
};
struct Matter
{
    float light; /* how bright */
    float place; /* place on the colours, 0..1 */
    float hot;   /* the brightest bits */
};

vec3 saFlow(vec3 p, vec3 stretch, float climb, float t)
{
    vec3 q = p * stretch;
    q.y -= climb * t;
    vec3 push = vec3(vfxNoise3(q * 0.8 + 5.0), vfxNoise3(q * 0.8 + 17.0), vfxNoise3(q * 0.8 + 29.0)) - 0.5;
    return q + push * 0.9;
}
/* Bright lines where two noises meet: light on water, cracks in lava. */
float saLines(vec3 q, float t, float sharp)
{
    float a = vfxNoise3(q + vec3(0.0, 0.0, t));
    float b = vfxNoise3(q * 1.3 + vec3(7.0, t, 3.0));
    return pow(1.0 - min(abs(a - b) * 1.9, 1.0), sharp);
}
/* Sparks that ride on the flow and glint. */
float saSparks(vec3 q)
{
    vec3 cell = floor(q);
    vec3 d = q - cell - 0.5 + 0.5 * (vfxHash31(cell + 13.0) - 0.5);
    return step(0.45, vfxHash31(cell)) * exp(-dot(d, d) * 7.0);
}

/* Fire, water, slime, lava, embers, ocean, steam. */
Matter saMaterial(int style, Surface s, vec3 p, float size, float t)
{
    vec3 stretch = vec3(1.0, 0.55, 1.0);
    float climb = 0.9;
    if(style == 1) { stretch = vec3(1.0, 0.35, 1.0); climb = -0.75; }
    if(style == 2) { stretch = vec3(0.8, 0.45, 0.8); climb = -0.16; }
    if(style == 3) { stretch = vec3(0.7, 0.55, 0.7); climb = -0.13; }
    if(style == 4) { stretch = vec3(0.8, 0.60, 0.8); climb = 0.45; }
    if(style == 5) { stretch = vec3(0.8, 0.80, 0.8); climb = 0.0; }
    if(style == 6) { stretch = vec3(0.6, 0.45, 0.6); climb = 0.28; }
    vec3 q = saFlow(p * size, stretch, climb, t);
    float n = vfxFbm3(q + vec3(0.0, 0.0, 0.2 * t), 3.0);
    float body = smoothstep(0.25, 0.75, n);

    if(style == 0)
    {
        /* Tongues: the higher up, the more of the noise is burnt away. */
        float flame = smoothstep(0.0, 0.42, 1.5 * n - 0.10 - 0.75 * s.up);
        float bed = (1.0 - s.up) * (1.0 - s.up) * (0.30 + 0.70 * body);
        float light = mix(max(flame, 0.8 * bed), 0.55 * smoothstep(0.45, 0.8, n), s.ceil_);
        float heat = clamp(light * (0.15 + 1.05 * body) * (1.0 - 0.45 * s.up), 0.0, 1.0);
        return Matter(light, heat, smoothstep(0.62, 1.0, heat));
    }
    if(style == 1)
    {
        float shine = saLines(q * 1.5, 0.5 * t, 3.2);
        return Matter(0.30 + 0.45 * body + 0.6 * shine, 0.25 + 0.5 * body, shine);
    }
    if(style == 2)
    {
        /* Thick blobs with a gloss on their fat side. */
        float blob = smoothstep(0.42, 0.56, n);
        float gloss = smoothstep(0.60, 0.74, n);
        return Matter(0.16 + 0.74 * blob, 0.15 + 0.45 * blob, gloss);
    }
    if(style == 3)
    {
        float crack = saLines(q * 1.4, 0.10 * t, 4.2);
        float glow = 0.65 + 0.35 * sin(0.8 * t + 9.0 * n);
        float melt = max(crack, smoothstep(0.52, 0.80, n) * glow);
        return Matter(0.14 + 0.86 * melt, 0.05 + 0.75 * melt, smoothstep(0.75, 1.0, melt));
    }
    if(style == 4)
    {
        float spark = saSparks(p * size * vec3(2.1, 1.6, 2.1) - vec3(0.0, 1.1 * t, 0.0)) * (1.0 - 0.7 * s.up);
        float coal = (1.0 - smoothstep(0.0, 0.45, s.up)) * (0.25 + 0.75 * body) * (0.8 + 0.2 * sin(1.1 * t + 11.0 * n));
        float light = max(coal, spark);
        return Matter(light, 0.10 + 0.70 * light, max(spark, 0.5 * smoothstep(0.7, 1.0, coal)));
    }
    if(style == 5)
    {
        float swell = 0.5 + 0.5 * sin(size * (1.6 * p.x + 1.1 * p.z + 0.8 * p.y) - 1.1 * t + 2.0 * n);
        float shine = saLines(q * 1.3, 0.35 * t, 3.0);
        return Matter(0.18 + 0.42 * swell + 0.6 * shine, 0.45 - 0.35 * swell + 0.35 * shine, 0.8 * shine);
    }
    float puff = smoothstep(0.38, 0.72, n) * mix(1.0, 0.45, s.up * s.wall);
    return Matter(0.10 + 0.90 * puff, puff, 0.4 * puff * puff);
}

vec3 saColour(int style, Matter m)
{
    float x = m.place;
    vec3 c;
    if(style == 0 || style == 4)
        c = mix(vec3(0.85, 0.06, 0.0), vec3(1.0, 0.55, 0.02), smoothstep(0.1, 0.8, x));
    else if(style == 1)
        c = mix(vec3(0.0, 0.25, 0.95), vec3(0.05, 0.75, 1.0), x);
    else if(style == 2)
        c = mix(vec3(0.05, 0.45, 0.02), vec3(0.35, 1.0, 0.05), x);
    else if(style == 3)
        c = mix(vec3(0.60, 0.02, 0.0), vec3(1.0, 0.42, 0.0), x);
    else if(style == 5)
        c = mix(vec3(0.0, 0.12, 0.70), vec3(0.0, 0.80, 0.85), x);
    else
        c = mix(vec3(0.45, 0.55, 0.75), vec3(0.85, 0.90, 1.0), x);
    vec3 tip = vec3(0.85, 1.0, 1.0);
    if(style == 0 || style == 3 || style == 4) tip = vec3(1.0, 0.88, 0.45);
    if(style == 2) tip = vec3(0.80, 1.0, 0.55);
    return mix(c, tip, 0.8 * m.hot) * clamp(m.light, 0.0, 1.0);
}

/* Without a preset: how the look's own colours move. */
float saMotion(int motion, Surface s, vec3 p, float size, float t)
{
    if(motion == 5)
    {
        float n = vfxNoise3(p * size * 0.6 + 0.2 * t);
        return 0.5 + 0.5 * sin(size * (1.9 * p.x + 0.6 * p.y + 1.1 * p.z) - 1.6 * t + 2.5 * n);
    }
    vec3 stretch = vec3(0.8);
    float climb = 0.0;
    if(motion == 1) { stretch = vec3(1.0, 0.35, 1.0); climb = -0.8; }
    if(motion == 2) { stretch = vec3(2.2, 0.50, 2.2); climb = -1.6; }
    if(motion == 3) { stretch = vec3(1.4, 0.45, 1.4); climb = -0.30; }
    if(motion == 4) { stretch = vec3(1.0, 0.50, 1.0); climb = 0.9; }
    float n = vfxFbm3(saFlow(p * size, stretch, climb, t) + vec3(0.0, 0.0, 0.18 * t), 3.0);
    if(motion == 2 || motion == 3) return smoothstep(0.40, 0.72, n);
    if(motion == 4) return smoothstep(0.0, 0.8, 1.5 * n - 0.15 - 0.6 * s.up);
    if(motion == 6) return smoothstep(0.2, 0.86, n) * (0.6 + 0.4 * sin(1.6 * t));
    return smoothstep(0.22, 0.88, n);
}

/* How much of the light layer on one surface is at this distance from it. */
float saLayer(float mask, float bit, float dist, float reach, float sigma)
{
    float on = step(0.5, mod(floor(mask / bit), 2.0));
    return on * exp(-dist * dist / (sigma * sigma)) * (1.0 - smoothstep(0.7 * reach, reach, dist));
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    float mask = u_params[0];
    int style = int(u_params[1] + 0.5);
    int motion = int(u_params[2] + 0.5);
    float reach = max(0.05, u_params[3]);
    float sigma = max(0.045, u_params[4]);
    float size = clamp(8.0 * u_params[5] / max(0.45, u_params[7]), 1.2, 14.0);
    float t = u_params[6];

    float floor_ = saLayer(mask, 1.0, p01.y, reach, sigma);
    float ceil_ = saLayer(mask, 2.0, 1.0 - p01.y, reach, sigma);
    float wall = max(max(saLayer(mask, 4.0, p01.x, reach, sigma), saLayer(mask, 8.0, 1.0 - p01.x, reach, sigma)),
                     max(saLayer(mask, 16.0, p01.z, reach, sigma), saLayer(mask, 32.0, 1.0 - p01.z, reach, sigma)));
    float layer = max(max(floor_, ceil_), wall);
    if(layer < 0.004)
    {
        out_color = vec4(0.0);
        return;
    }

    float sum = max(floor_ + ceil_ + wall, 1e-4);
    Surface s = Surface(clamp(p01.y, 0.0, 1.0), wall / sum, ceil_ / sum);
    if(style > 0)
    {
        /* A preset has its own colours; with Custom or Rainbow it moves the same way in yours. */
        int which = min(style, 7) - 1;
        Matter m = saMaterial(which, s, p01, size, t);
        if(u_params[8] < 0.5)
            out_color = vec4(saColour(which, m) * layer, 1.0);
        else
            out_color = vec4(layer * clamp(m.light, 0.0, 1.0), smoothstep(0.05, 0.75, m.place), m.hot, 1.0);
        return;
    }
    float m = saMotion(motion, s, p01, size, t);
    out_color = vec4(layer * mix(0.15, 1.0, m), m, smoothstep(0.7, 1.0, m), 1.0);
}
