# Fireflies that drift about and glow up one by one
particles: 512

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    if(clipRand(n, 1.0) > mix(0.05, 1.0, set_many * set_many)) return;
    /* Each has a home, half of them near a light, and wanders round it. */
    vec3 home = clip_low + (clip_high - clip_low) * clipRand3(n, 2.0);
    if(clipRand(n, 3.0) < set_aim) home = mix(home, clipLight(clipRand(n, 4.0)), 0.92);
    float t = u_time * 0.16;
    vec3 roam = vec3(vfxNoise3(vec3(n, t, 1.0)), vfxNoise3(vec3(n, t, 5.0)), vfxNoise3(vec3(n, t, 9.0))) - 0.5;
    vec3 at = home * u_shape.xyz + roam * 0.55;
    float beat = u_time * mix(0.22, 0.45, clipRand(n, 5.0)) + clipRand(n, 6.0);
    float s = fract(beat);
    float lit = smoothstep(0.0, 0.18, s) * smoothstep(0.62, 0.22, s);
    a = vec4(at / u_shape.xyz, clipThick(0.028));
    b = vec4(2.2 * lit, clipRand(n, 7.0), 0.45 * lit * lit, 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 seen = clipSwarm(p01, 1.0, set_room);
    /* A quiet night between the trees. */
    vec3 q = p01 * u_shape.xyz;
    float night = 0.13 * set_room * clipNear(p01) * smoothstep(0.30, 0.70, vfxFbm3(q * 2.0 + vec3(0.05 * u_time), 3.0));
    float light = seen.x + night;
    out_color = clipShow(light, (seen.x * seen.y + 0.05 * night) / max(light, 1e-4), seen.z);
}
