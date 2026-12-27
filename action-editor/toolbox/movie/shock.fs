# A wall of force that runs out through the room

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = (p01 - 0.5) * u_shape.xyz;
    float off = length(q);
    float far = 0.5 * length(u_shape.xyz);
    float near = clipNear(p01);
    float wide = clipThick(mix(0.05, 0.22, set_wide));
    float rough = 0.10 * (vfxFbm3(q * 4.0 + vec3(0.0, 0.0, clip_seconds), 3.0) - 0.5);
    float light;
    float place;
    float hot;
    if(set_rings <= 0.0)
    {
        /* One blast over the whole clip, with a few weaker ones in its wake. */
        float p = clip_progress;
        float front = 1.15 * far * (1.0 - pow(1.0 - p, 2.4)) / 0.9;
        float d = off + rough - front;
        float x = d / wide;
        float blast = exp(-x * x) * (d > 0.0 ? exp(-1.5 * x * x) : 1.0);
        float wake = d < 0.0 ? exp(3.2 * d) * (0.35 + 0.35 * cos(20.0 * d)) : 0.0;
        float start = exp(-off * off * 9.0) * exp(-9.0 * p) * smoothstep(0.0, 0.04, p);
        light = (2.2 * blast + 0.9 * wake) * mix(1.0, 0.35, p) + 2.0 * start;
        light *= smoothstep(1.0, 0.75, p);
        place = clamp(0.95 * blast + 0.45 * wake + start, 0.0, 1.0);
        hot = 0.7 * exp(-3.0 * x * x) * (1.0 - p) + 0.7 * start;
    }
    else
    {
        /* Rings that keep coming, softer the further they get. */
        float turns = mix(0.8, 3.2, set_rings);
        float wave = 0.5 + 0.5 * cos(6.2831853 * ((off + rough) * turns - 0.55 * u_time));
        float ring = pow(wave, mix(7.0, 1.5, set_wide));
        light = ring * mix(1.7, 0.7, off / far) + 0.10;
        place = clamp(ring * (1.0 - 0.45 * off / far), 0.0, 1.0);
        hot = 0.30 * pow(ring, 4.0) * (1.0 - off / far);
    }
    out_color = clipShow(light * mix(0.25, 1.0, near), place, hot);
}
