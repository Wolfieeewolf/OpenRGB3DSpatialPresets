# Fog that creeps over the floor and climbs the walls

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = p01 * u_shape.xyz;
    float t = u_time * mix(0.10, 0.45, set_wind);
    float up = clamp((p01.y - clip_low.y) / max(clip_high.y - clip_low.y, 1e-3), 0.0, 1.0);
    vec3 roll = q * 1.7 - clip_way * vec3(1.0, 0.3, 1.0) * t;
    roll += 0.8 * vec3(vfxNoise3(roll + vec3(0.0, t, 1.7)), vfxNoise3(roll + vec3(2.1, 0.7 * t, 0.0)), vfxNoise3(roll + vec3(0.5 * t, 4.3, 0.0))) - 0.4;
    float puff = vfxFbm3(roll, 4.0);
    float top = mix(0.12, 1.15, set_high) + 0.35 * (vfxNoise3(vec3(q.x, 0.4 * t, q.z) * 1.8) - 0.5);
    float body = smoothstep(top + 0.25, top - 0.25, up) * smoothstep(0.22, 0.62, puff);
    /* Something glows inside it, now here, now there. */
    float lamp = smoothstep(0.55, 0.85, vfxNoise3(q * 1.1 + vec3(0.0, 0.0, 0.22 * u_time)));
    float light = mix(0.30, 1.0, clipNear(p01)) * body * (1.5 + 4.0 * set_glow * lamp);
    out_color = clipShow(light, clamp(0.10 + 0.55 * puff * body + 0.45 * set_glow * lamp, 0.0, 1.0), 0.15 * set_glow * lamp * body);
}
