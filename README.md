# The Legend of Spyro: The Eternal Night — PC port

**PT** · [EN](#english)

Port nativo para Windows de *The Legend of Spyro: The Eternal Night* (PlayStation 2, **SLUS-21607**), feito por
recompilação estática com o [ps2-native-recomp](https://github.com/exoteric33/ps2-native-recomp).

**Este projeto não contém nada do jogo.** Você precisa da imagem (.iso) do seu próprio disco. A tradução do
programa do jogo para C++ e a compilação acontecem no seu computador, a partir dela.

## Situação

Em desenvolvimento. O jogo roda até o menu e o gameplay; a primeira passagem por áreas novas pode travar por
alguns segundos enquanto o código novo é compilado.

| Etapa | |
|---|---|
| 1. Base: ps2-native-recomp fixado + correções + build sem interface | ✅ |
| 2. Launcher (jogar, importar a ISO, PT/EN) | ✅ |
| 3. Vídeo, patches extras, controles e saves | ✅ |
| 4. Instalador | ✅ |

## Correções em relação ao ps2-native-recomp

- `patches/ps2-native-recomp/0001`: com o PATH3 mascarado, a GIF só informa a fila cheia (`GIF_STAT.FQC`) quando
  o canal 2 mandou dados de fato, como no console. Sem isso o jogo trava na tela de carregamento.
- `patches/ps2-native-recomp/0002` + `game/fixes.pnach`: aplica em toda build a correção do banco de dados do
  PCSX2 para este jogo (HUD e menu invisíveis; patch de kozarovv e refraction).
- `game/entries.txt`: pontos de entrada de código que o tradutor não acha sozinho. São os 208 construtores
  globais do C++ (0x880C80–0x898CA0, tabela em 0x898CF0–0x899030) e alguns trechos achados explorando o jogo.
  Sem eles, a exploração da build parava no quadro 0.

## Launcher

`SpyroEternalNight.exe`, na raiz do projeto, em português ou inglês conforme o Windows (`language=pt` ou
`language=en` em `work\launcher.ini` força um dos dois):

- **Instalar o jogo**: pede a imagem do disco, confere que é o SLUS-21607 lendo o `SYSTEM.CNF` dela, checa o
  espaço livre e roda `scripts\build-game.ps1` com barra de progresso e log (`work\logs`).
- **Jogar**: abre o jogo com o programa corrigido e o memory card em `work\recomp\games\SpyroEternalNight`.
- **Deixar mais rápido**: aparece quando o jogo gravou programas gráficos novos; os incorpora ao jogo.
- **Reinstalar** a partir de outra imagem e **Abrir pasta**.
- **Opções**:
  - *Vídeo*: tela cheia, widescreen, resolução interna (1× a 4×), aparência da imagem, nitidez de textos e menus,
    ritmo dos quadros. Ficam no `keys.ini` do jogo (o mesmo que o menu rápido F1 usa) e em `work\launcher.ini`.
  - *Extras*: baixa, só quando pedido, os patches do jogo da coleção pública do PCSX2
    ([pcsx2_patches](https://github.com/PCSX2/pcsx2_patches)), como o de 60 FPS, e monta o jogo de novo com os marcados
    (`build-game.ps1 -Pnach <arquivo> -Sections "a|b"`). Também ajusta a velocidade do processador do console
    (`PS2_EE_SPEED`), que o patch de 60 FPS precisa.
  - *Controles*: qual tecla ou botão do mouse faz cada botão do controle, e o mouse como analógico. Controles de
    Xbox, PlayStation e outros funcionam sem configurar.
  - *Saves*: backup do memory card (`work\saves`), restaurar, importar um card do PCSX2 (.ps2) e exportar.
  - *Idioma* do launcher.

Compilar o launcher (usa o compilador C# do .NET Framework que vem no Windows):
```powershell
powershell -ExecutionPolicy Bypass -File scripts\build-launcher.ps1
```

## Montar a partir do código (Windows)

```bash
git clone --recurse-submodules <este repositório>
python3 scripts/prepare_recomp.py          # monta work/recomp com as correções
```
```powershell
powershell -ExecutionPolicy Bypass -File scripts\build-game.ps1 -Iso "C:\caminho\Eternal Night.iso"
work\play.cmd
```
A primeira build baixa cerca de 312 MB de ferramentas (só dos sites oficiais) e leva alguns minutos.

---

## Instalador

O instalador (`dist\SpyroEternalNight-PC-<versão>-Setup.exe`) não leva nada do jogo. Ele leva o launcher, o
`build-game.ps1`, as correções (`game/`) e uma cópia preparada do código do ps2-native-recomp (cerca de 6 MB). O jogo
é montado depois, no computador de quem instalou, a partir da imagem do disco dessa pessoa.

- Instala só para o usuário atual (`%LOCALAPPDATA%\Programs\Spyro Eternal Night PC`), sem pedir administrador,
  e avisa se a pasta escolhida tem acentos ou outros alfabetos.
- Atualizar por cima mantém o jogo já montado, as ferramentas baixadas, os saves e as configurações.
- Ao desinstalar, pergunta se apaga também a pasta `work` (o jogo montado e as ferramentas, vários GB). Se sim, antes
  copia o memory card, os backups e as teclas para `Documentos\The Eternal Night PC saves`.

Gerar o instalador (precisa do [Inno Setup 6.3 ou mais novo](https://jrsoftware.org/isdl.php)):
```bash
python3 scripts/stage_installer.py      # no WSL: monta dist/recomp e confere que não tem nada do jogo
```
```powershell
powershell -ExecutionPolicy Bypass -File scripts\build-installer.ps1   # compila o launcher e o instalador
```

## English

Native Windows port of *The Legend of Spyro: The Eternal Night* (PlayStation 2, **SLUS-21607**), made by static
recompilation with [ps2-native-recomp](https://github.com/exoteric33/ps2-native-recomp).

**This project contains none of the game.** You need a disc image (.iso) of your own disc. The game program is
translated to C++ and compiled on your computer, from that image.

The launcher (`SpyroEternalNight.exe`) installs the game from your disc image, starts it, and has options for video,
community patches from PCSX2's collection (such as 60 FPS, downloaded only on request), keys and mouse, and memory card
backups and PCSX2 card import/export. The installer (see *Instalador*) also contains none of the game: it carries
the launcher and the build scripts, and the game is built afterwards from the player's own disc. Status, fixes and build steps: see the Portuguese section above (the commands
are the same). Credits and licenses:
[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). This project's own code is MIT licensed.
