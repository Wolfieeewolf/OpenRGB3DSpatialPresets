# Name
name: Bubbles
class: Bubbles
category: Volume
description: Soap bubbles that drift through the room, shimmer in oil colours and pop into a fine spray, or the bottom of the sea with streams of bubbles rising round you
resolution: 48
speed: 40
particles: 3072
global: speed brightness frequency detail size fps color surface bands count
pattern_label: Mode:
pattern_key: bubble_mode
pattern: Soap bubbles | Big shimmering bubbles that wander up and pop.
pattern: Underwater | Streams of bubbles rise from your lights, rippling light plays on the walls.
slider: bubble_thickness 0 100 45 unit pct | Film thickness: | How thick the skin of the bubbles is (0 = no big bubbles)
slider: rise_speed 10 400 100 unit | Rise speed: | How fast the bubbles climb
slider: spawn_interval 20 250 95 unit | Spawn interval: | Time between one bubble and the next
slider: max_radius 30 350 80 unit | Bubble size: | How big they get
slider: horizontal_fill 50 180 140 unit pct | Horizontal fill: | How far they spread across the room
slider: aim 0 100 50 unit pct | Near your lights: | How many of them pass by your lights (0 = all over the room)
slider: gloss 0 100 62 unit pct | Gloss: | How bright the shine and the oil colours are
slider: film 0 100 12 unit pct | Film fill: | How much the inside of a bubble glows (0 = hollow)
slider: wobble 0 100 40 unit pct | Wobble: | How much they jiggle (0 = perfectly round)
slider: spray 0 100 50 unit pct | Spray: | Droplets when a bubble pops, small bubbles under water
slider: room_light 0 100 55 unit pct | Room light: | How strongly bubbles and water light your walls and things
param: motion_clock
param: gcount 6 48
param: size_star
param: ndetail
param: freq_n
param: pattern
param: unit bubble_thickness
param: unit rise_speed
param: unit spawn_interval
param: unit max_radius
param: unit horizontal_fill
param: unit aim
param: unit gloss
param: unit film
param: unit wobble
param: unit spray
param: unit room_light
colors: 0B4FA8 12B8E0 6CF0C0 B07CFF FF7AD0
finish: light

# Effect
/* Places are 0..1 of the box; sizes and ways are measured in true proportions (p01 * u_shape.xyz). */
struct Bubble
{
    vec3  at;     /* true proportions */
    float radius;
    float life;   /* 0 not there */
    float pop;    /* 0 whole, 1 gone */
    float seed;
    vec3  form;
};

float buRand(float i, float salt) { return vfxHash21(vec2(i, salt)); }
bool buSea() { return u_params[5] > 0.5; }
float buTime() { return u_params[0] * mix(1.3, 2.6, clamp(u_params[4], 0.0, 1.0)); }
int buCount() { return int(min(clamp(u_params[1], 6.0, 48.0) * (buSea() ? 0.9 : 1.9), 48.0) + 0.5); }

/* The way up: somewhere in the room, or past one of the lights. */
vec2 buLane(float key, float near01)
{
    if(u_light_count > 0 && buRand(key, 9.0) < near01)
        return vfxLightPlace(buRand(key, 5.0)).xz + (vec2(buRand(key, 6.0), buRand(key, 7.0)) - 0.5) * 0.10;
    return 0.5 + (vec2(buRand(key, 6.0), buRand(key, 7.0)) - 0.5) * min(clamp(u_params[10], 0.5, 1.8) / 1.6, 1.05);
}

