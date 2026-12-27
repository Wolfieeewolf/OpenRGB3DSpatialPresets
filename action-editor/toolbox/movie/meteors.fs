# Burning rocks that tear through the room and hit the floor
particles: 6144

const float kEach = 256.0; /* particles that make one rock and its tail */

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float rock = floor(float(i) / kEach);
    float n = float(i);
    if(rock > mix(1.5, 23.0, set_many * set_many)) return;
    float life = mix(2.6, 4.4, clipRand(rock, 1.0));
    float clock = u_time / life + 0.381966 * rock + 0.2 * clipRand(rock, 2.0);
    float key = rock * 31.0 + mod(floor(clock), 97.0);
    float s = fract(clock) * life;
    vec3 low = clip_low * u_shape.xyz;
    vec3 room = (clip_high - clip_low) * u_shape.xyz;
    vec3 way = normalize(clip_way * vec3(1.0, 0.0, 1.0) * 0.9 - vec3(0.0, mix(0.5, 1.0, clipRand(key, 3.0)), 0.0) + 0.25 * clipAnyWay(key, 4.0) * vec3(1.0, 0.0, 1.0));
    /* Where it hits, so that it passes a light on its way. */
    vec3 hit = low + room * vec3(clipRand(key, 5.0), 0.0, clipRand(key, 6.0));
    if(clipRand(key, 7.0) < set_aim)
    {
        vec3 light = clipLight(clipRand(key, 8.0)) * u_shape.xyz;
        hit = light + way * max(light.y - low.y, 0.0) / max(-way.y, 0.2);
        hit.y = low.y;
    }
    const float kFall = 0.80;
    float pace = 2.0 * max(room.y, 0.5);
    if(s < kFall + 0.5)
    {
        /* Bits of the tail stay where the rock was, spread and burn out. */
        float age = 0.55 * pow(clipRand(n, 9.0), 1.6);
        float then = s - age;
        if(then < 0.0 || then > kFall) return;
        vec3 at = hit - way * pace * (kFall - then) + clipAnyWay(n, 10.0) * (0.02 + 0.16 * age) * clipRand(n, 11.0);
        float u = age / 0.55;
        a = vec4(at / u_shape.xyz, mix(0.034, 0.020, u));
        b = vec4(1.3 * pow(1.0 - u, 1.5), 1.0 - 0.85 * u, 0.8 * pow(1.0 - u, 6.0), 0.0);
        if(s < kFall) return;
    }
    if(s >= kFall && clipRand(n, 12.0) < 0.5)
    {
        /* It bursts on the floor. */
        float u = (s - kFall) / mix(0.5, 1.4, clipRand(n, 13.0));
        if(u >= 1.0) return;
        vec3 out_way = clipAnyWay(n, 14.0);
        out_way.y = abs(out_way.y) * 1.2;
        vec3 at = hit + out_way * mix(0.10, 0.45, clipRand(n, 15.0)) * (1.0 - exp(-3.0 * u)) - vec3(0.0, 0.25 * u * u, 0.0);
        a = vec4(at / u_shape.xyz, 0.020);
        b = vec4(1.5 * smoothstep(0.0, 0.06, u) * pow(1.0 - u, 1.6), mix(0.9, 0.2, u), 0.4 * pow(1.0 - u, 4.0), 0.0);
    }
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 seen = clipSwarm(p01, 1.6, set_room);
    /* The sky behind them glows a little. */
    vec3 q = p01 * u_shape.xyz;
    float up = clamp((p01.y - clip_low.y) / max(clip_high.y - clip_low.y, 1e-3), 0.0, 1.0);
    float sky = 0.22 * set_room * clipNear(p01) * mix(0.35, 1.0, up) * smoothstep(0.30, 0.75, vfxFbm3(q * 1.8 + vec3(0.0, 0.0, 0.12 * u_time), 3.0));
    float light = seen.x + sky;
    out_color = clipShow(light, (seen.x * seen.y + 0.08 * sky) / max(light, 1e-4), seen.z);
}
