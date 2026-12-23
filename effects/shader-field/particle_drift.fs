name: Particle Drift
class: shader_field_particle_drift
category: Shader Field
description: Glowing dust that floats by at two depths
global: color speed brightness size scale detail frequency
user_colors: 1
colors: #D0E8FF #FFFFFF
param: zoom
param: contrast
param: hue
param: detail
param: wash
param: density
param: size_pts
slider: wash 0 100 50 pct | Wash: | Soft glow between the bright parts (0 = black there)
slider: density 0 100 55 pct | Density: | How much there is (0 = off)
slider: size_pts 0 100 40 pct | Point size: | Soft halo around each particle

void spatialMain(out vec4 out_color, in vec2 frag_coord)
{
    vec2 uv = frag_coord / max(u_resolution, vec2(1.0));
    float zoom = max(u_params[0], 0.25);
    float contrast = clamp(u_params[1], 0.35, 2.5) / 2.5;
    float hue = u_params[2];
    float detail = clamp(u_params[3], 0.05, 1.0);
    float wash = clamp(u_params[4], 0.0, 1.0);
    float density = clamp(u_params[5], 0.0, 1.0);
    float size = clamp(u_params[6], 0.0, 1.0);
    float on = smoothstep(0.0, 0.06, density);
    vec3 lights = vec3(0.0);
    for(int layer = 0; layer < 2; layer++)
    {
        /* The far dust is smaller, slower and dimmer. */
        float far = float(layer);
        vec2 p = (uv - 0.5) * zoom * mix(2.0, 7.0, density) * (0.8 + detail) * (1.0 + 0.6 * far);
        p += u_time * vec2(0.42, 0.20) * (1.0 - 0.5 * far) + 31.0 * far;
        p += 0.35 * vec2(sin(p.y * 0.7 + u_time * 0.30), sin(p.x * 0.6 - u_time * 0.24));
        vec2 cell = floor(p);
        for(int j = -1; j <= 1; j++)
        for(int i = -1; i <= 1; i++)
        {
            vec2 id = cell + vec2(float(i), float(j));
            float h = vfxHash21(id);
            vec2 d = p - id - 0.2 - 0.6 * vec2(vfxHash21(id + 41.0), vfxHash21(id + 83.0));
            float breath = 0.65 + 0.35 * sin(u_time * (0.5 + 0.9 * h) + 40.0 * h);
            float dd = dot(d, d) / mix(0.4, 2.2, size);
            float dot_ = exp(-dd * mix(12.0, 22.0, contrast));
            float halo = exp(-dd * 4.0) * 0.45 * wash;
            vfxAddLight(lights, step(0.30, h) * breath * max(dot_, halo) * (1.0 - 0.45 * far), h);
        }
    }
    vec3 rgb = vfxHsv2rgb(vec3(0.56 + hue + 0.22 * (vfxLightHue(lights) - 0.65), 0.65, 1.0));
    out_color = vec4(mix(rgb, vec3(1.0), 0.5 * lights.x * lights.x) * lights.x * on, 1.0);
}
