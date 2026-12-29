#!/usr/bin/env python3
"""Static smoke checks for OpenRGB3DSpatialPresets content.

Validates FolderVolume / Shader Field headers, bans legacy GLSL, scans for
reserved GLSL identifiers in effect bodies, and does light timeline .fx checks.

Exit 0 on success. --compile-glsl also compiles every shader the way the plugin
does, with Qt's own shader compiler, qsb (part of Qt Shader Tools; --qsb <file>
if it is not on the PATH). That needs the plugin's source for the code around an
effect body: ../OpenRGB3DSpatialPlugin, or --plugin <folder>.
"""

from __future__ import annotations

import argparse
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

# Keys FolderVolume ReadSpec / SpatialShaderCatalog know how to skip or handle.
KNOWN_HEADER_KEYS = {
    "name",
    "description",
    "section",
    "pattern",
    "class",
    "category",
    "finish",
    "param",
    "pattern_key",
    "colors",
    "slider",
    "resolution",
    "rainbow",
    "pattern_label",
    "combo",
    "option",
    "pattern_index",
    "pattern_source",
    "sample",
    "flow",
    "global",
    "audio_preset",
    "audio_media",
    "shader",
    "instances",
    "speed",
    "smoothing",
    "particles",
}

LEGACY_GLSL = re.compile(
    r"\b(texture2D|attribute|varying|gl_FragColor|ftransform|gl_TexCoord)\b"
)

# Reserved / keywords that break as identifiers in Core GLSL.
# Allow layout( as a qualifier.
RESERVED_ID = re.compile(
    r"\b(layout|packed|shared|flat|smooth|noperspective|centroid|patch|buffer|"
    r"atomic_uint|coherent|volatile|restrict|readonly|writeonly|subroutine|"
    r"precise|invariant|attribute|varying|common|partition|active|asm|class|"
    r"union|enum|typedef|template|this|resource|public|private|protected|"
    r"namespace|using|goto|inline|noinline|extern|static|input|output|"
    r"half|fixed|long|short|unsigned|superp|external|interface|filter|sizeof|cast|"
    r"hvec[234]|fvec[234])\b"
)

# Keys the plugin saves for every effect (SpatialEffect3D::SaveSettings plus audio / media /
# pattern settings). A look's slider / combo / pattern_key shares that JSON object, so reusing
# one makes the two settings overwrite each other.
RESERVED_SETTING_KEYS = {
    "speed", "brightness", "frequency", "detail", "size", "scale_value", "scale_inverted",
    "effect_bounds", "intensity", "sharpness", "smoothing", "sampling_resolution",
    "axis_scale_x", "axis_scale_y", "axis_scale_z", "rotation_yaw", "rotation_pitch",
    "rotation_roll", "shear_xy", "shear_xz", "shear_yz", "volume_shape", "colors", "fps",
    "path_axis", "band_thickness", "edge_fade", "instance_count", "plane", "surface_mask",
    "offset_x", "offset_y", "offset_z", "reference_mode", "custom_ref_x", "custom_ref_y",
    "custom_ref_z", "room_output_role", "room_relay_light", "room_emitter_controllers",
    "room_receiver_controllers", "stratum_layout_mode", "stratum_band_speed_pct",
    "stratum_band_tight_pct", "stratum_band_phase_deg", "stratum_band_motion_kind",
    "stratum_band_motion_rate", "strip_cmap_on", "strip_cmap_kernel", "strip_cmap_rep",
    "strip_cmap_unfold", "strip_cmap_dir", "strip_cmap_color_from", "media_path",
    "audio_smoothing", "low_hz", "high_hz", "falloff", "peak_boost",
    "register_role", "pulse_color_mode", "beat_wave_mode", "wave_spread", "wave_decay",
    "listen_keyboard", "listen_mouse", "listen_gamepad", "press_starts", "repeat_rate_deci_hz",
}


def check_setting_keys(header: dict[str, list[str]], path: Path, issues: list[str]) -> None:
    seen: set[str] = set()
    for kind in ("slider", "combo", "pattern_key"):
        for value in header.get(kind, []):
            name = value.split("|")[0].split()
            if not name:
                continue
            key = name[0]
            if key in RESERVED_SETTING_KEYS:
                issues.append(f"{path}: {kind} '{key}' clashes with a built-in setting key")
            if key in seen:
                issues.append(f"{path}: setting key '{key}' is used twice")
            seen.add(key)


