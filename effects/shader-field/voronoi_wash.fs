name: Voronoi Wash
class: shader_field_voronoi_wash
category: Shader Field
description: Stained glass: soft panes in a moving bright frame
global: color speed brightness size scale detail frequency
user_colors: 1
colors: #40E0FF #FFFFFF
param: zoom
param: contrast
param: hue
param: detail
param: wash
param: density
param: scale
slider: wash 0 100 60 pct | Wash: | Soft glow between the bright parts (0 = black there)
slider: density 0 100 50 pct | Density: | How much there is (0 = off)
slider: scale 0 100 50 pct | Scale | Cell size (0 = off)

void spatialMain(out vec4 out_color, in vec2 frag_coord)
{
    vec2 uv = frag_coord / max(u_resolution, vec2(1.0));
    float zoom = max(u_params[0], 0.25);
    float contrast = clamp(u_params[1], 0.35, 2.5) / 2.5;
    float hue = u_params[2];
    float detail = clamp(u_params[3], 0.05, 1.0);
    float wash = clamp(u_params[4], 0.0, 1.0);
    float density = clamp(u_params[5], 0.0, 1.0);
    float scale = clamp(u_params[6], 0.0, 1.0);
    float on = smoothstep(0.0, 0.06, density) * smoothstep(0.0, 0.06, scale);
    vec2 p = (uv - 0.5) * 3.2 * zoom * mix(0.35, 2.2, density) * mix(2.0, 0.6, scale) * (0.8 + detail);
    p += 0.25 * vec2(sin(u_time * 0.31), cos(u_time * 0.24));
    vec2 cell = floor(p);
    float near = 8.0;
    float next = 8.0;
    float place = 0.0;
    float total = 0.0;
    for(int j = -1; j <= 1; j++)
    for(int i = -1; i <= 1; i++)
    {
        vec2 id = cell + vec2(float(i), float(j));
        vec2 h = vec2(vfxHash21(id), vfxHash21(id + 57.0));
        float d = length(id + 0.5 + 0.38 * sin(u_time * 0.55 + 6.2831853 * h) - p);
        next = min(next, max(d, near));
        near = min(near, d);
        float w = exp(-d * 16.0);
        place += w * h.x;
        total += w;
    }
    place /= total;
    float frame = 1.0 - smoothstep(0.0, mix(0.30, 0.16, contrast), next - near);
    float pane = wash * (0.25 + 0.55 * place) * (1.0 - 0.6 * near);
    vec3 glass = vfxHsv2rgb(vec3(hue + 0.55 * place + 0.10 * near, 0.95, 1.0));
    vec3 lead = vfxHsv2rgb(vec3(hue + 0.55 * place + 0.08, 0.45, 1.0));
    out_color = vec4(mix(glass * pane, lead, frame * 0.9) * on, 1.0);
}
