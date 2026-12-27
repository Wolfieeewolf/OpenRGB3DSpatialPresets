# The walls glow in your colours, in slow clouds or in layers from floor to ceiling

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = p01 * u_shape.xyz;
    float t = u_time * 0.16;
    float up = clamp((p01.y - clip_low.y) / max(clip_high.y - clip_low.y, 1e-3), 0.0, 1.0);
    float cloud = vfxFbm3(q * 1.3 + vec3(t, 0.4 * t, -0.8 * t), 3.0);
    float drift = 0.10 * (vfxNoise3(q * 1.8 + vec3(0.0, 0.0, 1.5 * t)) - 0.5);
    float place = mix(1.9 * (cloud - 0.25), up + drift, set_layers);
    float breath = 1.0 - set_breathe * 0.6 * (0.5 + 0.5 * sin(0.9 * u_time + 2.0 * (q.x + q.z)));
    float light = mix(0.35, 1.0, clipNear(p01)) * breath * (0.25 + 2.2 * cloud * cloud);
    out_color = clipShow(1.3 * light, place, 0.0);
}
