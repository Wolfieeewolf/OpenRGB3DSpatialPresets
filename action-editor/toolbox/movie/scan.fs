# A sheet of light that sweeps the room from one side to the other

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = (p01 - 0.5) * u_shape.xyz;
    vec3 low = (clip_low - 0.5) * u_shape.xyz;
    vec3 high = (clip_high - 0.5) * u_shape.xyz;
    vec3 way = clip_way;
    float from = dot(way, vec3(way.x > 0.0 ? low.x : high.x, way.y > 0.0 ? low.y : high.y, way.z > 0.0 ? low.z : high.z));
    float to = dot(way, vec3(way.x > 0.0 ? high.x : low.x, way.y > 0.0 ? high.y : low.y, way.z > 0.0 ? high.z : low.z));
    float wide = clipThick(mix(0.03, 0.16, set_wide));
    /* There, and back again as often as asked: 0 = one way. */
    float trips = 1.0 + floor(3.99 * set_back);
    float p = clip_progress * trips;
    float leg = min(floor(p), trips - 1.0);
    float go = p - leg;
    bool home = mod(leg, 2.0) > 0.5;
    float sweep = smoothstep(0.0, 1.0, go);
    float place_of = mix(from - 2.0 * wide, to + 2.0 * wide, home ? 1.0 - sweep : sweep);
    float d = (dot(q, way) - place_of) * (home ? -1.0 : 1.0);
    float x = d / wide;
    float beam = exp(-x * x);
    /* What it has just passed glows on in fine lines. */
    float after = d < 0.0 ? exp(d / 0.28) : 0.0;
    vec3 grid = abs(fract(q * 5.0) - 0.5) * 2.0;
    float lines = pow(max(grid.x, max(grid.y, grid.z)), 6.0);
    float near = clipNear(p01);
    float light = 2.4 * beam + after * near * (0.30 + 0.9 * set_lines * lines);
    light *= mix(0.35, 1.0, near) * smoothstep(0.0, 0.04, clip_progress) * smoothstep(1.0, 0.96, clip_progress);
    out_color = clipShow(light, clamp(beam + 0.45 * after, 0.0, 1.0), 0.65 * exp(-3.0 * x * x));
}
