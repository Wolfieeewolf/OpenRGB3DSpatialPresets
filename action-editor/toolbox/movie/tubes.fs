# Glowing tubes that wind through the room

/* Tube k at u = 0..1 along the room. */
vec3 tubeAt(float u, float k, float many)
{
    vec3 room = (clip_high - clip_low) * u_shape.xyz;
    vec3 middle = 0.5 * (clip_high + clip_low) * u_shape.xyz;
    float t = u_time * 0.6;
    vec3 way = clip_way;
    vec3 side = normalize(cross(way, abs(way.y) > 0.9 ? vec3(1.0, 0.0, 0.0) : vec3(0.0, 1.0, 0.0)));
    vec3 over = cross(side, way);
    vec2 half_room = 0.5 * vec2(dot(abs(side), room), dot(abs(over), room));
    float long_way = dot(abs(way), room);
    float own = 6.2831853 * k / many;
    /* A coil turns steadily; loose cables wander each their own way. */
    float turn = 6.2831853 * u * mix(1.0, 2.5, set_coil) + 1.4 * t + own;
    vec2 coil = vec2(cos(turn), sin(turn)) * 0.82;
    vec2 loose = 2.9 * (vec2(vfxNoise3(vec3(2.4 * u + 0.5 * t, 3.7 * k, 1.0)), vfxNoise3(vec3(2.4 * u - 0.4 * t, 3.7 * k, 6.0))) - 0.5);
    loose /= max(1.0, 1.05 * length(loose));
    vec2 at = mix(loose, coil, set_coil) * half_room;
    return middle + way * (u - 0.5) * 1.05 * long_way + side * at.x + over * at.y;
}

/* 0..63: pieces of tube.  a = from, on   b = to, which tube */
void particleMain(int i, out vec4 a, out vec4 b, out vec4 c, out vec4 d)
{
    a = b = c = d = vec4(0.0);
    float many = 1.0 + floor(3.99 * set_strands);
    float pieces = floor(64.0 / many);
    float k = floor(float(i) / pieces);
    if(k >= many) return;
    float u = mod(float(i), pieces) / pieces;
    a = vec4(tubeAt(u, k, many), 1.0);
    b = vec4(tubeAt(u + 1.0 / pieces, k, many), (k + 0.5) / many);
    c = vec4(u, 1.0 / pieces, 0.0, 0.0);
}

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = p01 * u_shape.xyz;
    float thick = clipThick(mix(0.04, 0.16, set_thick));
    vec3 sum = vec3(0.0);
    float room = 0.0;
    float hot = 0.0;
    KEEP_LOOP for(int i = 0; i < 64; ++i)
    {
        vec4 a = particle(i, 0);
        if(a.w <= 0.0) continue;
        vec4 b = particle(i, 1);
        vec4 c = particle(i, 2);
        vec2 off = clipLine(q, a.xyz, b.xyz);
        float x = off.x / thick;
        if(x > 12.0) continue;
        float u = c.x + c.y * off.y;
        /* Light runs along it. */
        float run = 0.55 + 0.45 * sin(6.2831853 * (2.0 * u - 0.6 * u_time + b.w));
        float v = (exp(-0.8 * x * x) + 0.02 / (1.0 + 0.35 * x * x)) * run;
        vfxAddLight(sum, v, vfxLoop01(b.w + u));
        room = max(room, run / (1.0 + 0.35 * x * x));
        hot = max(hot, run * exp(-4.0 * x * x));
    }
    float light = 2.0 * sum.x + 1.1 * set_room * room * clipNear(p01);
    out_color = clipShow(light, vfxLightHue(sum), 0.6 * hot);
}
