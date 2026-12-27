# A stream of sparkling dust that winds its way round you
particles: 6144

/* The path of the stream: round the room, up and down, never the same twice. */
vec3 magicPath(float t)
{
    vec3 half_room = 0.5 * (clip_high - clip_low) * u_shape.xyz;
    vec3 middle = 0.5 * (clip_high + clip_low) * u_shape.xyz;
    float turn = 1.05 * t;
    vec3 way = vec3(cos(turn), 0.0, sin(turn));
    way /= pow(pow(abs(way.x), 4.0) + pow(abs(way.z), 4.0), 0.25);
    float wide = mix(0.45, 0.92, 0.5 + 0.5 * sin(0.37 * t + 1.0));
    return middle + half_room * vec3(way.x * wide, 0.80 * sin(0.63 * t) * sin(0.29 * t + 2.0) + 0.1, way.z * wide);
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    float t = u_time * 1.3;
    if(clipRand(n, 1.0) > mix(0.15, 1.0, set_many)) return;
    /* Dust is left behind along the path; it swirls, sinks and goes out. */
    float whole = mix(0.8, 3.0, set_long);
    float clock = t / whole + clipRand(n, 2.0);
    float u = fract(clock);
    float key = n + 613.0 * mod(floor(clock), 97.0);
    float stream = floor(2.0 * clipRand(n, 3.0));
    float born = t - u * whole;
    vec3 at = magicPath(born + stream * 3.0);
    if(clipRand(key, 4.0) < 0.35 * set_aim) at = mix(at, clipLight(clipRand(key, 5.0)) * u_shape.xyz, 0.9);
    at += clipAnyWay(key, 6.0) * (0.03 + 0.22 * u) * clipRand(key, 7.0);
    at += vfxCurl3(at * 3.0 + 0.2 * t) * 0.14 * u - vec3(0.0, 0.10 * u * u, 0.0);
    float glint = 0.35 + 0.65 * smoothstep(0.35, 0.75, vfxNoise3(vec3(n * 1.7, 2.2 * u_time, 1.0)));
    a = vec4(at / u_shape.xyz, mix(0.020, 0.014, u));
    b = vec4(1.35 * smoothstep(0.0, 0.03, u) * pow(1.0 - u, 1.5) * glint, clamp(u + 0.35 * (clipRand(key, 8.0) - 0.5), 0.0, 1.0), 0.7 * pow(1.0 - u, 5.0), 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 seen = clipSwarm(p01, 0.5, set_room);
    out_color = clipShow(1.15 * seen.x, seen.y, seen.z);
}
