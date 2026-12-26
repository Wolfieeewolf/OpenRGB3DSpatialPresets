# Name
name: Surface Ambient
class: SurfaceAmbient
category: Volume
description: The room itself turns into fire, lava, water, rain, a sea, slime or steam - your walls, floor and ceiling, and the things on your desk
global: speed brightness frequency detail size fps color surface bands thickness
resolution: 48
speed: 40
particles: 3072
sample: room
combo: style 1 | Material:
option: Soft glow | Calm clouds of light in your own colours. Pick them under Colors.
option: Fire | Flames climb the walls from a glowing floor and throw sparks.
option: Water | Water runs down the walls, with light dancing on it.
option: Slime | Thick shiny blobs that slide down and drip.
option: Lava | Dark crust with glowing cracks that breathe, and spits of fire.
option: Embers | Glowing coals on the floor and sparks that rise.
option: Ocean | You stand in the sea. The water rises and falls, and light dances above it.
option: Steam | Soft puffs that rise and thin out.
option: Rain | Rain streams down the walls and makes rings on the floor.
slider: sparks 0 100 50 unit pct @style:1,4,5,6,8 | Sparks and spray: | How many sparks, drops or splashes fly about
slider: aim 0 100 60 unit pct | Near your lights: | How strongly it covers the things on your desk too (0 = only walls, floor and ceiling)
slider: room_light 0 100 50 unit pct | Room light: | How strongly it lights the rest of your walls and things
param: motion_clock
param: combo style
param: surface_mask
param: own_colors
param: size_star
param: freq_n
param: ndetail
param: gthickness
param: unit sparks
param: unit aim
param: unit room_light
colors: 3B2FC9 0B7BE6 1FD1C1 F2A03D FF5C8A
finish: surface

# Effect
/* One landscape of noise fills the room in true proportions, so a wall runs on into the floor and the next wall
   without a seam. A material says how it is stretched, which way it flows and what the noise turns into. */
struct Matter
{
    float light; /* how bright */
    float place; /* place on the colours, 0..1 */
    float hot;   /* the brightest bits */
};

int saStyle() { return int(clamp(u_params[1], 0.0, 8.0) + 0.5); }
float saTime() { return u_params[0] * mix(1.0, 2.0, clamp(u_params[5], 0.0, 1.0)); }
float saRand(float i, float k, float salt) { return vfxHash31(vec3(i, mod(k, 311.0), salt)); }

/* Where a spark starts: at the foot of a wall, or by one of your lights. x = along the walls. */
vec3 saFoot(float n, float k)
{
    float r = 4.0 * saRand(n, k, 2.0);
    float s = fract(r);
    vec3 foot = r < 1.0 ? vec3(s, 0.0, 0.03) : (r < 2.0 ? vec3(0.97, 0.0, s) : (r < 3.0 ? vec3(s, 0.0, 0.97) : vec3(0.03, 0.0, s)));
    if(u_light_count > 0 && saRand(n, k, 3.0) < 0.6 * clamp(u_params[9], 0.0, 1.0))
        foot = vfxLightPlace(saRand(n, k, 4.0)) - vec3(0.0, 0.25 * saRand(n, k, 5.0), 0.0);
    return foot;
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    int style = saStyle();
    float n = float(i);
    bool fire = style == 1 || style == 5;
    if(!(fire || style == 4 || style == 6 || style == 8)) return;
    float many = clamp(u_params[8], 0.0, 1.0) * (style == 1 ? 0.55 : (style == 4 ? 0.30 : 0.8));
    if(saRand(n, 0.0, 1.0) > many) return;
    float life = mix(1.4, 3.6, saRand(n, 0.0, 6.0)) * (fire ? 1.0 : 0.45);
    float clock = saTime() * 1.3 / life + saRand(n, 0.0, 7.0) + 5.0;
    float k = floor(clock);
    float u = clock - k;
    vec3 fly = vec3(saRand(n, k, 8.0), saRand(n, k, 9.0), saRand(n, k, 10.0));
    vec3 at = saFoot(n, k) * u_shape.xyz;
    float size;
    if(fire)
    {
        /* Up with the hot air, winding a little. */
        float up = u * mix(0.35, 1.05, fly.x) * u_shape.y;
        at += vec3(0.05 * sin(7.0 * u + 40.0 * fly.y), up, 0.05 * cos(6.0 * u + 40.0 * fly.z));
        size = 0.016;
    }
    else
    {
        /* Thrown up, then it falls: spits of lava, spray, splashes. */
        at.y = max(at.y, style == 6 ? 0.40 * u_shape.y : 0.0);
        at += vec3(0.35 * (fly.x - 0.5) * u, (0.35 + 0.35 * fly.y) * u - 0.62 * u * u, 0.35 * (fly.z - 0.5) * u) * (style == 8 ? 0.7 : 1.0);
        size = style == 4 ? 0.020 : 0.014;
    }
    vec3 place = at / u_shape.xyz;
    if(any(lessThan(place, vec3(-0.03))) || any(greaterThan(place, vec3(1.03)))) return;
    float fade = smoothstep(0.0, 0.10, u) * (1.0 - u);
    a = vec4(clamp(place, 0.0, 1.0), size);
    b = vec4(1.3 * fade * mix(0.5, 1.0, fly.z), 0.55 + 0.45 * fly.y, 0.5 * (1.0 - u), 0.0);
}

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

