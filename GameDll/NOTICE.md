# BattlePodGame.dll

DLL reduzida para o Star Wars Battle Pod. Derivada do [OpenParrot](https://github.com/teknogods/OpenParrot), commit fc8ba63, por NTA, avail, Reaver e colaboradores. Licença GPL-3.0, em `LICENSE`.

É uma versão modificada, não o OpenParrot original. Problemas com ela não devem ser relatados à equipe do OpenParrot.

## Modificações (dezembro de 2026)

| Arquivo em `src` | Mudança |
|---|---|
| `Main.cpp` | Novo. Substitui `dllmain.cpp`, `GameDetect.cpp` e `Global.cpp`: reconhece só o Star Wars Battle Pod, filtra a tecla de saída, troca o título do launcher, impede que ele reinicie o Windows e grava o log |
| `Functions/Ring_amLib/amJvs.cpp` | A COM3 usa a BattlePodIO quando compilada com `BATTLEPOD_IO`; horário no log |
| `Functions/Games/ES3X/StarWars.cpp` | Arquivos marcadores que confirmam o carregamento no launcher e no jogo; tamanho da janela e do desenho configuráveis; câmera do computador bloqueada por padrão; pausa; opções do menu de operador (dificuldade, volumes, idioma e Free Play) recebidas do `BattlePod.exe`; sem leitura do `teknoparrot.ini` |
| `Functions/WindowedDx9.cpp` | Registra no log o tamanho do desenho; no modo borderless, centraliza a imagem em 16:9 com faixas pretas; modo de tela cheia exclusivo; sem o código do Crazy Speed e sem leitura do `teknoparrot.ini` |
| `Functions/WindowedDxgi.cpp`, `Functions/Global.h`, `StdInc.h` | Sem leitura do `teknoparrot.ini` |
| `Utility/ES3XLauncherHook.cpp` | Esperas fixas trocadas por verificação do estado do processo; o launcher só pode abrir o jogo |

Os demais arquivos de `src` são cópias sem alteração. Foram removidos os outros jogos e as teclas globais Esc e Pause.

## Dependências em `deps`

- MinHook, de Tsuda Kageyu, e Hacker Disassembler Engine, de Vyacheslav Patkov: `deps/MinHook-LICENSE.txt`.
- injector, de LINK/2012: licença no início de cada arquivo.