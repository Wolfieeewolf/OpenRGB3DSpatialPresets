# The room beats like a heart: two swells of light that close in from the walls

float swell(float s) { return s < 0.0 ? 0.0 : smoothstep(0.0, 0.10, s) * exp(-6.5 * max(s - 0.10, 0.0)); }

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = (p01 - 0.5) * u_shape.xyz;
    float off = length(q) / (0.5 * length(u_shape.xyz));
    float every = mix(1.6, 0.62, set_pace);
    /* A whole number of beats in the clip, so that it can go round. */
    every = clip_length / max(1.0, floor(clip_length / every + 0.5));
    /* It gets faster towards the end when asked to. */
    float t = clip_seconds + set_panic * 0.5 * clip_seconds * clip_seconds / max(clip_length, 0.5);
    float s = fract(t / every) * every - 0.10 * (1.0 - off);
    float beat = swell(s) + 0.65 * swell(s - 0.30 * mix(1.0, 0.75, set_pace));
    float near = clipNear(p01);
    /* Veins that light up with it. */
    float vein = pow(vfxRidge3(q * 2.6 + 3.0, 3.0), 5.0);
    float reach = smoothstep(mix(1.0, 0.1, set_close), 1.05, off + 0.35 * beat * set_close);
    float light = mix(0.12, 1.0, near) * (0.10 + 1.7 * beat * (0.25 + reach) + 1.4 * vein * beat);
    out_color = clipShow(light, clamp(0.12 + 0.75 * beat * (0.45 + reach) , 0.0, 1.0), 0.0);
}
