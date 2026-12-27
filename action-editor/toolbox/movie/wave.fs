# A wall of water that rolls over you and runs out
particles: 2048

/* Where the front of the wave is, 0 far side .. 1 past the near side, and how high it stands. */
float waveAlong(vec3 p01)
{
    vec3 way = normalize(clip_way * vec3(1.0, 0.0, 1.0) + vec3(0.0, 0.0, 1e-3));
    vec3 room = clip_high - clip_low;
    float whole = max(abs(way.x) * room.x + abs(way.z) * room.z, 1e-3);
    return 0.5 + dot(p01 - 0.5 * (clip_low + clip_high), way) / whole;
}
float waveFront(float p) { return -0.35 + 1.75 * p / 0.72; }

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    if(clipRand(n, 1.0) > set_foam) return;
    /* Spray torn off the crest. */
    float born = 0.75 * clipRand(n, 2.0);
    float u = (clip_progress - born) * clip_length / mix(0.6, 1.4, clipRand(n, 3.0));
    if(u <= 0.0 || u >= 1.0) return;
    vec3 way = normalize(clip_way * vec3(1.0, 0.0, 1.0) + vec3(0.0, 0.0, 1e-3));
    vec3 room = clip_high - clip_low;
    vec3 at = clip_low + room * vec3(clipRand(n, 4.0), mix(0.45, 0.95, set_high) * mix(0.7, 1.05, clipRand(n, 6.0)), clipRand(n, 5.0));
    at += way * (waveFront(born) - waveAlong(at)) * (abs(way.x) * room.x + abs(way.z) * room.z);
    vec3 thrown = way * mix(0.2, 0.7, clipRand(n, 7.0)) + clipAnyWay(n, 8.0) * 0.15 + vec3(0.0, 0.35, 0.0);
    at += (thrown * u - vec3(0.0, 0.9 * u * u, 0.0)) / u_shape.xyz;
    a = vec4(at, 0.022);
    b = vec4(1.9 * smoothstep(0.0, 0.05, u) * (1.0 - u), 1.0, 0.55 * (1.0 - u), 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = p01 * u_shape.xyz;
    float p = clip_progress;
    float t = clip_seconds;
    float near = clipNear(p01);
    float up = (p01.y - clip_low.y) / max(clip_high.y - clip_low.y, 1e-3);
    float along = waveAlong(p01) + 0.10 * (vfxNoise3(q * 2.5 + vec3(0.0, 0.5 * t, 0.0)) - 0.5);
    float front = waveFront(p);
    float behind = front - along; /* > 0: the wave has been here */
    /* Steep in front, falling off behind; the top curls over. */
    float high = mix(0.45, 1.05, set_high) * (behind > 0.0 ? 0.30 + 0.70 * exp(-2.6 * behind) : exp(9.0 * behind));
    high *= smoothstep(1.0, 0.70, p);
    float curl = 0.12 * exp(-pow((behind + 0.02) / 0.10, 2.0));
    float depth = high + curl - up;
    float water = smoothstep(-0.02, 0.08, depth);
    float churn = vfxFbm3(q * 4.0 - vec3(0.0, 1.5 * t, 0.0) - clip_way * 2.0 * t, 3.0);
    float crest = exp(-pow(depth / 0.09, 2.0)) * smoothstep(-0.10, 0.02, behind) * exp(-2.0 * max(behind, 0.0));
    float foam = set_foam * (1.5 * crest * (0.4 + churn) + 0.9 * exp(-pow(behind / 0.09, 2.0)) * water * smoothstep(0.40, 0.70, churn));
    vec3 seen = clipSwarm(p01, 1.0, 0.6);
    float body = water * mix(0.25, 1.0, near) * (0.35 + 0.75 * churn);
    float light = (body + foam) * smoothstep(1.0, 0.88, p) + seen.x;
    float place = (body * (0.10 + 0.50 * churn) + foam * 0.95 + seen.x * seen.y) / max(body + foam + seen.x, 1e-4);
    out_color = clipShow(light, place, max(seen.z, 0.5 * foam));
}