/* Drops that run down in lanes round the room, each with a tail above it. */
float saDrops(vec3 p01, float t, float wide, float salt)
{
    float off;
    float round_ = 2.0 * (u_shape.x + u_shape.z);
    float lanes = max(floor(round_ / wide), 4.0);
    float s = vfxAlongWalls(p01, off) / round_ * lanes;
    float lane = mod(floor(s), lanes);
    float side = abs(fract(s) - 0.5) * 2.0;
    float pace = mix(0.55, 0.95, saRand(lane, 1.0, salt));
    float y = p01.y * u_shape.y * 1.1 + pace * t + 9.0 * saRand(lane, 2.0, salt);
    float drop = floor(y);
    float up = y - drop;
    float on = step(saRand(lane, drop, salt + 3.0), 0.75);
    return on * smoothstep(0.0, 0.07, up) * exp(-3.4 * up) * smoothstep(1.0, 0.8, up) * (1.0 - side * side * 0.8) * 1.4;
}
/* Rings that open where drops land. */
float saRings(vec2 p, float t, float cell, float gap)
{
    float sum = 0.0;
    KEEP_LOOP for(int i = 0; i < 2; ++i)
    {
        vec2 q = p / cell + 7.3 * float(i);
        vec2 at = floor(q);
        float who = vfxHash21(at + 31.0 * float(i));
        float clock = 0.8 * t * mix(0.7, 1.2, who) + 5.0 * who;
        float k = floor(clock);
        float u = clock - k;
        vec2 mid = 0.5 + 0.3 * (vec2(saRand(who * 97.0, k, 1.0), saRand(who * 97.0, k, 2.0)) - 0.5);
        float dist = length(q - at - mid);
        float wide = max(0.11, 0.6 * gap / cell);
        sum += exp(-pow((dist - 0.42 * u) / wide, 2.0)) * (1.0 - u) * smoothstep(0.0, 0.15, u) * smoothstep(0.55, 0.42, dist);
    }
    return sum;
}

