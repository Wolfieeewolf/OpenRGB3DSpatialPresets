# The whole room lights up at once and fades, soft enough for the eyes

void volumeMain(out vec4 out_color, in vec3 p01)
{
    float p = clip_progress;
    vec3 q = (p01 - 0.5) * u_shape.xyz;
    float off = length(q) / (0.5 * length(u_shape.xyz));
    /* It starts in the middle and is everywhere a moment later. */
    float s = p - 0.05 * off;
    float light = smoothstep(0.0, 0.08, s) * exp(-mix(7.0, 1.6, set_glow) * max(s - 0.08, 0.0)) * smoothstep(1.0, 0.70, p);
    float shimmer = 0.80 + 0.40 * vfxNoise3(q * 3.0 + vec3(0.0, 0.0, 2.0 * p));
    out_color = clipShow(3.2 * light * mix(1.0, shimmer, min(3.0 * p, 1.0)), clamp(light * 1.1, 0.0, 1.0), set_white * light);
}
