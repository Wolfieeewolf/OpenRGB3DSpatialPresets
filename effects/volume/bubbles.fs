# Name
name: Bubbles
class: Bubbles
category: Volume
description: Rising soap-film bubbles with gloss highlights and wobble - readable on sparse LED rooms
resolution: 48
instances: 18
global: speed brightness frequency detail size scale fps color surface position strip bands count
slider: bubble_thickness 0 100 45 unit pct | Film thickness: | Soap-shell width (0 = off / invisible)
slider: rise_speed 10 400 100 unit | Rise speed: | How fast bubbles climb
slider: spawn_interval 20 250 95 unit | Spawn interval: | Time between launches
slider: max_radius 30 350 80 unit | Bubble size: | Peak radius in the room
slider: horizontal_fill 50 180 140 unit pct | Horizontal fill: | XZ spread across the room
slider: overlap_spacing 10 100 65 unit pct | Min spacing: | Packing of bubble lanes
slider: launch_randomness 0 100 55 unit pct | Launch randomness: | Jitter in timing and path
slider: gloss 0 100 62 unit pct | Gloss: | Specular highlight on the film (0 = off)
slider: film 0 100 12 unit pct | Film fill: | Soft mist inside the bubble (0 = hollow shell only)
slider: wobble 0 100 40 unit pct | Wobble: | Shape jiggle as bubbles rise (0 = perfect spheres)
param: motion_clock
param: gcount 6 48
param: bubble_thick
param: bubble_rise
param: bubble_interval
param: bubble_radius
param: unit horizontal_fill
param: unit launch_randomness
param: hue_scroll_s
param: unit overlap_spacing
param: unit gloss
param: unit film
param: unit wobble
param: unit bubble_thickness
param: ndetail
colors: 06283D 0E7490 5EEAD4 A78BFA F5D0FE F8FAFC
finish: hex

# Effect
/* particleMain works out each bubble once a frame.
   a = centre, how bright   b = radius, film width, colour, how far popped   c = stretch x y z, turn
   d = reach squared */
float buRand(float i, float salt) { return vfxHash21(vec2(i, salt)); }

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float count = floor(clamp(u_params[1], 6.0, 48.0) + 0.5);
    float thick = max(u_params[2], 0.0);
    if(float(i) >= count || u_params[13] < 0.01 || thick < 1e-4) return;

    float clock = u_params[0];
    float interval = max(u_params[4], 0.12);
    float max_r = max(u_params[5], 0.05);
    float fill = clamp(u_params[6], 0.5, 1.8) / 1.8;
    float jitter = clamp(u_params[7], 0.0, 1.0);
    float spacing = clamp(u_params[9], 0.10, 1.0);
    float wobble = clamp(u_params[12], 0.0, 1.0);
    float n = float(i) + 1.0;

    /* One rise, then a pause; the next one starts elsewhere and is another size. */
    float cycle = interval * (1.0 + 0.35 * jitter + 2.0 * jitter * buRand(n, 11.0));
    float awake = 0.62 - 0.20 * jitter + 0.20 * jitter * buRand(n, 12.0);
    float t = clock * 0.36 * max(u_params[3], 0.0) / cycle + mix(n / count, buRand(n, 13.0), jitter);
    float go = floor(t);
    float ph = (t - go) / awake;
    if(ph >= 1.0) return;

    float size = mix(1.0, mix(0.50, 1.0, buRand(n, 14.0 + go)), 0.4 + 0.6 * jitter);
    float pop = smoothstep(0.80, 1.0, ph);
    float radius = max_r * size * (0.25 + 0.75 * smoothstep(0.0, 0.55, ph)) * (1.0 + 0.12 * pop);
    float top = mix(0.98, 0.70 + 0.28 * buRand(n, 15.0 + go), jitter);

    float lane = n + go * 7.0;
    float ring = sqrt(fract(lane * 0.618034)) * 0.5 * fill * (0.60 + 0.40 * spacing) * 1.15;
    float turn = lane * 2.39996323;
    float drift = 0.020 + 0.050 * jitter;
    vec3 at = vec3(0.5 + cos(turn) * ring, -0.06 + (top + 0.06) * (0.80 * ph + 0.20 * ph * ph),
                   0.5 + sin(turn) * ring);
    at.x += drift * (sin(clock * 0.55 + n * 2.1 + ph * 3.5) + 0.4 * sin(clock * 1.1 + n));
    at.z += drift * (cos(clock * 0.48 + n * 1.3 + ph * 2.8) + 0.4 * cos(clock * 0.9 + n * 1.9));

    /* It jiggles most just after it let go, and keeps its volume. */
    float shake = wobble * 0.22 * (0.45 + 0.55 * exp(-4.0 * ph)) * sin(clock * 2.4 + n * 2.7);
    vec3 form = vec3(1.0 + shake, 1.0 - shake, 1.0 + shake * 0.6);

    float soft = thick * mix(1.15, 0.75, clamp(u_params[14], 0.05, 1.0)) * (0.80 + 0.40 * radius / max_r);
    soft = max(soft, max(2.0 / max(u_res, 8.0), 0.016)) * (1.0 + pop);
    float life = smoothstep(0.0, 0.12, ph) * (1.0 - pop);
    float reach = radius * 1.35 + soft * 2.8;
    a = vec4(at, life);
    b = vec4(radius, soft, buRand(n, 16.0 + go), pop);
    c = vec4(form, clock * 0.5 + n);
    d = vec4(reach * reach, 0.0, 0.0, 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    int count = int(clamp(u_params[1], 6.0, 48.0) + 0.5);
    float scroll = 2.0 * fract(u_params[8]);
    float gloss01 = clamp(u_params[10], 0.0, 1.0);
    float mist01 = clamp(u_params[11], 0.0, 1.0);
    const vec3 kLamp = vec3(0.3675, 0.8925, 0.2625);
    vec3 light = vec3(0.0);
    float shine = 0.0;
    KEEP_LOOP for(int i = 0; i < count; ++i)
    {
        vec4 a = particle(i, 0);
        vec4 d = particle(i, 3);
        vec3 dlt = p01 - a.xyz;
        if(a.w > 0.004 && dot(dlt, dlt) < d.x)
        {
            vec4 b = particle(i, 1);
            vec4 c = particle(i, 2);
            vec3 q = dlt / c.xyz;
            float dist = length(q);
            vec3 normal = q / max(dist, 1e-4);
            float sd = dist - b.x;
            float film = vfxShell(sd, b.y);
            float mist = (1.0 - smoothstep(-b.y, b.x * 0.15, sd)) * mist01 * 0.35;
            /* The lamp above, and its weaker reflection inside the far wall. */
            float lamp = pow(vfxSaturate(dot(normal, kLamp)), 6.0) + 0.4 * pow(vfxSaturate(-dot(normal, kLamp)), 8.0);
            float spark = lamp * vfxSoftBand(sd, b.y * 2.0) * gloss01;
            float v = (film * (0.70 + 0.30 * normal.y) + mist + spark * 0.6) * a.w;
            /* Oil colours: bands that slide down the film. */
            float bands = 0.30 * gloss01 * sin(normal.y * 4.0 + normal.x * 1.6 + c.w);
            vfxAddLight(light, v, vfxLoop01(b.z + scroll + bands));
            shine = max(shine, spark * a.w);
        }
    }
    float v = vfxSaturate(light.x);
    out_color = vec4(v, vfxLightHue(light), vfxSaturate(max(shine, 0.7 * v * v)), 1.0);
}