Matter saMaterial(int style, vec3 p01, vec3 p, float up, float top, float flat_, float size, float gap, float t)
{
    vec3 stretch = vec3(1.0, 0.55, 1.0);
    float climb = 1.0;
    if(style == 0) { stretch = vec3(0.55); climb = 0.0; }
    if(style == 2) { stretch = vec3(1.0, 0.35, 1.0); climb = -0.85; }
    if(style == 3) { stretch = vec3(0.8, 0.45, 0.8); climb = -0.20; }
    if(style == 4) { stretch = vec3(0.7, 0.60, 0.7); climb = -0.14; }
    if(style == 5) { stretch = vec3(0.8, 0.60, 0.8); climb = 0.45; }
    if(style == 6) { stretch = vec3(0.8, 0.80, 0.8); climb = 0.0; }
    if(style == 7) { stretch = vec3(0.6, 0.45, 0.6); climb = 0.36; }
    vec3 q = saFlow(p * size, stretch, climb, t);
    float n = vfxFbm3(q + vec3(0.0, 0.0, 0.2 * t), 3.0);
    float body = smoothstep(0.25, 0.75, n);

    if(style == 0)
    {
        float m = smoothstep(0.24, 0.80, n);
        float other = vfxNoise3(p * size * 0.45 + vec3(0.13 * t, 4.0, -0.10 * t));
        return Matter(0.25 + 0.75 * m, clamp(0.5 + 1.8 * (other - 0.5) + 0.3 * (m - 0.5), 0.0, 1.0), 0.0);
    }
    if(style == 1)
    {
        /* Tongues: the higher up, the more of the noise is burnt away. A finer layer licks over the first. */
        float lick = vfxNoise3(q * 2.1 + vec3(3.0, -1.2 * t, 0.0));
        float flame = smoothstep(0.0, 0.42, 1.35 * n + 0.35 * lick - 0.20 - 0.70 * up);
        float bed = (1.0 - up) * (1.0 - up) * (0.40 + 0.60 * body);
        float smoke = 0.40 * smoothstep(0.40, 0.75, n) + 0.08;
        float light = mix(max(max(flame, 0.85 * bed), 0.09 + 0.10 * body), smoke, top);
        float heat = clamp(light * (0.20 + 1.05 * body) * (1.0 - 0.40 * up), 0.0, 1.0);
        return Matter(light, heat, smoothstep(0.62, 1.0, heat));
    }
    if(style == 2)
    {
        float shine = saLines(q * 1.5, 0.5 * t, 3.2);
        float run = saDrops(p01, 0.8 * t, max(0.14, 1.6 * gap), 60.0) * (1.0 - flat_);
        return Matter(0.24 + 0.40 * body + 0.65 * shine + 0.45 * run, 0.15 + 0.70 * body, max(shine, 0.7 * run));
    }
    if(style == 3)
    {
        /* Thick blobs, a gloss on their fat side, and the light coming through where they are thin. */
        float blob = smoothstep(0.40, 0.55, n);
        float gloss = smoothstep(0.62, 0.74, n);
        float rim = smoothstep(0.40, 0.47, n) * smoothstep(0.58, 0.49, n);
        return Matter(0.14 + 0.66 * blob + 0.25 * rim, 0.10 + 0.45 * blob + 0.45 * rim, gloss);
    }
    if(style == 4)
    {
        float crack = saLines(q * 1.3, 0.12 * t, 4.0);
        float breathe = 0.70 + 0.30 * sin(0.9 * t + 8.0 * n);
        float melt = max(crack, smoothstep(0.44, 0.68, n) * breathe);
        return Matter(0.24 + 1.10 * melt, 0.08 + 0.85 * melt, smoothstep(0.75, 1.0, melt));
    }
    if(style == 5)
    {
        float coal = 1.25 * (1.0 - smoothstep(0.15, 0.95, up)) * (0.20 + 0.80 * body) * (0.78 + 0.22 * sin(1.3 * t + 12.0 * n));
        float air = 0.16 + 0.34 * body * (1.0 - 0.5 * up);
        float light = max(coal, air);
        return Matter(light, 0.10 + 0.85 * light, 0.6 * smoothstep(0.65, 1.0, coal));
    }
    if(style == 6)
    {
        /* The water line goes up and down; foam rides on it, light dances below and on the ceiling. */
        float swell = 0.10 * sin(2.3 * p.x + 1.4 * p.z - 0.9 * t) + 0.06 * sin(3.1 * p.z - 1.9 * p.x + 0.7 * t);
        float level = 0.46 + 0.10 * sin(0.45 * t) + swell;
        float under = smoothstep(0.05, -0.05, up - level);
        float shine = saLines(q * 1.3, 0.35 * t, 2.8);
        float line = exp(-pow((up - level) / max(0.045, 0.7 * gap / u_shape.y), 2.0));
        float light = mix(0.10 + 0.42 * shine, 0.26 + 0.22 * body + 0.62 * shine, under) + 0.60 * line;
        return Matter(light, mix(0.55 + 0.45 * shine, 0.05 + 0.60 * body + 0.3 * shine, under), max(0.75 * shine * under, 0.8 * line));
    }
    if(style == 7)
    {
        float puff = smoothstep(0.36, 0.70, n) * mix(1.0, 0.55, up * (1.0 - top));
        return Matter(0.12 + 0.88 * puff, clamp(1.3 * n - 0.10, 0.0, 1.0), 0.4 * puff * puff);
    }
    float run = max(saDrops(p01, 1.6 * t, max(0.09, 1.2 * gap), 70.0), 0.8 * saDrops(p01, 1.1 * t, max(0.15, 1.9 * gap), 80.0)) * (1.0 - flat_);
    float rings = saRings(p.xz, t, max(0.20, 3.0 * gap), gap) * flat_;
    float wet = 0.10 + 0.16 * body;
    return Matter(1.3 * wet + 1.05 * run + 0.90 * rings, clamp(0.10 + 0.45 * body + 0.6 * max(run, rings), 0.0, 1.0), 0.7 * max(run, rings));
}

