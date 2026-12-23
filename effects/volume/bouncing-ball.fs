# Name
name: Bouncing Ball
class: BouncingBall
category: Volume
description: Glowing balls that bounce round the room, flatten on the walls and light the floor where they land
resolution: 48
global: speed brightness frequency detail size scale fps color surface position strip bands count
slider: ball_size 0 140 72 unit pct | Ball size: | Sphere radius (scales with Size). 0 = off.
slider: softness 0 160 88 unit pct | Softness: | Core / rim glow width (0 = sharpest)
slider: trail 0 100 40 unit pct | Trail: | Motion streak behind each ball (0 = off)
slider: squash 0 100 55 unit pct | Squash: | Flatten against walls on impact (0 = off)
slider: gravity 0 100 48 unit pct | Gravity: | Arc of a real bounce (0 = straight lines, like billiards)
param: ball_sim
param: gcount 2 32
param: size
param: unit ball_size
param: unit softness
param: unit trail
param: unit squash
param: unit gravity
param: hue_scroll_s
param: hue_density
param: ndetail
colors: 7C2D12 C2410C EA580C FBBF24 FEF3C7 FFFBEB
finish: hex

# Effect
/* particleMain works out each ball once a frame.
   a = place, squash x     b = speed, squash y     c = colour, squash z, floor ring: size, strength
   d = reach squared */
float bbRand(float i, float salt) { return vfxHash21(vec2(i, salt)); }

/* There and back between lo and hi. Gives the place and which way it goes. */
vec2 bbBounce(float from01, float speed, float t, float lo, float hi)
{
    float range = max(hi - lo, 1e-4);
    float m = mod(from01 * range + speed * t, 2.0 * range);
    return m <= range ? vec2(lo + m, speed) : vec2(hi - (m - range), -speed);
}