def check_shown_when(header: dict[str, list[str]], path: Path, issues: list[str]) -> None:
    """`@chooser:0,2` on a slider / combo / global name: the chooser must exist, the entries must be numbers."""
    choosers = {v.split("|")[0].split()[0] for v in header.get("combo", []) if v.split("|")[0].split()}
    choosers |= set(header.get("pattern_key", []))
    for kind in ("slider", "combo", "global"):
        for value in header.get(kind, []):
            for word in value.split("|")[0].split():
                if "@" not in word:
                    continue
                m = re.fullmatch(r"\w*@(\w+):\d+(,\d+)*", word)
                if not m:
                    issues.append(f"{path}: '{word}' should read @chooser:0,2")
                elif m.group(1) not in choosers:
                    issues.append(f"{path}: '{word}' names no combo or pattern_key")


FINISH_VALUES = {
    "depth",
    "hex",
    "atlas",
    "surface",
    "rgb",
    "audio",
    "light",
}

# FolderVolume categories under effects/.
VOLUME_FOLDERS = ("volume", "audio", "media", "reactive", "ambilight")
EFFECTS = ROOT / "effects"
ACTION_EDITOR = ROOT / "action-editor"
TRIGGERS = ROOT / "triggers"
MOVIE_SYNC = ROOT / "movie-sync"


def split_fs_header_body(text: str) -> tuple[dict[str, list[str]], str, list[str]]:
    """Return (header_map key->values, body, parse_errors)."""
    header: dict[str, list[str]] = {}
    errors: list[str] = []
    lines = text.splitlines()
    body_start = 0
    for i, line in enumerate(lines):
        trimmed = line.strip()
        if not trimmed or trimmed.startswith("#"):
            continue
        colon = trimmed.find(":")
        if colon <= 0:
            body_start = i
            break
        key = trimmed[:colon].strip()
        val = trimmed[colon + 1 :].strip()
        if key not in KNOWN_HEADER_KEYS:
            errors.append(f"unknown header key '{key}' (the plugin ignores it)")
            body_start = i
            break
        header.setdefault(key, []).append(val)
    else:
        body_start = len(lines)
    body = "\n".join(lines[body_start:]) + ("\n" if body_start < len(lines) else "")
    return header, body, errors


def strip_glsl_comments(code: str) -> str:
    code = re.sub(r"/\*.*?\*/", "", code, flags=re.S)
    code = re.sub(r"//.*?$", "", code, flags=re.M)
    return code


def check_reserved_ids(body: str, path: Path, issues: list[str]) -> None:
    code = strip_glsl_comments(body)
    for m in RESERVED_ID.finditer(code):
        word = m.group(1)
        after = code[m.end() : m.end() + 1]
        if word == "layout" and after == "(":
            continue
        # Approximate line number
        line_no = code[: m.start()].count("\n") + 1
        issues.append(f"{path}: reserved GLSL identifier '{word}' near body line {line_no}")


def resolve_shader_body(path: Path, header: dict[str, list[str]], body: str) -> str:
    """If header has shader: <id>, load that sibling .fs body (bass-punch → audio-pulse)."""
    overrides = header.get("shader") or []
    if not overrides:
        return body
    sid = overrides[0].strip()
    if not sid:
        return body
    for folder in VOLUME_FOLDERS:
        cand = EFFECTS / folder / f"{sid}.fs"
        if cand.is_file():
            _, obody, _ = split_fs_header_body(cand.read_text(encoding="utf-8"))
            return obody
    return body


def check_volume_fs(path: Path, issues: list[str]) -> None:
    text = path.read_text(encoding="utf-8")
    header, body, errs = split_fs_header_body(text)
    for e in errs:
        issues.append(f"{path}: {e}")
    if "class" not in header:
        issues.append(f"{path}: missing class:")
    if "finish" not in header:
        issues.append(f"{path}: missing finish:")
    else:
        for f in header["finish"]:
            if f not in FINISH_VALUES:
                issues.append(f"{path}: unknown finish: {f}")
    check_setting_keys(header, path, issues)
    check_shown_when(header, path, issues)
    body = resolve_shader_body(path, header, body)
    if "volumeMain" not in body:
        issues.append(f"{path}: body missing volumeMain")
    if LEGACY_GLSL.search(body):
        issues.append(f"{path}: legacy GLSL token in body ({LEGACY_GLSL.search(body).group(1)})")
    check_reserved_ids(body, path, issues)


