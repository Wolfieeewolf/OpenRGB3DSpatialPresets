# Flames that burn along the walls, under your lights or all round you
particles: 8192

const int kFlames = 6656;

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    if(set_fire <= 0.0) return;
    float n = float(i);
    bool flame = i < kFlames;
    float t = u_time * 1.15;
    float life = flame ? mix(0.7, 1.4, clipRand(n, 1.0)) : mix(2.2, 4.5, clipRand(n, 1.0));
    float clock = t / life + clipRand(n, 2.0);
    float u = fract(clock);
    float key = n + 611.0 * mod(floor(clock), 89.0);
    if(!flame && clipRand(key, 3.0) > set_embers) return;
    vec3 low = clip_low * u_shape.xyz;
    vec3 room = (clip_high - clip_low) * u_shape.xyz;

    /* Where it burns: a heap round the centre, or a ring along the walls with you inside, or under a light. */
    float turn = 6.2831853 * clipRand(key, 4.0);
    vec2 way = vec2(cos(turn), sin(turn));
    vec2 heap = 0.5 * u_shape.xz + way * sqrt(clipRand(key, 5.0)) * 0.32 * min(room.x, room.z);
    vec2 wall = low.xz + room.xz * (0.5 + 0.48 * way / max(abs(way.x), abs(way.y)) * mix(0.90, 1.0, clipRand(key, 6.0)));
    vec2 foot = mix(heap, wall, set_around);
    if(clipRand(key, 7.0) < set_aim) foot = clipLight(clipRand(key, 8.0)).xz * u_shape.xz + 0.05 * way;

    /* Tongues leap up here, then there. */
    float when = t - u * life;
    float tongue = smoothstep(0.25, 0.80, vfxNoise3(vec3(foot * 4.0, 1.1 * when)));
    float strong = mix(0.35, 1.35, tongue) * mix(0.45, 1.25, set_fire);
    float rise = flame ? 0.62 * strong * room.y : room.y * mix(0.35, 0.95, clipRand(key, 9.0));
    vec3 at = vec3(foot.x, low.y + 0.01, foot.y);
    vec3 before = at;
    KEEP_LOOP for(int s = 0; s < 6; ++s)
    {
        float age = (float(s) + 0.5) / 6.0 * u;
        vec3 swirl = vfxCurl3(vec3(at.x, at.y - 0.6 * (when + age * life), at.z) * 2.8);
        before = at;
        at += (vec3(0.0, rise * mix(0.7, 1.3, age), 0.0) + swirl * (flame ? 0.30 : 0.42) * life * mix(0.3, 1.0, age)) * u / 6.0;
    }
    at = clamp(at, low - 0.05, low + room + 0.05);
    if(flame)
    {
        float hot = pow(1.0 - u, 0.8) * mix(0.75, 1.05, tongue);
        a = vec4(at / u_shape.xyz, mix(0.055, 0.020, u) * mix(0.75, 1.3, clipRand(key, 10.0)));
        b = vec4(0.17 * strong * smoothstep(0.0, 0.15, u) * smoothstep(1.0, 0.35, u), hot, 0.5 * pow(hot, 4.0), 0.0);
        return;
    }
    a = vec4(at / u_shape.xyz, 0.017);
    b = vec4(3.2 * smoothstep(0.0, 0.05, u) * pow(1.0 - u, 1.3), mix(0.85, 0.45, u), 0.25 * (1.0 - u), 0.0);
    c = vec4((at - (at - before) * 0.6) / u_shape.xyz, 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = p01 * u_shape.xyz;
    float t = u_time * 1.15;
    vec3 lick = vec3(q.x, q.y - 0.9 * t, q.z) * 6.0;
    vec3 bend = vec3(vfxNoise3(lick), vfxNoise3(lick + 19.7), vfxNoise3(lick + 41.3)) - 0.5;
    vec3 seen = clipSwarm(p01 + 0.08 * bend / u_shape.xyz, 0.45, set_room);
    float torn = mix(0.55, 1.35, smoothstep(0.15, 0.75, vfxNoise3(lick * vec3(1.0, 0.5, 1.0) + 7.0)));
    out_color = clipShow(seen.x * torn, seen.y, seen.z);
}
