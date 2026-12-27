# Sunlight that dances on the walls deep under water, with bubbles rising past you
particles: 512

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    if(clipRand(n, 1.0) > set_bubbles) return;
    float life = mix(3.0, 6.5, clipRand(n, 2.0));
    /* They come up in strings, one string after the other. */
    float group = floor(n / 12.0);
    float clock = u_time / life + clipRand(group, 3.0) + 0.025 * mod(n, 12.0);
    float u = fract(clock);
    float key = group + 613.0 * mod(floor(clock), 97.0);
    vec3 room = clip_high - clip_low;
    vec3 from = clip_low + room * vec3(clipRand(key, 4.0), 0.0, clipRand(key, 5.0));
    if(clipRand(key, 6.0) < set_aim) from.xz = clipLight(clipRand(key, 7.0)).xz;
    vec3 at = (from + room * vec3(0.0, u, 0.0)) * u_shape.xyz;
    float sway = 6.0 * u + 6.28 * clipRand(n, 8.0) + u_time;
    at += vec3(sin(sway), 0.0, cos(0.8 * sway)) * 0.035 + (clipRand3(n, 9.0) - 0.5) * 0.09;
    a = vec4(at / u_shape.xyz, clipThick(mix(0.016, 0.032, clipRand(n, 10.0))));
    b = vec4(1.8 * smoothstep(0.0, 0.05, u) * smoothstep(1.0, 0.95, u), 0.9, 0.5, 0.0);
}

/* Bent sunlight: thin bright lines where waves gather it. */
float caustic(vec3 q, float t)
{
    vec3 at = q + 0.35 * (vec3(vfxNoise3(q * 1.3 + vec3(0.0, 0.0, t)), vfxNoise3(q * 1.3 + vec3(9.0, 0.0, t)), vfxNoise3(q * 1.3 + vec3(0.0, 7.0, t))) - 0.5);
    float one = abs(vfxNoise3(at * 3.2 + vec3(0.0, 0.6 * t, 0.0)) - 0.5);
    float two = abs(vfxNoise3(at * 4.1 + vec3(5.0, 0.0, -0.7 * t)) - 0.5);
    return exp(-26.0 * one) * 0.75 + exp(-24.0 * two) * 0.55;
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = p01 * u_shape.xyz;
    float t = u_time * mix(0.25, 0.9, set_waves);
    float near = clipNear(p01);
    float up = clamp((p01.y - clip_low.y) / max(clip_high.y - clip_low.y, 1e-3), 0.0, 1.0);
    float net = caustic(q, t);
    /* Brighter towards the surface; deeper down only the blue is left. */
    float day = mix(1.0, 0.30, set_deep) * mix(0.45, 1.0, up * up);
    float beam = smoothstep(0.45, 0.85, vfxNoise3(vec3(q.x * 2.6 + 0.35 * q.y, 0.25 * t, q.z * 2.6))) * up;
    float murk = 0.03 + 0.16 * vfxFbm3(q * 1.6 + vec3(0.1, 0.05, 0.08) * u_time, 2.0);
    float light = mix(0.10, 1.0, near) * day * (murk + 1.15 * net + 0.35 * beam);
    float place = clamp(mix(0.10, 0.42, up) + 0.55 * net * day, 0.0, 1.0);
    vec3 seen = clipSwarm(p01, 0.5, 0.7);
    float sum = light + seen.x;
    out_color = clipShow(sum, (light * place + seen.x * seen.y) / max(sum, 1e-4), max(seen.z, 0.35 * near * day * net * net));
}