def check_kernels(folder: Path, issues: list[str]) -> int:
    """Pattern kernels: a name, colours and a number of its own each."""
    taken: dict[str, Path] = {}
    paths = sorted(folder.glob("*.kernel"))
    for path in paths:
        text = path.read_text(encoding="utf-8")
        for key in ("name", "index", "colors"):
            if not re.search(rf"^{key}:\s*\S", text, re.M):
                issues.append(f"{path}: missing {key}:")
        index = re.search(r"^index:\s*(\d+)", text, re.M)
        if index and index.group(1) in taken:
            issues.append(f"{path}: index {index.group(1)} is also in {taken[index.group(1)].name}")
        elif index:
            taken[index.group(1)] = path
        code = "\n".join(line for line in text.splitlines() if not KERNEL_HEADER.match(line))
        if not re.search(r"\bk\s*=", code):
            issues.append(f"{path}: never sets k")
        check_reserved_ids(code, path, issues)
    return len(paths)


def check_shader_field_fs(path: Path, issues: list[str]) -> None:
    text = path.read_text(encoding="utf-8")
    header, body, errs = split_fs_header_body(text)
    for e in errs:
        issues.append(f"{path}: {e}")
    if "spatialMain" not in body:
        issues.append(f"{path}: body missing spatialMain")
    if LEGACY_GLSL.search(body):
        issues.append(f"{path}: legacy GLSL token in body ({LEGACY_GLSL.search(body).group(1)})")
    check_reserved_ids(body, path, issues)


def toolbox_shaders() -> dict[str, Path]:
    return {path.stem: path for path in (ACTION_EDITOR / "toolbox").rglob("*.fs")}


def fx_sliders(path: Path) -> list[str]:
    return re.findall(r"^slider:\s*([a-z0-9_]+)", path.read_text(encoding="utf-8"), re.M)


def check_action(path: Path, issues: list[str]) -> None:
    """A finished action: it loads, and every effect and slider it uses is there."""
    text = "\n".join(line for line in path.read_text(encoding="utf-8").splitlines() if not line.strip().startswith("//"))
    try:
        pack = json.loads(text)
    except ValueError as e:
        issues.append(f"{path}: {e}")
        return
    toolbox = {fx.stem: fx for fx in (ACTION_EDITOR / "toolbox").rglob("*.fx")}
    for track in pack.get("tracks", []):
        for clip in track.get("clips", []):
            effect = clip.get("effect", "")
            if effect not in toolbox:
                issues.append(f"{path}: no effect '{effect}' in the toolbox")
                continue
            for key in clip.get("settings", {}):
                if key not in fx_sliders(toolbox[effect]):
                    issues.append(f"{path}: {effect} has no slider '{key}'")


def check_fx(path: Path, issues: list[str]) -> None:
    text = path.read_text(encoding="utf-8")
    if not re.search(r"^name:\s*\S", text, re.M):
        issues.append(f"{path}: missing name:")
    shader = re.search(r"^shader:\s*(\S+)\s*$", text, re.M)
    if shader and shader.group(1) not in toolbox_shaders():
        issues.append(f"{path}: no {shader.group(1)}.fs in the toolbox")
    if shader and "# Effect" in text:
        issues.append(f"{path}: an effect with a shader has no script")
    if not shader and "paint" not in text and not path.name.startswith("media_"):
        issues.append(f"{path}: no effect body markers (paint/off)")
    for line in re.findall(r"^slider:\s*(.*)$", text, re.M):
        if not re.fullmatch(r"[a-z][a-z0-9_]* \d+ \| [^|]+ \| [^|]+", line):
            issues.append(f"{path}: slider is 'key start | Label | what it does': {line}")
    if shader and shader.group(1) in toolbox_shaders():
        used = set(re.findall(r"\bset_([a-z0-9_]+)", toolbox_shaders()[shader.group(1)].read_text(encoding="utf-8")))
        if used != set(fx_sliders(path)):
            issues.append(f"{path}: its sliders and the set_ names in {shader.group(1)}.fs differ")
    # Bare epoch as hash_byte 2nd arg (should be epoch*period like twinkle)
    for m in re.finditer(r"hash_byte\s*\(([^)]*)\)", text):
        args = [a.strip() for a in m.group(1).split(",")]
        if len(args) >= 2 and re.fullmatch(r"epoch", args[1]):
            issues.append(
                f"{path}: hash_byte 2nd arg is bare 'epoch' - use epoch*period (see twinkle.fx)"
            )


