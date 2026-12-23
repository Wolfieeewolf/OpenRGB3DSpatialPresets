name: Noise Contour
class: shader_field_noise_contour
category: Shader Field
description: Glowing height lines of a landscape that slowly changes
global: color speed brightness size scale detail frequency
user_colors: 1
colors: #40E0FF #FFFFFF
param: zoom
param: contrast
param: hue
param: detail
param: wash
param: density
param: bands
slider: wash 0 100 60 pct | Wash: | Soft glow between the bright parts (0 = black there)
slider: density 0 100 50 pct | Density: | How much there is (0 = off)
slider: bands 0 100 55 pct | Bands | Contour count (0 = off)

void spatialMain(out vec4 out_color, in vec2 frag_coord)
{
    vec2 uv = frag_coord / max(u_resolution, vec2(1.0));
    float zoom = max(u_params[0], 0.25);
    float contrast = clamp(u_params[1], 0.35, 2.5) / 2.5;
    float hue = u_params[2];
    float detail = clamp(u_params[3], 0.05, 1.0);
    float wash = clamp(u_params[4], 0.0, 1.0);
    float density = clamp(u_params[5], 0.0, 1.0);
    float bands = clamp(u_params[6], 0.0, 1.0);
    float on = smoothstep(0.0, 0.06, density) * smoothstep(0.0, 0.06, bands);
    vec2 p = (uv - 0.5) * 1.8 * zoom * mix(0.5, 2.0, density) * (1.0 + 0.6 * detail);
    float land = vfxFbm3(vec3(p + u_time * vec2(0.05, 0.03), u_time * 0.13), 2.0);
    float height = land * mix(3.0, 14.0, bands) - u_time * 0.25;
    float line = 0.5 + 0.5 * cos(6.2831853 * height);
    float thin = pow(line, mix(2.0, 5.0, contrast));
    float v = clamp(thin + wash * 0.30 * line + wash * 0.10, 0.0, 1.0) * on;
    vec3 rgb = mix(vfxHsv2rgb(vec3(0.86 + hue, 0.95, 1.0)), vfxHsv2rgb(vec3(0.50 + hue, 0.95, 1.0)),
                   smoothstep(0.28, 0.72, land));
    out_color = vec4(rgb * v, 1.0);
}