float bbRadius()
{
    float size01 = clamp(u_params[3], 0.0, 1.6);
    return clamp((0.028 + 0.14 * size01) * (0.55 + 0.55 * max(u_params[2], 0.35)), 0.022, 0.30);
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float count = floor(clamp(u_params[1], 2.0, 32.0) + 0.5);
    if(float(i) >= count || u_params[3] < 0.01) return;
    float squash = clamp(u_params[6], 0.0, 1.0);
    float gravity = clamp(u_params[7], 0.0, 1.0);
    float trail = clamp(u_params[5], 0.0, 1.0);
    float soft01 = clamp(u_params[4], 0.0, 1.8) / 1.6;
    float n = float(i) + 1.0;
    float t = u_params[0] + bbRand(n, 47.0) * 30.0;
    float radius = bbRadius();
    float lo = radius;
    float hi = 1.0 - radius;

    /* Sideways: never so slow that a ball seems stuck. */
    float vx = (bbRand(n, 1.0) < 0.5 ? -1.0 : 1.0) * mix(0.16, 0.46, bbRand(n, 2.0)) * mix(1.0, 0.72, gravity);
    float vz = (bbRand(n, 3.0) < 0.5 ? -1.0 : 1.0) * mix(0.16, 0.46, bbRand(n, 4.0)) * mix(1.0, 0.72, gravity);
    vec2 x = bbBounce(bbRand(n, 5.0) * 2.0, vx, t, lo, hi);
    vec2 z = bbBounce(bbRand(n, 6.0) * 2.0, vz, t, lo, hi);

    /* Up and down: straight like a billiard ball, or the arc of a real bounce, or in between. */
    float height = mix(0.55, 1.0, bbRand(n, 7.0)) * (hi - lo);
    float hop = 0.38 / sqrt(height);
    float beat = t * hop + bbRand(n, 8.0);
    float u = fract(beat);
    float straight = 1.0 - abs(2.0 * u - 1.0);
    float arc = 4.0 * u * (1.0 - u);
    float y = lo + height * mix(straight, arc, gravity);
    float vy = height * hop * mix(u < 0.5 ? 2.0 : -2.0, 4.0 - 8.0 * u, gravity);

    /* Flat against the wall it touches, and wider the other ways. */
    vec3 at = vec3(x.x, y, z.x);
    vec3 near_wall = 1.0 - smoothstep(vec3(0.0), vec3(radius * 1.1), min(at - lo, vec3(hi) - at));
    if(height < hi - lo - 0.01) near_wall.y = 1.0 - smoothstep(0.0, radius * 1.1, y - lo);
    vec3 flat3 = near_wall * squash * 0.42;
    vec3 form = 1.0 - flat3 + 0.5 * (flat3.yzx + flat3.zxy);

    /* The floor lights up where it lands, and the ring runs out. */
    float since = u / hop;
    float ring = radius * (0.8 + 2.6 * since);
    float ring_on = 0.55 * squash * gravity * smoothstep(0.0, 0.08, since) * (1.0 - smoothstep(0.08, 0.75, since));

    vec3 speed = vec3(x.y, vy, z.y);
    float soft = max(radius * mix(0.45, 1.25, soft01), 0.020);
    float reach = max(radius * 1.4 + soft * 2.6, trail > 0.01 ? radius * mix(1.1, 3.0, trail) * 2.6 : 0.0);
    a = vec4(at, form.x);
    b = vec4(speed, form.y);
    c = vec4(n * 0.381966, form.z, ring, ring_on);
    d = vec4(reach * reach, bbBounce(bbRand(n, 5.0) * 2.0, vx, t - since, lo, hi).x,
             bbBounce(bbRand(n, 6.0) * 2.0, vz, t - since, lo, hi).x, 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int count = int(clamp(u_params[1], 2.0, 32.0) + 0.5);
    float soft01 = clamp(u_params[4], 0.0, 1.8) / 1.6;
    float trail = clamp(u_params[5], 0.0, 1.0);
    float scroll = 2.0 * fract(u_params[8]);
    float bands = max(u_params[9] - 1.0, 0.0);
    float radius = bbRadius();
    float soft = max(radius * mix(0.45, 1.25, soft01) * mix(1.15, 0.75, clamp(u_params[10], 0.05, 1.0)), 0.020);
    vec3 light = vec3(0.0);
    float gloss = 0.0;
    KEEP_LOOP for(int i = 0; i < count; ++i)
    {
        vec4 a = particle(i, 0);
        vec4 c = particle(i, 2);
        vec4 d = particle(i, 3);
        vec3 dlt = p01 - a.xyz;
        if(dot(dlt, dlt) < d.x)
        {
            vec4 b = particle(i, 1);
            vec3 q = dlt / vec3(a.w, b.w, c.y);
            float dist = length(q);
            /* A solid ball lit from above, with a soft edge. */
            float body = vfxCoreRim(max(dist - radius * 0.75, 0.0), soft);
            float lit = 0.80 + 0.20 * dot(q / max(dist, 1e-4), normalize(vec3(0.35, 0.85, 0.25)));
            float ball = body * mix(1.0, lit, smoothstep(0.0, radius * 0.5, dist));
            float hue = c.x + scroll + 0.10 * bands * min(dist / radius, 2.0);
            if(trail > 0.01)
            {
                /* A comet tail that cools behind it; longer when it flies fast. */
                float fast = length(b.xyz);
                float along = radius * mix(1.1, 3.0, trail) * vfxSaturate(0.35 + fast);
                float tail = vfxStreak(dlt, b.xyz, along, radius * mix(0.50, 0.85, soft01)) * trail * 0.8;
                vfxAddLight(light, tail * (1.0 - ball), vfxLoop01(hue - 0.18));
            }
            vfxAddLight(light, ball, vfxLoop01(hue));
            gloss = max(gloss, ball * ball);
        }
        if(c.w > 0.004 && p01.y < 0.25)
        {
            float ring = vfxSoftBand(length(p01.xz - d.yz) - c.z, radius * 0.45) * vfxSoftBand(p01.y, 0.09);
            vfxAddLight(light, ring * c.w, vfxLoop01(c.x + scroll + 0.12));
        }
    }
    out_color = vec4(vfxSaturate(light.x), vfxLightHue(light), 0.92 * gloss, 1.0);
}
