name: Scan Sweep
class: shader_field_scan_sweep
category: Shader Field
description: A scanner beam that crosses the plane and leaves a grid glowing behind it
global: color speed brightness size scale detail frequency
user_colors: 1
colors: #33FF88 #FFFFFF
param: zoom
param: contrast
param: hue
param: detail
param: wash
param: density
param: width
slider: wash 0 100 60 pct | Wash: | Soft glow between the bright parts (0 = black there)
slider: density 0 100 50 pct | Density: | How much there is (0 = off)
slider: width 0 100 28 pct | Width | Scan beam width

void spatialMain(out vec4 out_color, in vec2 frag_coord)
{
    vec2 uv = frag_coord / max(u_resolution, vec2(1.0));
    float zoom = max(u_params[0], 0.25);
    float contrast = clamp(u_params[1], 0.35, 2.5) / 2.5;
    float hue = u_params[2];
    float detail = clamp(u_params[3], 0.05, 1.0);
    float wash = clamp(u_params[4], 0.0, 1.0);
    float density = clamp(u_params[5], 0.0, 1.0);
    float width = clamp(u_params[6], 0.0, 1.0);
    float on = smoothstep(0.0, 0.06, density) * smoothstep(0.0, 0.04, width);
    /* How long ago the beam was here: 0 now, 1 just before it comes back. */
    float ago = fract(u_time * 0.38 - uv.x);
    float w = mix(0.02, 0.20, width);
    float ahead = 1.0 - ago;
    float beam = exp(-pow(min(ago, ahead) / w, 2.0) * mix(1.6, 3.2, contrast));
    float after = exp(-ago * mix(9.0, 3.2, wash)) * smoothstep(0.0, 0.10, ahead);
    float lines = mix(3.0, 12.0, density) * zoom * (0.8 + detail);
    vec2 g = 0.5 + 0.5 * cos(6.2831853 * uv * lines);
    float grid = max(g.x, g.y);
    grid *= grid;
    float v = clamp(max(beam, after * (0.15 + 0.75 * grid)), 0.0, 1.0) * on;
    vec3 rgb = vfxHsv2rgb(vec3(0.38 + hue + 0.14 * min(ago, ahead * 4.0), 0.92, 1.0));
    out_color = vec4(mix(rgb, vec3(1.0), 0.65 * beam * beam) * v, 1.0);
}
