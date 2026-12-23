name: Fog Drift
class: shader_field_fog_drift
category: Shader Field
description: Banks of fog that roll past and fold into each other
global: color speed brightness size scale detail frequency
user_colors: 1
colors: #40E0FF #FFFFFF
param: zoom
param: contrast
param: hue
param: detail
param: wash
param: density
slider: wash 0 100 60 pct | Wash: | Soft glow between the bright parts (0 = black there)
slider: density 0 100 50 pct | Density: | How much there is (0 = off)

void spatialMain(out vec4 out_color, in vec2 frag_coord)
{
    vec2 uv = frag_coord / max(u_resolution, vec2(1.0));
    float zoom = max(u_params[0], 0.25);
    float contrast = clamp(u_params[1], 0.35, 2.5) / 2.5;
    float hue = u_params[2];
    float detail = clamp(u_params[3], 0.05, 1.0);
    float wash = clamp(u_params[4], 0.0, 1.0);
    float density = clamp(u_params[5], 0.0, 1.0);
    float on = smoothstep(0.0, 0.06, density);
    vec2 p = (uv - 0.5) * zoom * mix(0.8, 3.4, density) * (1.0 + detail);
    float t = u_time * 0.22;
    /* The fog is pushed about by slower fog. */
    vec2 push = vec2(vfxNoise3(vec3(p * 0.9, t)), vfxNoise3(vec3(p * 0.9 + 19.0, t))) - 0.5;
    float fog = vfxFbm3(vec3(p * 1.3 + push * 1.6 + vec2(-t * 1.6, t * 0.5), t * 0.7), 4.0);
    float bank = smoothstep(0.34, mix(0.78, 0.62, contrast), fog);
    float v = mix(bank * bank, 0.10 + 0.90 * bank, wash) * on;
    vec3 deep = vfxHsv2rgb(vec3(0.62 + hue, 0.85, 0.9));
    vec3 light = vfxHsv2rgb(vec3(0.52 + hue, 0.35, 1.0));
    out_color = vec4(mix(deep, light, bank * (0.6 + 0.8 * push.x)) * v, 1.0);
}
