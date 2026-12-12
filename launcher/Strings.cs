// Interface text in English and Portuguese. The language follows Windows (Portuguese for any pt-* culture);
// launcher.ini can force one with  language=en  or  language=pt.
using System.Collections.Generic;
using System.Globalization;

namespace SpyroLauncher
{
    static class T
    {
        public static bool Portuguese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt";

        static readonly Dictionary<string, string[]> Text = new Dictionary<string, string[]>
        {
            // key                      English                                                          Portuguese
            { "subtitle",            new[] { "PC port · made with ps2-native-recomp",                         "Port para PC · feito com o ps2-native-recomp" } },
            { "notInstalled",        new[] { "The game is not installed yet.",                                "O jogo ainda não está instalado." } },
            { "notInstalledHint",    new[] { "You need a disc image (.iso) of your own The Eternal Night disc (USA, SLUS-21607). The game is built on this computer from it; the first time takes about 10 to 20 minutes and downloads about 300 MB of build tools.",
                                             "Você precisa da imagem (.iso) do seu próprio disco de The Eternal Night (EUA, SLUS-21607). O jogo é montado neste computador a partir dela; a primeira vez leva de 10 a 20 minutos e baixa cerca de 300 MB de ferramentas." } },
            { "installed",           new[] { "Ready to play.",                                                "Pronto para jogar." } },
            { "installedHint",       new[] { "The first time you reach a new place the game may pause for a moment while its code is compiled.",
                                             "Na primeira vez que você chega a um lugar novo, o jogo pode pausar por um instante enquanto o código é compilado." } },
            { "fasterHint",          new[] { "{0} new graphics programs were recorded while you played. \"Make it faster\" builds them into the game.",
                                             "{0} programas gráficos novos foram gravados enquanto você jogava. \"Deixar mais rápido\" os incorpora ao jogo." } },
            { "notPrepared",         new[] { "This installation is incomplete: work\\recomp is missing. Install the port again.",
                                             "Esta instalação está incompleta: falta a pasta work\\recomp. Instale o port de novo." } },
            { "play",                new[] { "Play",                                                          "Jogar" } },
            { "install",             new[] { "Install the game...",                                          "Instalar o jogo..." } },
            { "reinstall",           new[] { "Reinstall from a disc image...",                                "Reinstalar a partir da imagem..." } },
            { "faster",              new[] { "Make it faster",                                                "Deixar mais rápido" } },
            { "openFolder",          new[] { "Open folder",                                                   "Abrir pasta" } },
            { "cancel",              new[] { "Cancel",                                                        "Cancelar" } },
            { "details",             new[] { "Show details",                                                  "Mostrar detalhes" } },
            { "hideDetails",         new[] { "Hide details",                                                  "Ocultar detalhes" } },
            { "running",             new[] { "The game is running.",                                          "O jogo está aberto." } },
            { "pickIso",             new[] { "Choose the disc image of your The Eternal Night disc",          "Escolha a imagem do seu disco de The Eternal Night" } },
            { "isoFilter",           new[] { "PS2 disc images (*.iso)|*.iso",                                 "Imagens de disco do PS2 (*.iso)|*.iso" } },
            { "wrongDisc",           new[] { "This disc image is not The Legend of Spyro: The Eternal Night (USA, SLUS-21607).\n\nWhat it holds: {0}",
                                             "Esta imagem não é The Legend of Spyro: The Eternal Night (EUA, SLUS-21607).\n\nO que ela contém: {0}" } },
            { "unreadableDisc",      new[] { "This file could not be read as a PS2 disc image (.iso).\n\n{0}",
                                             "Não foi possível ler este arquivo como imagem de disco do PS2 (.iso).\n\n{0}" } },
            { "lowSpace",            new[] { "The drive has {0} GB free; the build needs about {1} GB (build tools, a copy of the disc image and the compiled game). Continue anyway?",
                                             "A unidade tem {0} GB livres; a montagem precisa de cerca de {1} GB (ferramentas, uma cópia da imagem do disco e o jogo compilado). Continuar mesmo assim?" } },
            { "confirmCancel",       new[] { "Stop building? You can start again later; what is done so far is kept.",
                                             "Parar a montagem? Dá para começar de novo depois; o que já foi feito fica guardado." } },
            { "stage.start",         new[] { "Starting...",                                                   "Começando..." } },
            { "stage.tools",         new[] { "Downloading the build tools",                                   "Baixando as ferramentas" } },
            { "stage.setup",         new[] { "Preparing the libraries and the translator",                    "Preparando as bibliotecas e o tradutor" } },
            { "stage.port",          new[] { "Building the game",                                             "Montando o jogo" } },
            { "stage.faster",        new[] { "Making the game faster",                                        "Deixando o jogo mais rápido" } },
            { "stage.play",          new[] { "Finishing",                                                     "Finalizando" } },
            { "step.disc",           new[] { "Reading the disc image",                                        "Lendo a imagem do disco" } },
            { "step.executable",     new[] { "Applying the fixes to the game program",                        "Aplicando as correções ao programa do jogo" } },
            { "step.translate",      new[] { "Translating the game program to C++",                           "Traduzindo o programa do jogo para C++" } },
            { "step.explore",        new[] { "Test runs to find more code (round {0} of up to {1})",          "Rodadas de teste para achar mais código (rodada {0} de até {1})" } },
            { "step.exploreStart",   new[] { "Compiling the game for the test runs",                          "Compilando o jogo para as rodadas de teste" } },
            { "step.vector",         new[] { "Compiling the graphics programs",                               "Compilando os programas gráficos" } },
            { "step.compile",        new[] { "Compiling the game",                                            "Compilando o jogo" } },
            { "download",            new[] { "{0} of {1} MB",                                                 "{0} de {1} MB" } },
            { "done",                new[] { "The game is installed.",                                        "O jogo foi instalado." } },
            { "doneFaster",          new[] { "The game is faster now.",                                       "O jogo ficou mais rápido." } },
            { "failed",              new[] { "The build stopped with an error. The details are in the log:\n{0}",
                                             "A montagem parou com um erro. Os detalhes estão no log:\n{0}" } },
            { "cancelled",           new[] { "The build was cancelled.",                                      "A montagem foi cancelada." } },
            { "startFailed",         new[] { "The game could not be started:\n{0}",                           "Não foi possível abrir o jogo:\n{0}" } },
            { "credits",             new[] { "Contains none of the game. ps2-native-recomp by Samir Nuri and exoteric33 (MIT); menu/HUD fix from PCSX2's game database (kozarovv, refraction).",
                                             "Não contém nada do jogo. ps2-native-recomp de Samir Nuri e exoteric33 (MIT); correção do menu/HUD do banco de dados do PCSX2 (kozarovv, refraction)." } },
        };

        public static string Get(string key)
        {
            string[] pair;
            if (!Text.TryGetValue(key, out pair)) return key;
            return Portuguese ? pair[1] : pair[0];
        }

        public static string Format(string key, params object[] args)
        {
            return string.Format(Get(key), args);
        }
    }
}
