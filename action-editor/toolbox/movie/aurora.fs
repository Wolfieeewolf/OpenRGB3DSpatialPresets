# Curtains of light that hang under the ceiling and wander round the walls

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = p01 * u_shape.xyz;
    float t = u_time * 0.28;
    float up = clamp((p01.y - clip_low.y) / max(clip_high.y - clip_low.y, 1e-3), 0.0, 1.0);
    vec3 sum = vec3(0.0);
    /* Each curtain is a folded sheet; you see its foot bright and its rays fade upwards. */
    KEEP_LOOP for(int i = 0; i < 3; ++i)
    {
        float n = float(i);
        vec3 at = q * mix(1.0, 1.7, set_folds) + vec3(5.3 * n, 0.0, 9.1 * n);
        float fold = vfxNoise3(vec3(at.x + 0.5 * t, 0.15 * at.y, at.z - 0.35 * t) + 2.0 * n);
        fold += 0.35 * (vfxNoise3(vec3(at.x * 2.3 - t, 0.3 * at.y, at.z * 2.3 + 0.8 * t)) - 0.5);
        float sheet = exp(-pow((fold - 0.5) / 0.13, 2.0));
        float rays = 0.45 + 0.75 * vfxNoise3(vec3(at.x * 7.0 + 1.6 * t, 0.4 * at.y, at.z * 7.0 - 1.1 * t));
        float foot = mix(0.55, -0.05, set_deep) + 0.16 * (vfxNoise3(vec3(at.xz * 1.2, 0.7 * t + n)) - 0.5) + 0.10 * n;
        float hang = smoothstep(foot - 0.06, foot + 0.06, up) * mix(1.0, 0.30, smoothstep(foot, 1.1, up));
        vfxAddLight(sum, 0.95 * sheet * rays * hang, clamp(1.15 * (up - foot) + 0.10 * n + 0.25 * (rays - 0.8), 0.0, 1.0));
    }
    float near = clipNear(p01);
    float sky = 0.16 * set_room * near * (0.4 + vfxNoise3(q * 1.3 + vec3(0.0, 0.0, t)));
    float light = 1.7 * sum.x * mix(0.25, 1.0, near) + sky;
    float own = 1.7 * sum.x * mix(0.25, 1.0, near) / max(light, 1e-4);
    out_color = clipShow(light, mix(0.15 + 0.6 * up, vfxLightHue(sum), own), 0.12 * sum.x);
}
