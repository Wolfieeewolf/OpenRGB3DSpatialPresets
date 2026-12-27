# Something big and bright that roars past you
particles: 1536

/* Where it is: in at one end of the room, close by you, and out at the other. In p01 x u_shape. */
vec3 flyAt(float p)
{
    vec3 shape = u_shape.xyz;
    float long_way = abs(clip_way.x) * shape.x + abs(clip_way.y) * shape.y + abs(clip_way.z) * shape.z;
    vec3 side = normalize(cross(clip_way, abs(clip_way.y) > 0.9 ? vec3(1.0, 0.0, 0.0) : vec3(0.0, 1.0, 0.0)));
    float along = mix(-1.1, 1.1, p) * long_way;
    vec3 at = 0.5 * shape + clip_way * along + vec3(0.0, mix(0.0, 0.40, set_high) * shape.y, 0.0);
    return at + side * 0.12 * sin(3.0 * p + 1.0);
}

void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float n = float(i);
    if(clipRand(n, 1.0) > set_sparks) return;
    /* Thrown off behind it, one after the other. */
    float born = clipRand(n, 2.0);
    float u = (clip_progress - born) * clip_length / mix(0.4, 1.3, clipRand(n, 3.0));
    if(u <= 0.0 || u >= 1.0) return;
    vec3 off = clipAnyWay(n, 4.0) * 0.38 * (1.0 - exp(-2.5 * u)) - vec3(0.0, 0.25 * u * u, 0.0);
    vec3 at = flyAt(born) + off;
    a = vec4(at / u_shape.xyz, 0.018);
    b = vec4(2.2 * smoothstep(0.0, 0.06, u) * pow(1.0 - u, 1.4), mix(0.8, 0.2, u), 0.5 * pow(1.0 - u, 3.0), 0.0);
    c = vec4((at - off * 0.18) / u_shape.xyz, 1.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = p01 * u_shape.xyz;
    float near = clipNear(p01);
    vec3 head = flyAt(clip_progress);
    vec3 seen = clipSwarm(p01, 1.0, set_room);
    /* The body, its burning tail, and the light it throws on everything it passes. */
    vec2 tail = clipLine(q, head - clip_way * mix(0.2, 0.9, set_tail), head);
    float wide = clipThick(mix(0.05, 0.16, set_size));
    float x = tail.x / (wide * mix(0.5, 1.0, tail.y));
    float torn = 0.7 + 0.6 * (vfxNoise3(vec3(q * 7.0) - clip_way * 9.0 * clip_seconds) - 0.5);
    float body = 2.2 * exp(-x * x) * tail.y * tail.y * mix(torn, 1.0, tail.y);
    vec3 off = q - head;
    float thrown = set_room * mix(0.06, 1.0, near) * mix(0.5, 1.3, set_size) * 0.42 / (0.10 + 1.6 * dot(off, off));
    float light = seen.x + body + thrown;
    float place = (seen.x * seen.y + body * mix(0.2, 1.0, tail.y) + thrown * clamp(0.75 - 0.35 * length(off), 0.0, 1.0)) / max(light, 1e-4);
    light *= smoothstep(0.0, 0.05, clip_progress) * smoothstep(1.0, 0.95, clip_progress);
    out_color = clipShow(light, place, max(seen.z, 0.7 * exp(-3.0 * x * x) * tail.y));
}
