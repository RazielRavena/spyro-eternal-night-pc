#!/usr/bin/env python3
"""Monta dist/recomp: a cópia limpa e preparada do ps2-native-recomp que vai dentro do instalador.

Começa do zero a cada vez (apaga dist/recomp), prepara com scripts/prepare_recomp.py --work dist/recomp e confere
que nada do jogo nem nada baixado ou compilado entrou: o instalador leva só código-fonte, scripts e as correções.
Depois, no PowerShell:  powershell -ExecutionPolicy Bypass -File scripts\\build-installer.ps1

Rode a partir da raiz do repositório (WSL/Linux ou Windows com git e Python 3):
    python3 scripts/stage_installer.py
"""
import pathlib
import shutil
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
STAGE = ROOT / "dist" / "recomp"
sys.path.insert(0, str(ROOT / "scripts"))
import prepare_recomp  # noqa: E402

# Nada disto pode ir no instalador: imagens de disco, programas do console, estados salvos e o que a build baixa ou gera
FORBIDDEN_SUFFIXES = {".iso", ".bin", ".cue", ".chd", ".img", ".elf", ".p2s", ".ps2", ".gs", ".zst", ".exe", ".dll", ".7z", ".zip"}
FORBIDDEN_TOP = {("tools", "portable"), ("third_party",), ("build",), ("generated",), ("logs",)}
FORBIDDEN_DIRS = {"patched", "disc", "vu1", "ee-live", "vu1-live"}
FORBIDDEN_NAMES = {"SYSTEM.CNF", "IOPRP300.IMG"}


def main():
    if STAGE.exists():
        shutil.rmtree(STAGE)
    prepare_recomp.main(["--work", str(STAGE)])

    problems = []
    files = [p for p in STAGE.rglob("*") if p.is_file()]
    for path in files:
        rel = path.relative_to(STAGE)
        if (path.suffix.lower() in FORBIDDEN_SUFFIXES or path.name.upper() in FORBIDDEN_NAMES
                or path.name.upper().startswith("SLUS_") or FORBIDDEN_DIRS.intersection(rel.parts[:-1])
                or any(rel.parts[:len(top)] == top for top in FORBIDDEN_TOP)):
            problems.append(str(rel))
    if problems:
        sys.exit("erro: arquivos que não podem ir no instalador:\n  " + "\n  ".join(problems))
    size = sum(p.stat().st_size for p in files)
    print(f"dist/recomp: {len(files)} arquivos, {size / 1e6:.1f} MB, nada do jogo nem binários")


if __name__ == "__main__":
    main()
