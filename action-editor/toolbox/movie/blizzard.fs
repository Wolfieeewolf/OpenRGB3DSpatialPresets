# Snow, from a few soft flakes to a storm that blows it past you
particles: 3072

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    if(clipRand(n, 1.0) > mix(0.06, 1.0, set_many * set_many)) return;
    float life = mix(mix(5.0, 9.0, clipRand(n, 2.0)), mix(1.2, 2.2, clipRand(n, 2.0)), set_wind);
    float clock = u_time / life + clipRand(n, 3.0);
    float u = fract(clock);
    float key = n + 613.0 * mod(floor(clock), 97.0);
    vec3 room = (clip_high - clip_low) * u_shape.xyz;
    vec3 blow = clip_way * vec3(1.0, 0.3, 1.0);
    float across = dot(abs(blow), room);
    /* It crosses the room: down when it is still, along with the wind in a storm. */
    vec3 way = mix(vec3(0.0, -1.15 * room.y, 0.0), blow * 1.4 * across - vec3(0.0, 0.35 * room.y, 0.0), set_wind);
    vec3 at = clip_low * u_shape.xyz + room * clipRand3(key, 4.0);
    if(clipRand(key, 7.0) < 0.6 * set_aim) at = clipLight(clipRand(key, 8.0)) * u_shape.xyz;
    at += way * (u - 0.5);
    vec3 air = vfxCurl3(at * 1.8 + vec3(0.0, 0.3 * u_time, 0.0));
    at += air * mix(0.07, 0.16, set_wind);
    float light = smoothstep(0.0, 0.10, u) * smoothstep(1.0, 0.90, u) * mix(0.5, 1.0, clipRand(key, 9.0));
    a = vec4(at / u_shape.xyz, clipThick(mix(0.018, 0.026, clipRand(n, 10.0))));
    b = vec4(1.3 * light, clipRand(key, 11.0), 0.35 * light, 0.0);
    c = vec4((at - way / life * 0.12 * set_wind) / u_shape.xyz, step(0.05, set_wind));
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 seen = clipSwarm(p01, 0.12, set_room);
    /* Gusts of fine snow, and the cold light of the snow on the floor. */
    vec3 q = p01 * u_shape.xyz;
    float near = clipNear(p01);
    float gust = smoothstep(0.35, 0.80, vfxFbm3(q * 2.4 - clip_way * mix(0.2, 2.6, set_wind) * u_time, 3.0));
    float up = (p01.y - clip_low.y) * u_shape.y;
    float cold = set_room * near * (0.70 * set_wind * gust * gust + 0.04 + 0.16 * exp(-6.0 * max(up, 0.0)));
    float light = seen.x + cold;
    out_color = clipShow(light, (seen.x * seen.y + cold * (0.05 + 0.5 * gust)) / max(light, 1e-4), seen.z);
}
