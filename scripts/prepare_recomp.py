#!/usr/bin/env python3
"""Prepara work/recomp: a cópia do ps2-native-recomp que o port usa, com as correções deste projeto.

1. Copia upstream/ps2-native-recomp (o submódulo, fixado no commit de game/game.json) para
   work/recomp, sem a pasta .git. Arquivos que já existem em work/recomp são sobrescritos pela
   versão original do upstream; o que foi baixado ou gerado lá (tools/, third_party/, build/,
   games/, generated/) fica onde está.
2. Aplica os patches de patches/ps2-native-recomp/ em ordem (git apply).
3. Copia game/fixes.pnach para work/recomp/games/<nome>/fixes.pnach e junta game/entries.txt ao
   entries.txt de lá (sem apagar as entradas que o port.sh descobriu depois).
4. Grava work/recomp/.spyro-prepared com o commit e os hashes dos patches.

Roda no WSL/Linux ou no Windows (precisa de git no PATH). Rode a partir da raiz do repositório:
    python3 scripts/prepare_recomp.py
    python3 scripts/prepare_recomp.py --work dist/recomp     # outra pasta (o instalador usa assim)
"""
import argparse
import hashlib
import json
import os
import pathlib
import shutil
import subprocess
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
UPSTREAM = ROOT / "upstream" / "ps2-native-recomp"
WORK = ROOT / "work" / "recomp"
PATCHES = ROOT / "patches" / "ps2-native-recomp"
GAME = json.loads((ROOT / "game" / "game.json").read_text(encoding="utf-8"))
SKIP_TOP = {".git"}


def fail(text):
    sys.exit(f"erro: {text}")


def upstream_commit():
    try:
        out = subprocess.run(["git", "-C", str(UPSTREAM), "rev-parse", "HEAD"], capture_output=True, text=True, check=True)
        return out.stdout.strip()
    except (OSError, subprocess.CalledProcessError):
        return ""


def copy_upstream():
    count = 0
    for src in UPSTREAM.rglob("*"):
        rel = src.relative_to(UPSTREAM)
        if rel.parts[0] in SKIP_TOP or src.is_dir():
            continue
        dst = WORK / rel
        dst.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(src, dst)
        count += 1
    return count


def git_here(args):
    # work/recomp fica dentro deste repositório: sem o teto, o git acharia o .git daqui, leria os caminhos dos
    # patches a partir da raiz dele e ignoraria em silêncio tudo o que está fora de work/recomp
    env = dict(os.environ, GIT_CEILING_DIRECTORIES=str(WORK.parent))
    return subprocess.run(["git"] + args, cwd=WORK, capture_output=True, text=True, env=env)


def apply_patches():
    applied = []
    for patch in sorted(PATCHES.glob("*.patch")):
        result = git_here(["apply", "--whitespace=nowarn", str(patch)])
        if result.returncode != 0:
            fail(f"o patch {patch.name} não aplicou:\n{result.stderr.strip()}")
        check = git_here(["apply", "--reverse", "--check", str(patch)])
        if check.returncode != 0:
            fail(f"o patch {patch.name} não ficou aplicado:\n{check.stderr.strip()}")
        applied.append({"file": patch.name, "sha256": hashlib.sha256(patch.read_bytes()).hexdigest()})
        print(f"  aplicado: {patch.name}")
    return applied


def shown(path):
    try:
        return path.relative_to(ROOT)
    except ValueError:
        return path


def main(argv=None):
    global WORK
    parser = argparse.ArgumentParser(description="Prepara a cópia do ps2-native-recomp com as correções deste port.")
    parser.add_argument("--work", help="pasta a preparar (padrão: work/recomp)")
    args = parser.parse_args(argv)
    if args.work:
        WORK = pathlib.Path(args.work).resolve()
    if not (UPSTREAM / "scripts" / "port.sh").is_file():
        fail("upstream/ps2-native-recomp está vazio: rode  git submodule update --init  antes")
    commit = upstream_commit()
    if commit and commit != GAME["upstream_commit"]:
        fail(f"o submódulo está em {commit[:12]}, mas game/game.json pede {GAME['upstream_commit'][:12]}:\n"
             f"  git -C upstream/ps2-native-recomp checkout {GAME['upstream_commit']}")
    if shutil.which("git") is None:
        fail("git não encontrado no PATH")
    WORK.mkdir(parents=True, exist_ok=True)
    print(f"copiando o ps2-native-recomp ({GAME['upstream_commit'][:12]}) para {shown(WORK)}")
    print(f"  {copy_upstream()} arquivos")
    print("aplicando as correções")
    applied = apply_patches()
    game_dir = WORK / "games" / GAME["name"]
    game_dir.mkdir(parents=True, exist_ok=True)
    shutil.copy2(ROOT / "game" / "fixes.pnach", game_dir / "fixes.pnach")
    print(f"  copiado: game/fixes.pnach -> {shown(game_dir / 'fixes.pnach')}")
    entries = game_dir / "entries.txt"
    have = entries.read_text().split() if entries.exists() else []
    known = {int(t, 16) for t in have}
    new = [t for t in (ROOT / "game" / "entries.txt").read_text().split() if int(t, 16) not in known]
    if new:
        with open(entries, "a", newline="\n") as out:
            if have and not entries.read_text().endswith("\n"):
                out.write("\n")
            out.write("".join(t + "\n" for t in new))
    print(f"  entries.txt: {len(new)} entradas novas ({len(have) + len(new)} no total)")
    stamp = {"upstream_commit": GAME["upstream_commit"], "patches": applied,
             "fixes_sha256": hashlib.sha256((ROOT / "game" / "fixes.pnach").read_bytes()).hexdigest()}
    (WORK / ".spyro-prepared").write_text(json.dumps(stamp, indent=2) + "\n", encoding="utf-8")
    print("pronto: work/recomp preparado")


if __name__ == "__main__":
    main()
