# A twister that tears through the room and throws things about
particles: 6144

/* The middle of a twister at this height (0 floor, 1 ceiling). */
vec2 twistAt(float up, float t, float who)
{
    vec2 room = (clip_high.xz - clip_low.xz) * u_shape.xz;
    vec2 middle = 0.5 * (clip_high.xz + clip_low.xz) * u_shape.xz;
    float walk = 0.35 * t - 0.5 * up;
    float turn = walk + 3.14159 * who;
    vec2 roam = vec2(cos(turn), sin(turn)) * mix(0.06, 0.24, max(set_second, 0.35 * who)) * room;
    return middle + roam + 0.16 * (vec2(vfxNoise3(vec3(2.0 * walk, who, 3.0)), vfxNoise3(vec3(2.0 * walk, who, 8.0))) - 0.5);
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    float who = step(0.5, fract(0.5 * n + 0.25));
    float strong = who > 0.5 ? set_second : 1.0;
    if(clipRand(n, 1.0) > strong) return;
    float t = u_time;
    float life = mix(1.6, 3.6, clipRand(n, 2.0));
    float clock = t / life + clipRand(n, 3.0);
    float u = fract(clock);
    float key = n + 613.0 * mod(floor(clock), 97.0);
    float up = u;
    bool loose = clipRand(key, 4.0) < 0.30 * set_debris;
    /* Narrow at its foot, wide at the ceiling, where it spreads over the walls. */
    float wide = mix(0.05, mix(0.20, 0.62, set_wide), up * up) * mix(0.75, 1.1, clipRand(key, 5.0)) + (loose ? 0.35 * clipRand(key, 6.0) : 0.0);
    float spin = (who > 0.5 ? -1.0 : 1.0) * mix(2.0, 5.0, set_spin) / (0.6 + 2.0 * wide);
    float turn = 6.2831853 * clipRand(key, 7.0) + spin * u * life;
    vec2 middle = twistAt(up, t, who);
    vec3 at = vec3(middle.x + wide * cos(turn), mix(clip_low.y, clip_high.y, up) * u_shape.y, middle.y + wide * sin(turn));
    vec3 way = vec3(-sin(turn), 0.0, cos(turn)) * spin * wide;
    float light = smoothstep(0.0, 0.08, u) * smoothstep(1.0, 0.80, u);
    a = vec4(at / u_shape.xyz, loose ? 0.020 : mix(0.022, 0.042, up));
    b = vec4(loose ? 1.2 * light : 0.09 * light, clamp(up + 0.25 * (clipRand(key, 8.0) - 0.5), 0.0, 1.0), loose ? 0.35 : 0.0, 0.0);
    c = vec4((at - way * (loose ? 0.05 : 0.03)) / u_shape.xyz, 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 seen = clipSwarm(p01, 0.012, set_room, 0.10);
    /* Clouds that turn with it under the ceiling. */
    vec3 q = p01 * u_shape.xyz;
    float up = clamp((p01.y - clip_low.y) / max(clip_high.y - clip_low.y, 1e-3), 0.0, 1.0);
    vec2 off = q.xz - twistAt(1.0, u_time, 0.0);
    vec3 turned = vfxRotY(vec3(off.x, 0.0, off.y), 0.8 * u_time * mix(0.5, 1.2, set_spin) + 1.5 * log2(0.3 + length(off)));
    float cloud = smoothstep(0.35, 0.75, vfxFbm3(turned * 2.6 + vec3(0.0, q.y, 0.0), 3.0)) * clipNear(p01) * mix(0.15, 1.0, up * up);
    /* And dust it drags round over the walls, in long torn streaks. */
    vec2 mid = q.xz - twistAt(up, u_time, 0.0);
    vec3 drag = vfxRotY(vec3(normalize(mid + 1e-4), 0.0).xzy, u_time * mix(0.7, 2.2, set_spin) - 2.0 * up);
    float dust = pow(vfxFbm3(vec3(drag.x * 2.2, 2.4 * up - 0.25 * u_time, drag.z * 2.2), 3.0), 4.0) * 11.0 * clipNear(p01);
    float walls = set_room * (0.65 * cloud + 1.2 * dust * mix(1.0, 0.5, up));
    float light = seen.x + walls;
    out_color = clipShow(light, (seen.x * seen.y + walls * mix(0.35, 0.8, up)) / max(light, 1e-4), seen.z);
}
