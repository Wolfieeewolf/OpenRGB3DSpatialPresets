# Lightning that strikes through the room, the first time right at the start of the clip

/* One strike in 28 pieces: 0..15 the bolt, 16..27 three branches. a = from, light   b = to, how hot
   c = its light on the room, which strike it is */
const float kDown = 0.22; /* seconds from the first step down to the stroke */

float jag(float u, float key)
{
    float sum = 0.0;
    float amp = 0.5;
    float corners = 3.0;
    for(int o = 0; o < 3; ++o)
    {
        float x = u * corners;
        float i = floor(x);
        sum += amp * (mix(clipRand(key, i + corners * 7.0), clipRand(key, i + 1.0 + corners * 7.0), x - i) * 2.0 - 1.0);
        amp *= 0.55;
        corners *= 2.0;
    }
    return sum;
}

vec3 boltAt(float u, float key)
{
    vec3 low = clip_low * u_shape.xyz;
    vec3 size = (clip_high - clip_low) * u_shape.xyz;
    vec2 from = low.xz + size.xz * mix(vec2(0.12), vec2(0.88), vec2(clipRand(key, 1.0), clipRand(key, 2.0)));
    vec2 to = low.xz + size.xz * mix(vec2(0.10), vec2(0.90), vec2(clipRand(key, 3.0), clipRand(key, 4.0)));
    float swing = 0.34 * min(size.y, max(size.x, size.z)) ;
    float loose = min(1.0, 5.0 * (1.0 - u));
    vec2 at = mix(from, to, u) + vec2(jag(u, key + 0.31), jag(u, key + 0.67)) * swing * loose;
    if(clipRand(key, 12.0) < set_aim)
    {
        vec3 light = clipLight(clipRand(key, 13.0)) * u_shape.xyz;
        float by = clamp((low.y + size.y - light.y) / size.y, 0.0, 1.0);
        at += light.xz - mix(from, to, by) - vec2(jag(by, key + 0.31), jag(by, key + 0.67)) * swing * min(1.0, 5.0 * (1.0 - by));
    }
    at = clamp(at, low.xz, low.xz + size.xz);
    return vec3(at.x, low.y + size.y * (1.0 - u), at.y);
}

/* One rise and a long fade: never a flicker. */
float stroke(float s) { return s <= 0.0 ? 0.0 : smoothstep(0.0, 0.07, s) * (0.65 * exp(-5.0 * s) + 0.35 * exp(-1.5 * s)); }

/* Seconds since the last strike, and its number. */
vec2 strikeNow()
{
    float every = set_often > 0.0 ? mix(9.0, 1.3, set_often) : 1e5;
    float clock = clip_seconds / every;
    return vec2(fract(clock) * every, floor(clock));
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    if(i >= 28) return;
    vec2 now = strikeNow();
    float key = 5.3 * now.y + 71.0 + 13.0 * mod(floor(u_time / 60.0), 31.0) * step(0.5, now.y);
    float s = now.x;
    float u0 = float(i) / 16.0;
    float u1 = float(i + 1) / 16.0;
    float thin = 1.0;
    if(i < 16)
    {
        a.xyz = boltAt(u0, key);
        b.xyz = boltAt(u1, key);
    }
    else
    {
        if(set_forks <= 0.0) return;
        float branch = float((i - 16) / 4);
        float part = float((i - 16) % 4);
        float own = key + 17.0 * (branch + 1.0);
        float root = (3.0 + 3.0 * branch + floor(2.0 * clipRand(own, 1.0))) / 16.0;
        vec3 at = boltAt(root, key);
        vec3 to = clipRand(own, 12.0) < set_aim ? clipLight(clipRand(own, 13.0)) * u_shape.xyz
                                                : at + clipAnyWay(own, 2.0) * vec3(0.8, 0.3, 0.8) - vec3(0.0, 0.3, 0.0);
        vec3 way = normalize(to - at + 1e-3) * min(length(to - at), mix(0.45, 1.0, clipRand(own, 3.0))) * set_forks;
        vec3 ends[2];
        for(int e = 0; e < 2; ++e)
        {
            float u = (part + float(e)) / 4.0;
            ends[e] = at + way * u + vec3(jag(u, own + 0.2), 0.5 * jag(u, own + 0.4), jag(u, own + 0.6)) * 0.20 * min(1.0, 4.0 * u);
        }
        a.xyz = ends[0];
        b.xyz = ends[1];
        u0 = root + 0.3 * part / 4.0;
        thin = 0.55 - 0.08 * part;
    }
    float reached = kDown * u0;
    float tip = smoothstep(reached - 0.02, reached + 0.03, s);
    float lit = stroke(s - kDown);
    float first = 0.35 * tip * smoothstep(kDown + 0.2, kDown, s);
    a.w = (lit + first) * thin;
    b.w = exp(-4.0 * max(s - kDown, 0.0)) * tip;
    c.x = lit * thin;
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = p01 * u_shape.xyz;
    float thick = clipThick(0.040);
    float bolt = 0.0;
    float hot = 0.0;
    float room = 0.0;
    KEEP_LOOP for(int i = 0; i < 28; ++i)
    {
        vec4 a = particle(i, 0);
        if(a.w <= 0.002) continue;
        vec4 b = particle(i, 1);
        float off = clipLine(q, a.xyz, b.xyz).x;
        float x = off * off / (thick * thick);
        float here = a.w * (1.0 / (1.0 + x * x) + 0.16 / (1.0 + 0.10 * x));
        bolt = max(bolt, here);
        hot = max(hot, here * b.w);
        room += particle(i, 2).x * 0.045 / (0.10 + off * off);
    }
    float near = clipNear(p01);
    /* Clouds under the ceiling, faint until it lights them up. */
    float up = (clip_high.y - p01.y) * u_shape.y;
    float cloud = set_clouds * smoothstep(0.55, 0.0, up) * smoothstep(0.30, 0.75, vfxFbm3(q * vec3(2.0, 3.0, 2.0) + vec3(0.12, 0.0, 0.07) * u_time, 3.0));
    float lit = room / (0.7 + room) * set_room * 1.8;
    float light = 5.0 * bolt + lit * mix(0.05, 1.0, max(near, cloud)) + cloud * (0.09 + 1.2 * lit);
    float place = mix(mix(0.12, 0.85, clamp(lit, 0.0, 1.0)), 1.0, clamp(5.0 * bolt / max(light, 1e-4), 0.0, 1.0));
    out_color = clipShow(light, place, 1.2 * hot + 0.25 * lit * near);
}
