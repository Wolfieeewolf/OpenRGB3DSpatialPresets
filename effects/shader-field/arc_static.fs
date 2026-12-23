name: Arc Static
class: shader_field_arc_static
category: Shader Field
description: Electric arcs that wander over the plane and strike again somewhere else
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
    /* 0 fades out instead of switching off. */
    float on = smoothstep(0.0, 0.06, density);
    vec2 p = (uv - 0.5) * 2.0 * zoom;
    float glow = 0.0;
    float core = 0.0;
    for(int i = 0; i < 4; i++)
    {
        float fi = float(i);
        /* Each arc lives for a while, then strikes at another place and angle. */
        float clock = u_time * (0.40 + 0.07 * fi) + fi * 0.27;
        float seed = floor(clock) * 7.0 + fi;
        float life = sin(3.14159265 * fract(clock));
        float ang = 6.2831853 * vfxHash11(seed + 0.3);
        vec2 dir = vec2(cos(ang), sin(ang));
        float along = dot(p, dir);
        float across = dot(p, vec2(-dir.y, dir.x)) - (vfxHash11(seed + 0.7) - 0.5) * 1.4;
        across += (vfxFbm3(vec3(along * (1.6 + 2.0 * detail), seed, u_time * 0.9), 3.0) - 0.5) * 1.1;
        float shown = life * life * smoothstep(fi - 0.5, fi + 0.5, density * 6.0);
        float d = abs(across);
        core = max(core, shown * exp(-d * d * mix(40.0, 110.0, contrast)));
        glow = max(glow, shown * exp(-d * mix(5.0, 7.0, contrast)));
    }
    float v = clamp(core + glow * (0.15 + 0.75 * wash), 0.0, 1.0) * on;
    vec3 rgb = mix(vfxHsv2rgb(vec3(0.58 + hue, 0.85, 1.0)), vec3(1.0), 0.7 * core);
    out_color = vec4(rgb * v, 1.0);
}