# What the plugin puts first: kShaderPrefix in its shared/gpu/GpuSupport.cpp.
GLSL_START = """#version 440
#extension GL_EXT_control_flow_attributes : enable
#define KEEP_LOOP [[dont_unroll]]
#define UNIFORMS(slot) layout(std140, binding = slot) uniform
#define TEXTURE(slot) layout(binding = slot) uniform
"""

KERNEL_HEADER = re.compile(r"^\s*#|^(name|index|colors):")
GLSL_INCLUDE = re.compile(r'^#include "([^"]+)"$', re.M)


def plugin_glsl(plugin: Path, name: str) -> str:
    """One of the shader files the plugin puts round an effect body, with what it includes."""
    folder = plugin / "resources" / "shaders"
    path = folder / "effects" / name
    if not path.is_file():
        path = folder / name
    return GLSL_INCLUDE.sub(lambda m: plugin_glsl(plugin, m.group(1)), path.read_text(encoding="utf-8"))


def wrapped(plugin: Path, body: str, last: str, swarm: bool) -> list[str]:
    """The shaders the plugin makes of a body: see GpuField::SetBody."""
    start = "".join(plugin_glsl(plugin, n) for n in ("points.glsl", "field.glsl", "vfx.glsl")) + body + "\n"
    if "particleMain(" not in body:
        return [GLSL_START + start + plugin_glsl(plugin, last)]
    return [
        GLSL_START + "#define PARTICLES\n" + ("#define SWARM 3\n" if swarm else "") + start + plugin_glsl(plugin, last),
        GLSL_START + start + plugin_glsl(plugin, "particles.glsl"),
    ]


def with_kernel(plugin: Path, kernel: Path, body: str) -> str:
    """A pattern kernel as the plugin puts it in front of a volumeMain: see SpatialPatternKernelShader."""
    lines = [line for line in kernel.read_text(encoding="utf-8").splitlines() if not KERNEL_HEADER.match(line)]
    return plugin_glsl(plugin, "kernel.glsl").replace("\nKERNEL\n", "\n" + "\n".join(lines) + "\n") + body


def first_glsl_error(text: str) -> str:
    lines = [line.strip() for line in text.splitlines() if line.strip()]
    return next((line for line in lines if "error" in line.lower() and ":" in line), lines[0] if lines else "unknown")


