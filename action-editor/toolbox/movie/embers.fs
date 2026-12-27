# Glowing embers that whirl up past you
particles: 2048

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    if(clipRand(n, 1.0) > mix(0.04, 1.0, set_many * set_many)) return;
    float life = mix(4.0, 9.0, clipRand(n, 2.0));
    float clock = u_time / life + clipRand(n, 3.0);
    float u = fract(clock);
    float key = n + 611.0 * mod(floor(clock), 89.0);
    vec3 room = clip_high - clip_low;
    vec3 from = clip_low + room * vec3(clipRand(key, 4.0), 0.0, clipRand(key, 5.0));
    if(clipRand(key, 6.0) < 0.7 * set_aim) from.xz = clipLight(clipRand(key, 7.0)).xz;
    vec3 at = (from + room * vec3(0.0, -0.08 + mix(0.6, 1.3, clipRand(key, 8.0)) * u, 0.0)) * u_shape.xyz;
    /* Hot air carries them in swirls; wind bends their way along the clip's direction. */
    float t = u_time * 0.35;
    vec3 air = vfxCurl3(vec3(at.x, at.y - t, at.z) * 2.2) * 0.30 * smoothstep(0.0, 0.4, u);
    vec3 gust = clip_way * set_wind * 0.8 * u * u;
    vec3 way = vec3(0.0, room.y * u_shape.y, 0.0) / life + air * 0.5 + 2.0 * clip_way * set_wind * 0.8 * u / life;
    at += air + gust;
    /* Each glows up when the air feeds it. */
    float breath = 0.35 + 0.65 * smoothstep(0.25, 0.75, vfxNoise3(vec3(n * 1.7, u_time * 0.9, 3.0)));
    float light = smoothstep(0.0, 0.06, u) * smoothstep(1.0, 0.55, u) * breath;
    a = vec4(at / u_shape.xyz, clipThick(0.020));
    b = vec4(1.7 * light * breath, 0.25 + 0.75 * breath * (1.0 - 0.5 * u), 0.35 * breath * breath * (1.0 - u), 0.0);
    c = vec4((at - way * 0.22) / u_shape.xyz, 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 seen = clipSwarm(p01, 0.22, set_room);
    /* The fire they come from is somewhere below. */
    vec3 q = p01 * u_shape.xyz;
    float up = (p01.y - clip_low.y) * u_shape.y;
    float bed = 0.45 * set_room * exp(-4.0 * max(up, 0.0)) * (0.35 + vfxFbm3(vec3(q.x * 3.0, q.y * 3.0 - 0.5 * u_time, q.z * 3.0), 3.0));
    float light = seen.x + bed;
    out_color = clipShow(light, (seen.x * seen.y + 0.15 * bed) / max(light, 1e-4), seen.z);
}
