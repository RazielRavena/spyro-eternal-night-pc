# Third-party notices / Avisos de terceiros

This project contains **none of the game**. The game program and data are read from the player's own disc image
on the player's own computer. / Este projeto **não contém nada do jogo**: o programa e os dados vêm da imagem do
disco do próprio jogador, no computador dele.

## Included / Incluído

| Component | License | Where |
|---|---|---|
| [ps2-native-recomp](https://github.com/exoteric33/ps2-native-recomp) by Samir Nuri and exoteric33 | MIT | `upstream/ps2-native-recomp` (submodule), changed by `patches/ps2-native-recomp/` |
| VLC tables adapted from [Play!](https://github.com/jpd002/Play-) by Jean-Philip Desjardins (inside ps2-native-recomp) | BSD-2-Clause | `upstream/ps2-native-recomp/runtime/src/ipu/NOTICE` |
| HUD and menu fix for SLUS-21607, from [PCSX2](https://github.com/PCSX2/pcsx2)'s game database, by kozarovv and refraction | credited | `game/fixes.pnach` |

## Downloaded only when the player asks / Baixado só quando o jogador pede

| What | Source | Credits |
|---|---|---|
| Community patches for SLUS-21607 (e.g. 60 FPS) | [PCSX2/pcsx2_patches](https://github.com/PCSX2/pcsx2_patches), `patches/SLUS-21607_B80CE8EC.pnach` | the authors named in each section of that file (60 FPS: asasega, CRASHARKI, manakoDE); the launcher shows them |

## Downloaded on the player's computer while building / Baixado no computador do jogador durante a build

From their official release pages, checked against pinned SHA-256 sums by ps2-native-recomp's `scripts/portable.ps1`
and `scripts/setup.sh`; not redistributed by this project.

| Tool | License |
|---|---|
| llvm-mingw (clang, lld, mingw-w64) | Apache-2.0 with LLVM exception; mingw-w64 licenses |
| CMake | BSD-3-Clause |
| Ninja | Apache-2.0 |
| Python (embeddable package) | PSF License |
| MinGit (Git for Windows) | GPL-2.0 |
| BusyBox for Windows | GPL-2.0 |
| SDL2 | zlib |
| wgpu-native | MIT or Apache-2.0 |
| DirectX Shader Compiler | University of Illinois/NCSA |