def compile_glsl(issues: list[str], qsb: str, plugin: Path) -> None:
    if not shutil.which(qsb):
        issues.append(f"--compile-glsl: '{qsb}' not found (Qt Shader Tools; use --qsb)")
        return
    try:
        plugin_glsl(plugin, "vfx.glsl")
    except OSError as e:
        issues.append(f"--compile-glsl: plugin source not found (use --plugin): {e}")
        return

    jobs = [(path, "volume.glsl") for f in VOLUME_FOLDERS for path in sorted((EFFECTS / f).glob("*.fs"))]
    jobs += [(path, "screen.glsl") for path in sorted((EFFECTS / "shader-field").glob("*.fs"))]
    jobs += [(path, "clip.glsl") for path in sorted(toolbox_shaders().values())]
    kernels = sorted((EFFECTS / "patterns").glob("*.kernel"))
    jobs += [(path, "volume.glsl") for path in kernels]
    with tempfile.TemporaryDirectory() as folder:

        def compile_one(number: int, path: Path, last: str) -> list[str]:
            header: dict[str, list[str]] = {}
            if path.suffix == ".kernel":
                body = with_kernel(plugin, path, plugin_glsl(plugin, "pattern_color.glsl"))
            else:
                header, body, _ = split_fs_header_body(path.read_text(encoding="utf-8"))
                body = resolve_shader_body(path, header, body)
                if last == "clip.glsl":
                    names = sorted(set(re.findall(r"\bset_[a-z0-9_]+", body)))
                    body = plugin_glsl(plugin, last) + "".join(f"#define {n} u_params[{12 + i}]\n" for i, n in enumerate(names)) + body
                    last = "volume.glsl"
                if "pattern_source" in header:
                    body = with_kernel(plugin, kernels[0], body)
            found = []
            for part, frag in enumerate(wrapped(plugin, body, last, "particles" in header)):
                source = Path(folder) / f"{number}-{part}.frag"
                source.write_text(frag, encoding="utf-8")
                run = subprocess.run(
                    [qsb, "--hlsl", "50", "--msl", "20", "-o", f"{source}.qsb", str(source)],
                    capture_output=True, text=True, encoding="utf-8", errors="replace",
                )
                if run.returncode:
                    found.append(f"{path}: GLSL compile failed: {first_glsl_error(run.stderr + run.stdout)}")
            return found

        with ThreadPoolExecutor(max_workers=max(1, (os.cpu_count() or 2) // 2)) as pool:
            for found in pool.map(compile_one, range(len(jobs)), *zip(*jobs)):
                issues.extend(found)


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--compile-glsl", action="store_true", help="Also compile every shader with qsb")
    ap.add_argument("--qsb", default="qsb", help="Qt's shader compiler, if it is not on the PATH")
    ap.add_argument(
        "--plugin",
        type=Path,
        default=ROOT.parent / "OpenRGB3DSpatialPlugin",
        help="OpenRGB3DSpatialPlugin source folder (for the code around an effect body)",
    )
    args = ap.parse_args()
    issues: list[str] = []

    if not EFFECTS.is_dir():
        issues.append(f"missing folder {EFFECTS}")

    for folder in VOLUME_FOLDERS:
        d = EFFECTS / folder
        if not d.is_dir():
            issues.append(f"missing folder {d}")
            continue
        for path in sorted(d.glob("*.fs")):
            check_volume_fs(path, issues)

    sf = EFFECTS / "shader-field"
    if sf.is_dir():
        for path in sorted(sf.glob("*.fs")):
            check_shader_field_fs(path, issues)

    n_kernel = check_kernels(EFFECTS / "patterns", issues)

    toolbox = ACTION_EDITOR / "toolbox"
    if toolbox.is_dir():
        for path in sorted(toolbox.rglob("*.fx")):
            check_fx(path, issues)
    else:
        issues.append(f"missing folder {toolbox}")

    trigger_effects = TRIGGERS / "effects"
    if not trigger_effects.is_dir():
        issues.append(f"missing folder {trigger_effects}")

    movie_effects = MOVIE_SYNC / "effects"
    if not movie_effects.is_dir():
        issues.append(f"missing folder {movie_effects}")

    for path in sorted([*trigger_effects.rglob("*.action.json"), *movie_effects.rglob("*.action.json")]):
        check_action(path, issues)

    if args.compile_glsl:
        compile_glsl(issues, args.qsb, args.plugin)

    if issues:
        print(f"FAIL ({len(issues)} issue(s)):")
        for i in issues:
            print(f"  - {i}")
        return 1

    n_vol = sum(len(list((EFFECTS / f).glob("*.fs"))) for f in VOLUME_FOLDERS if (EFFECTS / f).is_dir())
    n_sf = len(list(sf.glob("*.fs"))) if sf.is_dir() else 0
    n_fx = len(list(toolbox.rglob("*.fx"))) if toolbox.is_dir() else 0
    n_trig = len(list(trigger_effects.rglob("*.action.json"))) if trigger_effects.is_dir() else 0
    n_movie = len(list(movie_effects.rglob("*.action.json"))) if movie_effects.is_dir() else 0
    print(
        f"OK: {n_vol} volume/audio/media/reactive .fs, {n_sf} shader-field .fs, "
        f"{n_kernel} pattern kernels, "
        f"{n_fx} action-editor .fx, {n_trig} trigger actions, {n_movie} movie-sync looks"
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
