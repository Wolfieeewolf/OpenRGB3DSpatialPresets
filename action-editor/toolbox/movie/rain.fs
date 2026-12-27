# Rain that falls through the room and splashes on the floor
particles: 6144

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    float drop = floor(n / 4.0);
    float part = mod(n, 4.0);
    if(clipRand(drop, 1.0) > mix(0.05, 1.0, set_many)) return;
    float life = mix(0.75, 1.15, clipRand(drop, 2.0));
    float clock = u_time / life + clipRand(drop, 3.0);
    float key = drop + 613.0 * mod(floor(clock), 97.0);
    float u = fract(clock);
    vec3 room = clip_high - clip_low;
    vec3 to = clip_low + room * vec3(clipRand(key, 4.0), 0.0, clipRand(key, 5.0));
    if(clipRand(key, 6.0) < 0.6 * set_aim)
    {
        /* It runs past a light on its way down. */
        vec3 light = clipLight(clipRand(key, 7.0));
        to.xz = light.xz;
    }
    vec3 slant = clip_way * vec3(1.0, 0.0, 1.0) * set_wind * 0.9;
    const float kLand = 0.62;
    if(u < kLand)
    {
        if(part > 0.5) return;
        float left = 1.0 - u / kLand;
        vec3 at = to + room * vec3(0.0, 1.05 * left, 0.0) - slant * left / u_shape.xyz;
        vec3 way = room * vec3(0.0, -0.17, 0.0) + slant * 0.17 / u_shape.xyz;
        a = vec4(at, 0.016);
        b = vec4(2.0, 0.20 + 0.45 * clipRand(key, 8.0), 0.15, 0.0);
        c = vec4(at - way, 1.0);
        return;
    }
    if(set_splash <= 0.0) return;
    float s = (u - kLand) / (1.0 - kLand);
    float turn = 6.2831853 * (part / 4.0 + clipRand(key, 9.0));
    vec3 off = vec3(cos(turn) * 0.14 * s, 0.50 * mix(0.5, 1.0, clipRand(key + part, 10.0)) * s * (1.0 - s), sin(turn) * 0.14 * s);
    a = vec4(to + vec3(0.0, 0.012, 0.0) + off / u_shape.xyz, mix(0.026, 0.018, s));
    b = vec4(1.7 * set_splash * smoothstep(0.0, 0.12, s) * (1.0 - s), 0.65 + 0.35 * clipRand(key, 11.0), 0.35 * (1.0 - s), 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 seen = clipSwarm(p01, 0.25, set_room);
    /* The sky it comes from, and water that runs down the walls and over the floor. */
    vec3 q = p01 * u_shape.xyz;
    float near = clipNear(p01);
    float up = clamp((p01.y - clip_low.y) / max(clip_high.y - clip_low.y, 1e-3), 0.0, 1.0);
    float run = vfxNoise3(vec3(q.x * 9.0, q.y * 2.2 + 1.7 * u_time, q.z * 9.0));
    float wet = near * set_room * (0.03 + 0.45 * run * run * run * mix(1.0, 0.5, up));
    float light = seen.x + wet;
    out_color = clipShow(light, (seen.x * seen.y + wet * (0.05 + 0.5 * run)) / max(light, 1e-4), seen.z);
}