Bubble buBubble(int i)
{
    float t = buTime();
    bool sea = buSea();
    float n = float(i) + 1.0;
    float wobble = clamp(u_params[14], 0.0, 1.0);
    float rest = 0.15 + 0.35 * clamp(u_params[8], 0.2, 2.5);
    float life = mix(5.0, 8.5, buRand(n, 1.0)) * (sea ? 0.7 : 1.0) / clamp(u_params[7], 0.1, 4.0);
    float clock = t / (life * (1.0 + rest)) + buRand(n, 2.0);
    float key = n + 61.0 * mod(floor(clock), 97.0);
    float u = fract(clock) * (1.0 + rest);
    Bubble b = Bubble(vec3(0.0), 0.0, 0.0, 0.0, buRand(key, 3.0), vec3(1.0));
    if(u >= 1.0) return b;

    float whole = max(u_shape.x, max(u_shape.y, u_shape.z));
    float size = 0.125 * whole * sqrt(clamp(u_params[9], 0.3, 3.5) / 0.8) * sqrt(clamp(u_params[2], 0.35, 2.5));
    b.radius = size * mix(0.45, 1.15, buRand(key, 4.0)) * mix(0.35, 1.0, smoothstep(0.0, 0.25, u));
    if(sea) b.radius *= 0.70;
    /* A soap bubble bursts on its way or under the ceiling, one in water runs out at the top. */
    float top = sea ? 1.05 : mix(0.60, 0.96, buRand(key, 8.0));
    vec2 lane = buLane(key, clamp(u_params[11], 0.0, 1.0));
    float up = mix(u, u * u, 0.25);
    vec3 at = vec3(lane.x, -0.06 + (top + 0.06) * up, lane.y);
    float sway = sea ? 0.024 : 0.055;
    at.x += sway * (sin(t * 0.8 + n * 2.1) + 0.5 * sin(t * 1.7 + n));
    at.z += sway * (cos(t * 0.7 + n * 1.3) + 0.5 * cos(t * 1.5 + n * 1.9));
    b.at = at * u_shape.xyz;
    b.pop = smoothstep(0.93, 1.0, u);
    b.life = smoothstep(0.0, 0.08, u);

    /* It jiggles most just after it let go, and keeps its volume. In water it is flatter. */
    float shake = wobble * 0.22 * (0.5 + 0.5 * exp(-4.0 * u)) * sin(t * 2.6 + n * 2.7);
    float squash = sea ? 0.22 * wobble : 0.0;
    b.form = vec3(1.0 + shake + squash, 1.0 - shake - squash, 1.0 + 0.6 * shake + squash);
    return b;
}

