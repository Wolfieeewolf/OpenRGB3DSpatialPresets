# A burning ring that opens in the air, with sparks flying off it
particles: 5120

/* The ring faces where the clip points. x, y = in its plane, z = through it. */
vec3 ringSide() { return normalize(cross(vec3(0.0, 1.0, 0.0), abs(clip_way.y) > 0.95 ? vec3(1.0, 0.0, 0.0) : clip_way)); }
float ringSize() { return mix(0.22, 0.52, set_size) * mix(0.9, 1.0, 0.5 + 0.5 * sin(0.7 * u_time)); }

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    if(clipRand(n, 1.0) > mix(0.25, 1.0, set_sparks)) return;
    float life = mix(0.5, 1.5, clipRand(n, 2.0));
    float clock = u_time / life + clipRand(n, 3.0);
    float u = fract(clock);
    float key = n + 613.0 * mod(floor(clock), 97.0);
    float spin = mix(1.0, 5.0, set_spin);
    float turn = 6.2831853 * clipRand(key, 4.0) + spin * (u_time - u * life);
    vec3 side = ringSide();
    vec3 over = cross(clip_way, side);
    vec3 out_way = cos(turn) * side + sin(turn) * over;
    vec3 along = -sin(turn) * side + cos(turn) * over;
    bool free = clipRand(key, 5.0) < 0.55 * set_sparks;
    /* Most stay in the ring and burn; the rest fly off the way it turns, and fall. */
    float far = free ? u * mix(0.25, 0.95, clipRand(key, 6.0)) : 0.10 * u;
    vec3 at = out_way * ringSize() * mix(0.95, 1.06, clipRand(key, 7.0)) + along * far * (1.0 - 0.35 * u) + out_way * 0.35 * far;
    at.y -= free ? 0.45 * u * u : 0.0;
    at += clip_way * (clipRand(key, 8.0) - 0.5) * (free ? 0.30 : 0.07);
    if(free && clipRand(key, 9.0) < set_aim) at = mix(at, (clipLight(clipRand(key, 10.0)) - 0.5) * u_shape.xyz, smoothstep(0.0, 1.0, u));
    vec3 before = at - (along * 0.6 + out_way * 0.2) * (free ? 0.10 : 0.06);
    a = vec4(0.5 + at / u_shape.xyz, 0.018);
    b = vec4((free ? 1.7 : 0.9) * smoothstep(0.0, 0.08, u) * pow(1.0 - u, 1.2), free ? mix(0.9, 0.3, u) : mix(1.0, 0.5, u), 0.5 * (1.0 - u), 0.0);
    c = vec4(0.5 + before / u_shape.xyz, 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 seen = clipSwarm(p01, 0.05, set_room, 0.12);
    vec3 q = (p01 - 0.5) * u_shape.xyz;
    vec3 side = ringSide();
    vec3 over = cross(clip_way, side);
    vec3 at = vec3(dot(q, side), dot(q, over), dot(q, clip_way));
    float off = length(at.xy);
    float size = ringSize();
    /* Inside it another place glows and turns slowly inwards. */
    float inside = smoothstep(1.0, 0.75, off / size) * exp(-abs(at.z) / clipThick(0.10));
    vec3 deep = vfxRotZ(vec3(at.xy / size, 0.0), 2.2 * off / size + 0.8 * u_time);
    float swirl = vfxFbm3(vec3(deep.xy * 2.5, 0.4 * u_time), 3.0);
    /* And it throws its light over the walls in long, slow streaks that turn with it. */
    float ring = length(vec2(off - size, at.z));
    vec2 u = at.xy / max(off, 1e-3);
    float spin = u_time * mix(0.5, 2.0, set_spin);
    float rays = 0.5 + 0.5 * vfxNoise3(vec3(vfxRotZ(vec3(u, 0.0), spin).xy * 2.4, 0.3 * u_time));
    float thrown = set_room * clipNear(p01) * rays * rays * rays * 1.1 / (0.25 + 1.6 * ring * ring);
    float light = seen.x + 0.9 * inside * (0.2 + swirl) + thrown;
    out_color = clipShow(light, (seen.x * seen.y + 0.9 * inside * (0.2 + swirl) * 0.15 + thrown * clamp(0.65 - 0.4 * ring, 0.0, 1.0)) / max(light, 1e-4), seen.z);
}
