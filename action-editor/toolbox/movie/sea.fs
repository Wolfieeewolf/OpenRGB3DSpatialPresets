# The open sea round you: waves that roll below, the sky above

void volumeMain(out vec4 out_color, in vec3 p01)
{
    vec3 q = p01 * u_shape.xyz;
    float t = u_time * 0.7;
    float up = (p01.y - clip_low.y) / max(clip_high.y - clip_low.y, 1e-3);
    vec3 way = normalize(clip_way * vec3(1.0, 0.0, 1.0) + vec3(0.0, 0.0, 1e-3));
    /* Long swells with smaller waves on top of them. */
    float along = dot(q, way);
    float swell = 0.5 + 0.5 * sin(4.2 * along - 1.3 * t + 1.6 * vfxNoise3(q * 0.9));
    float chop = vfxFbm3(vec3(q.x * 4.0, 0.5 * t, q.z * 4.0) - way * 0.8 * t, 3.0);
    float top = 0.30 + mix(0.05, 0.42, set_swell) * (swell * swell + 0.35 * (chop - 0.5));
    float depth = top - up;
    float water = smoothstep(-0.03, 0.05, depth);
    float near = clipNear(p01);
    float crest = exp(-pow(depth / 0.05, 2.0)) * smoothstep(0.45, 0.95, swell);
    float glint = pow(vfxNoise3(vec3(q.x * 13.0, 0.9 * t, q.z * 13.0) - way * 1.6 * t), 5.0) * exp(-4.0 * max(depth, 0.0));
    float sea = water * (0.22 + 0.55 * chop * (0.4 + 0.6 * swell) + 1.1 * crest + 1.6 * glint);
    float cloud = smoothstep(0.40, 0.80, vfxFbm3(q * 1.7 + vec3(0.06, 0.0, 0.04) * u_time, 3.0));
    float sky = set_sky * (1.0 - water) * (0.30 + 0.45 * cloud + 0.5 * exp(-9.0 * max(up - top, 0.0)));
    float light = mix(0.20, 1.0, near) * (sea + sky);
    /* The first half of the colours is water, the rest sky. */
    float place = mix(clamp(0.05 + 0.30 * chop + 0.25 * crest + 0.2 * glint, 0.0, 0.48), clamp(0.55 + 0.45 * up + 0.12 * (cloud - 0.5), 0.52, 1.0), 1.0 - water);
    out_color = clipShow(1.35 * light, place, near * water * clamp(0.6 * crest + 1.4 * glint, 0.0, 0.8));
}