/* Droplets of a burst bubble; in water strings of small bubbles. */
void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float t = buTime();
    float n = float(i);
    float many = clamp(u_params[15], 0.0, 1.0);
    if(many < 0.01 || buRand(n, 30.0) > many * 1.3) return;
    float size = sqrt(clamp(u_params[2], 0.35, 2.5));

    if(!buSea())
    {
        int count = buCount();
        if(i >= count * 64) return;
        float cell = n * 1.7;
        Bubble home = buBubble(i % count);
        if(home.life <= 0.0 || home.pop <= 0.0) return;
        float y = 1.0 - 2.0 * buRand(cell, 31.0);
        float turn = 6.2831853 * buRand(cell, 32.0);
        vec3 way = vec3(cos(turn) * sqrt(max(1.0 - y * y, 0.0)), y, sin(turn) * sqrt(max(1.0 - y * y, 0.0)));
        float s = home.pop;
        vec3 at = home.at + way * home.radius * (1.0 + 1.1 * s * mix(0.4, 1.0, buRand(cell, 33.0))) - vec3(0.0, 0.10 * s * s, 0.0);
        a = vec4(at / u_shape.xyz, 0.018 * size);
        b = vec4(1.1 * smoothstep(0.0, 0.25, s) * (1.0 - s), vfxLoop01(home.seed * 2.0 + 0.4 * y), 0.35, 0.0);
        return;
    }

    /* Each string comes out of one place for a while. */
    float strings = floor(clamp(u_params[1], 6.0, 48.0) * 0.5);
    float line = mod(n, strings);
    float life = mix(2.6, 4.2, buRand(n, 1.0)) / clamp(u_params[7], 0.1, 4.0);
    float clock = t / life + buRand(n, 2.0);
    float u = fract(clock);
    float born = t - u * life;
    /* They come in puffs. */
    float puff = smoothstep(0.35, 0.65, vfxNoise3(vec3(line * 7.3, born * 0.7, 2.0)));
    if(puff <= 0.0) return;
    vec2 lane = buLane(line * 3.0 + 100.0 + floor(born * 0.08 + line * 0.37), clamp(u_params[11], 0.0, 1.0));
    float spread = 0.012 + 0.055 * u;
    float turn = 6.2831853 * buRand(n, 34.0) + t * mix(1.0, 3.0, buRand(n, 35.0));
    float wob = clamp(u_params[14], 0.0, 1.0);
    vec3 at = vec3(lane.x, -0.02 + 1.04 * u, lane.y) * u_shape.xyz;
    at += vec3(cos(turn), 0.0, sin(turn)) * spread * (0.6 + 0.9 * wob);
    at += (vec3(vfxNoise3(vec3(u * 3.0 - t * 0.4, line, 1.0)), 0.5, vfxNoise3(vec3(u * 3.0 - t * 0.4, line, 8.0))) - 0.5) * 0.16;
    a = vec4(at / u_shape.xyz, mix(0.015, 0.030, u * buRand(n, 36.0)) * size);
    b = vec4(1.0 * puff * smoothstep(0.0, 0.06, u) * smoothstep(1.0, 0.92, u), 0.62 + 0.38 * buRand(n, 37.0), 0.30, 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    bool sea = buSea();
    float t = buTime();
    float fine = clamp(u_params[3], 0.0, 1.0);
    float skin = clamp(u_params[6], 0.0, 1.0);
    float gloss = clamp(u_params[12], 0.0, 1.0);
    float mist = clamp(u_params[13], 0.0, 1.0);
    float lit = clamp(u_params[16], 0.0, 1.0);
    vec3 q = p01 * u_shape.xyz;
    vec3 eye = 0.5 * u_shape.xyz;
    vec3 out_way = q - eye;
    float far_off = max(length(out_way), 1e-3);
    out_way /= far_off;

    vec3 to_wall = min(p01, 1.0 - p01) * u_shape.xyz;
    float wall = exp(-min(to_wall.x, min(to_wall.y, to_wall.z)) * 9.0);
    wall = max(wall, vfxLightsNear(p01));
    vec3 off_middle = abs(p01 - 0.5);
    float edge = wall * smoothstep(0.36, 0.48, max(off_middle.x, max(off_middle.y, off_middle.z)));

    /* Thin, but never so thin that it falls between two lights. */
    float wide = max(mix(0.010, 0.050, skin) * mix(1.25, 0.80, fine), 0.35 * min(u_light_gap, 0.12)) * smoothstep(0.0, 0.05, skin);
    const vec3 kLamp = vec3(0.3675, 0.8925, 0.2625);
    vec3 sum = vec3(0.0);
    float white = 0.0;
    int count = skin > 0.004 ? buCount() : 0;
    KEEP_LOOP for(int i = 0; i < count; ++i)
    {
        Bubble b = buBubble(i);
        if(b.life <= 0.0) continue;
        vec3 off = (q - b.at) / b.form;
        float dist = length(off);
        vec3 normal = off / max(dist, 1e-4);
        float open = b.radius * (1.0 + 0.15 * b.pop);
        /* It breaks open from a hole that runs down over it. */
        float whole = smoothstep(b.pop * 2.6 - 1.3, b.pop * 2.6 - 0.9, -normal.y + 0.25 * vfxNoise3(normal * 4.0 + b.seed * 9.0));
        whole = b.pop > 0.0 ? whole * (1.0 - b.pop) : 1.0;

        float skin_d = (dist - open) / wide;
        float film = exp(-skin_d * skin_d) * whole;
        float inside = mist * 0.45 * smoothstep(open, open * 0.4, dist) * (1.0 - b.pop);
        /* Its light falls on what is near. */
        float gap = max(dist - open, 0.0) / (0.9 * open);
        float near = 0.26 * lit * wall * (1.0 - b.pop) / (1.0 + 1.6 * gap * gap);

        /* From the middle of the room you see it in front of the lights behind it: a ring with a shine on it. */
        float ahead = dot(b.at - eye, out_way);
        vec3 side = b.at - eye - out_way * ahead;
        float seen_d = length(side);
        float in_front = smoothstep(0.6 * open, 1.4 * open, ahead) * smoothstep(far_off + open, far_off, ahead);
        float ring_d = (seen_d - 0.92 * open) / (1.7 * wide);
        float ring = (exp(-ring_d * ring_d) + 0.10 * smoothstep(open, 0.0, seen_d)) * in_front * edge * lit * (1.0 - b.pop);

        /* Oil colours: bands that run down the skin and swirl. */
        vec3 turn_n = ring > film && seen_d > 1e-4 ? -side / seen_d : normal;
        float oil = 0.45 * turn_n.y + 0.55 * vfxNoise3(turn_n * mix(1.4, 3.2, fine) + vec3(b.seed * 9.0, -t * 0.35, t * 0.22));
        float tone = vfxLoop01(b.seed * 2.0 + 0.10 * t + oil * (0.35 + 1.1 * gloss));
        float lamp = pow(max(dot(turn_n, kLamp), 0.0), 8.0) + 0.45 * pow(max(-dot(turn_n, kLamp), 0.0), 10.0);
        float shell = 0.85 * film + 1.10 * ring;
        float v = (shell * (0.65 + 0.35 * oil + 1.3 * gloss * lamp) + inside + near) * b.life;
        vfxAddLight(sum, v, tone);
        white = max(white, shell * lamp * gloss * b.life);
    }

    vec3 dots = particlesAt(p01);
    vec3 far = particlesLight(p01);
    float own = 2.6 * dots.x;
    float glow = 5.0 * far.x;
    glow = 0.35 * glow / (0.6 + glow) * lit * wall;
    float big = 1.25 * sum.x;
    float light = big + own + glow;
    float tone = (big * vfxLightHue(sum) + own * dots.y + glow * far.y) / max(light, 1e-4);

    if(sea)
    {
        /* Light that falls through waves: bright lines that wander, strongest near the top. */
        vec3 net = vec3(q.x + 0.25 * q.y, q.z - 0.2 * q.y, t * 0.15) * mix(4.0, 8.0, fine);
        net.xy += 0.8 * (vec2(vfxNoise3(net * 0.6 + 3.0), vfxNoise3(net * 0.6 + 17.0)) - 0.5);
        float lines = 1.0 - abs(2.0 * vfxNoise3(net) - 1.0);
        float lines2 = 1.0 - abs(2.0 * vfxNoise3(net * 1.7 + 31.0) - 1.0);
        float ripple = pow(clamp(0.6 * lines + 0.5 * lines2, 0.0, 1.0), 5.0);
        float swell = vfxNoise3(vec3(q.xz * 1.5, t * 0.25));
        float water = (0.05 + 0.13 * swell + 1.0 * ripple * mix(0.35, 1.0, p01.y)) * lit * mix(0.07, 1.0, wall);
        float drift = vfxNoise3(vec3(q * 1.1 + 40.0) + vec3(0.0, 0.0, t * 0.10));
        float sea_tone = max(0.14 * p01.y + 0.26 * swell * swell + 0.20 * ripple - 0.06, 0.0) + 0.55 * smoothstep(0.52, 0.80, drift);
        tone = (light * tone + water * sea_tone) / max(light + water, 1e-4);
        light += water;
    }
    out_color = vec4(pow(1.0 - exp(-1.5 * light), 1.1), clamp(tone, 0.0, 1.0), clamp(0.65 * white + dots.z * clamp(own, 0.0, 1.0) * 0.5, 0.0, 0.8), 1.0);
}
