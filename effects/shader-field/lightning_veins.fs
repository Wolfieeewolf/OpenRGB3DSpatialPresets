name: Lightning Veins
class: shader_field_lightning_veins
category: Shader Field
description: Forked bolts that strike down the plane and glow out
global: color speed brightness size scale detail frequency
user_colors: 1
colors: #AACCFF #FFFFFF
param: zoom
param: contrast
param: hue
param: detail
param: wash
param: density
param: branches
slider: wash 0 100 45 pct | Wash: | Soft glow between the bright parts (0 = black there)
slider: density 0 100 50 pct | Density: | How much there is (0 = off)
slider: branches 0 100 40 pct | Branches | Side-fork amount

void spatialMain(out vec4 out_color, in vec2 frag_coord)
{
    vec2 uv = frag_coord / max(u_resolution, vec2(1.0));
    float zoom = max(u_params[0], 0.25);
    float contrast = clamp(u_params[1], 0.35, 2.5) / 2.5;
    float hue = u_params[2];
    float detail = clamp(u_params[3], 0.05, 1.0);
    float wash = clamp(u_params[4], 0.0, 1.0);
    float density = clamp(u_params[5], 0.0, 1.0);
    float branches = clamp(u_params[6], 0.0, 1.0);
    float on = smoothstep(0.0, 0.06, density);
    float core = 0.0;
    float glow = 0.0;
    for(int i = 0; i < 3; i++)
    {
        float fi = float(i);
        float clock = u_time * (0.42 + 0.06 * fi) + fi * 0.37;
        float seed = floor(clock) * 5.0 + fi;
        float life = fract(clock);
        /* Runs down fast, then glows out slowly: no strobe. */
        float front = 1.0 - life * 9.0;
        float shown = smoothstep(front - 0.15, front + 0.15, uv.y) * smoothstep(1.0, 0.12, life) * smoothstep(0.0, 0.04, life);
        shown *= smoothstep(fi - 0.4, fi + 0.6, density * 4.5);
        float root = 0.12 + 0.76 * vfxHash11(seed + 0.3);
        float bend = (vfxFbm3(vec3(uv.y * (2.6 + 3.0 * detail), seed, u_time * 0.15), 3.0) - 0.5) * 0.75;
        float x = (uv.x - root - bend) * zoom;
        float d = abs(x);
        core = max(core, shown * exp(-d * mix(26.0, 48.0, contrast)));
        glow = max(glow, shown * exp(-d * 9.0));
        /* Forks leave the bolt part way down and thin out. */
        for(int k = 0; k < 2; k++)
        {
            float fk = float(k);
            float from = 0.85 - 0.35 * fk - 0.15 * vfxHash11(seed + 1.7 + fk);
            float down = max(from - uv.y, 0.0);
            float way = (fk < 0.5) ? 1.0 : -1.0;
            float wiggle = (vfxNoise3(vec3(uv.y * 9.0, seed + 11.0 + fk, 0.0)) - 0.5) * 0.12;
            float fork = abs(x - way * down * 0.75 - wiggle * smoothstep(0.0, 0.1, down));
            float lit = shown * smoothstep(0.0, 0.7, branches) * smoothstep(from + 0.02, from - 0.04, uv.y) * exp(-2.2 * down);
            core = max(core, 0.9 * lit * exp(-fork * mix(30.0, 52.0, contrast)));
            glow = max(glow, 0.7 * lit * exp(-fork * 11.0));
        }
    }
    float v = clamp(core + glow * (0.15 + 0.80 * wash), 0.0, 1.0) * on;
    vec3 rgb = mix(vfxHsv2rgb(vec3(0.62 + hue, 0.80, 1.0)), vec3(0.92, 0.96, 1.0), 0.85 * core);
    out_color = vec4(rgb * v, 1.0);
}