vec3 saColour(int style, Matter m)
{
    float x = m.place;
    vec3 c = mix(vec3(0.45, 0.55, 0.75), vec3(0.85, 0.90, 1.0), x);                                              /* steam */
    if(style == 1 || style == 5) c = mix(vec3(0.85, 0.06, 0.0), vec3(1.0, 0.55, 0.02), smoothstep(0.1, 0.8, x)); /* fire */
    if(style == 2) c = mix(vec3(0.0, 0.25, 0.95), vec3(0.05, 0.75, 1.0), x);
    if(style == 3) c = mix(vec3(0.05, 0.45, 0.02), vec3(0.45, 1.0, 0.05), x);
    if(style == 4) c = mix(vec3(0.60, 0.02, 0.0), vec3(1.0, 0.42, 0.0), x);
    if(style == 6) c = mix(vec3(0.0, 0.12, 0.70), vec3(0.0, 0.80, 0.85), x);
    if(style == 8) c = mix(vec3(0.04, 0.12, 0.60), vec3(0.35, 0.70, 1.0), x);
    vec3 tip = vec3(0.85, 1.0, 1.0);
    if(style == 1 || style == 4 || style == 5) tip = vec3(1.0, 0.88, 0.45);
    if(style == 3) tip = vec3(0.80, 1.0, 0.55);
    return mix(c, tip, 0.8 * m.hot) * clamp(m.light, 0.0, 1.0);
}

/* How much of the layer on one surface is at this distance from it. */
float saLayer(float bit, float dist, float deep)
{
    return step(0.5, mod(floor(u_params[2] / bit), 2.0)) * exp(-dist * dist / (deep * deep));
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int style = saStyle();
    float t = saTime() * 1.3;
    float aim = clamp(u_params[9], 0.0, 1.0);
    float lit = clamp(u_params[10], 0.0, 1.0);
    float gap = min(u_light_gap, 0.12);
    float deep = max(mix(0.05, 0.32, clamp(u_params[7], 0.0, 1.0)), 0.6 * gap);
    float size = mix(3.0, 6.0, clamp(u_params[6], 0.0, 1.0)) / clamp(u_params[4], 0.35, 2.5);

    vec3 lo = p01 * u_shape.xyz;
    vec3 hi = (1.0 - p01) * u_shape.xyz;
    float floor_ = saLayer(1.0, lo.y, deep);
    float ceil_ = saLayer(2.0, hi.y, deep);
    float wall = max(max(saLayer(4.0, lo.x, deep), saLayer(8.0, hi.x, deep)), max(saLayer(16.0, lo.z, deep), saLayer(32.0, hi.z, deep)));
    float shell = max(max(floor_, ceil_), wall);
    /* Things that stand in the room: covered like a wall, and what climbs a wall runs away from you over them. */
    float near = vfxLightsNear(p01);
    float thing = near * aim * (1.0 - shell);
    float layer = max(shell, near * aim);
    if(layer < 0.004)
    {
        out_color = vec4(0.0);
        return;
    }
    vec3 p = (p01 - 0.5) * u_shape.xyz;
    p.y += thing * 0.8 * (0.5 - p01.z) * u_shape.z;
    float sum = max(floor_ + ceil_ + wall, 1e-4);
    float top = ceil_ / sum * (1.0 - thing);
    float flat_ = clamp((floor_ + ceil_) / sum * (1.0 - thing) + thing, 0.0, 1.0);
    float up = clamp(p01.y, 0.0, 1.0);
    if(u_light_count > 0) up = mix(up, clamp((p01.y - u_lights_low.y) / max(u_lights_high.y - u_lights_low.y, 0.35), 0.0, 1.0), 0.8 * aim);

    Matter m = saMaterial(style, p01, p, up, top, flat_, size, gap, t);
    vec3 dots = particlesAt(p01);
    vec3 far = particlesLight(p01);
    float extra = 1.3 * dots.x + 0.55 * lit * far.x;
    float all = m.light + extra;
    m.place = (m.light * m.place + extra * clamp(max(dots.y, far.y), 0.0, 1.0)) / max(all, 1e-4);
    m.hot = clamp(max(m.hot, 1.5 * dots.x * dots.z), 0.0, 1.0);
    /* The dark parts still catch some of the light around them. */
    m.light = 1.0 - exp(-1.55 * (all + 0.12 * lit));
    if(style > 0 && u_params[3] < 0.5)
        out_color = vec4(saColour(style, m) * layer, 1.0); /* the material's own colours */
    else
    {
        /* Your colours or a rainbow: all of them, in slow patches as well as from dark to bright. */
        float patch_ = vfxNoise3(p * 1.5 + vec3(0.07 * t, 6.0, -0.05 * t));
        float place = style == 0 ? m.place : 0.5 + 1.1 * (m.place - 0.42) + 1.9 * (patch_ - 0.5);
        out_color = vec4(layer * m.light, clamp(place, 0.0, 1.0), 0.6 * m.hot, 1.0);
    }
}
