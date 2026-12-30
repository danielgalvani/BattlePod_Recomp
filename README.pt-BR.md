# BattlePod

[English](README.md) · **Português (Brasil)**

Executa o jogo de arcade Star Wars Battle Pod no Windows sem o TeknoParrot. O repositório não contém o jogo. O código é próprio, exceto a pasta `GameDll`, derivada do OpenParrot. Licença: [GPL-3.0](LICENSE).

## O jogo e o arcade original

<p align="center">
  <a href="Docs/Imagens/combate-espacial.jpg"><img src="Docs/Imagens/combate-espacial.jpg" width="49%" alt="Vista da cabine durante um combate espacial sobre um planeta"></a>
  <a href="Docs/Imagens/combate-sobre-a-agua.jpg"><img src="Docs/Imagens/combate-sobre-a-agua.jpg" width="49%" alt="Caças em combate sobre a água, entre montanhas"></a>
</p>

<p align="center">
  <a href="Docs/Imagens/arcade-original.jpeg"><img src="Docs/Imagens/arcade-original.jpeg" width="65%" alt="Dois gabinetes originais de Star Wars Battle Pod lado a lado, com assentos e controles"></a>
  <br>
  <em>Gabinetes originais de Star Wars Battle Pod.</em>
</p>

## Versão necessária do jogo

**Star Wars Battle Pod 1.00 (2014), Namco ES3.** É a única versão testada, com as cinco fases originais.

- A tela de instalação reconhece a 1.00. Com outra versão, ela avisa, mas deixa instalar.
- A versão 1.10 japonesa, "The Force Awakens" (Namco ES3X), **não funciona**: abre, mas para na verificação da chave USB da cabine.
- Na versão japonesa, parte dos recursos não funciona (veja abaixo).

O jogo não está incluído: use a sua própria cópia, em `.zip` ou já descompactada.

## Recursos

- **Instalação pela própria janela:** numa pasta sem o jogo, o `BattlePod.exe` pede o `.zip` ou a pasta do jogo, copia os arquivos e abre o menu.
- **Menu inicial**, pelo teclado, controle ou mouse, com as seções Geral, Jogo, Controles e Gráficos. As escolhas ficam guardadas para a próxima vez.
- **Idioma:** inglês (padrão), espanhol, russo, indonésio, tailandês e português. Muda o menu, a tela de pausa e os textos que o jogo tem traduzidos. O jogo não tem português: nesse caso, só o menu e a pausa mudam, e ele fica em inglês.
- **Dificuldade:** cinco níveis, de "Sem morrer" a "Muito difícil". Muda quanto dano a nave aguenta.
- **Volume** do jogo e da demonstração, separados.
- **Free Play:** ligado por padrão. Desligado, o jogo pede fichas: Back no controle (pode ser trocado) ou 5 no teclado.
- **Menu do gabinete (L3):** desligado por padrão, porque abri-lo sem querer reinicia o jogo. [Veja como funciona](#menu-do-gabinete-l3).
- **Placa de vídeo:** escolha entre as placas do computador.
- **Resolução:** de 1280x720 a 3840x2160, conforme o tamanho da tela.
- **Ultrawide (experimental).** As proporções 21:9 e 32:9 mostram mais do cenário nas laterais, sem esticar nem cortar a imagem.
- **Modo de tela:** janela, tela cheia sem borda (padrão) ou tela cheia exclusiva.
- **Pausa:** o jogo de arcade não tem. Aqui, Esc para a imagem e o som e abre as opções Continuar e Sair. Ao trocar de programa, o jogo continua pausado.
- **Controle** compatível com XInput, como o do Xbox. O menu permite trocar os botões e inverter a mira vertical e o acelerador.
- **Câmera desativada por padrão**, por privacidade (veja abaixo).

A pausa, a escolha da resolução, as opções de idioma, dificuldade, volume e Free Play do jogo e o bloqueio da câmera não funcionam na versão japonesa.

## Ajustes no BattlePod.ini

As escolhas do menu ficam no arquivo `BattlePod.ini`, ao lado do `BattlePod.exe`. O `teknoparrot.ini` não é usado. Alguns ajustes só existem no arquivo e são opcionais:

| Linha | Efeito |
|---|---|
| `Camera=on` | Libera a câmera do computador (veja abaixo) |
| `ExitKey=0x1B` | Tecla de pausa, em código hexadecimal do Windows (0x1B é Esc) |

## Controles

| Ação | Botão padrão | Pode trocar no menu |
|---|---|---|
| Mirar e pilotar | Analógico esquerdo | Só inverter o eixo vertical |
| Acelerar e frear | Analógico direito, cima e baixo | Só inverter |
| Atirar | RT | Sim |
| Arma secundária | A | Sim |
| Mudar visão | Direcional esquerdo | Sim |
| Iniciar | Start | Sim |
| Ficha, com o Free Play desligado | Back, ou 5 no teclado | Só o do controle |
| Pausa | Esc no teclado | Só no `BattlePod.ini` |
| Menu do gabinete: abrir (segure), serviço, navegar e confirmar | L3, R3, direcional cima/baixo e X | Não; o L3 só funciona com a opção ligada na seção Jogo |

Um botão do menu do gabinete perde essa função se for escolhido para outra ação. Não é possível jogar só pelo teclado.

## Menu do gabinete (L3)

O jogo original tem um menu de operador, para mudar as configurações do fliperama. Para abri-lo:

1. No menu inicial do BattlePod, abra a seção **Jogo** e ligue **MENU DO GABINETE (L3)**. A opção vem desligada.
2. Inicie o jogo e segure o L3 (o clique do analógico esquerdo).
3. Use o direcional para cima e para baixo para navegar e X para confirmar.

Antes de usar:

- **Ele interrompe a partida.** Abrir esse menu reinicia o jogo e pode tirá-lo da tela cheia sem borda. Ao terminar, desligue a opção para não abri-lo sem querer.
- **Por enquanto, não dá para trocar o L3 por outro botão.** Os outros botões desse menu também são fixos.
- **Deixe o L3 livre.** Se ele for escolhido para outra ação na seção **Controles**, o menu do gabinete não abre, mesmo com a opção ligada. O mesmo vale para o direcional cima/baixo e o X: escolhidos para outra ação, deixam de funcionar nesse menu.
- **O menu do BattlePod tem prioridade.** Mude por ele a dificuldade, os volumes, o idioma e o Free Play: essas escolhas valem no lugar das feitas no menu do gabinete.

## HOTAS e joysticks (experimental)

O BattlePod consegue ler manche e acelerador, inclusive em modelos com dois aparelhos USB separados. **Só foi testado com aparelhos simulados, não com um HOTAS de verdade.** O controle de Xbox continua sendo o padrão e funciona como antes.

1. Conecte o HOTAS e abra o menu inicial do BattlePod.
2. Abra a seção **Controles** e mude **TIPO DE CONTROLE** de Xbox para HOTAS. A opção mostra "não encontrado" se nenhum aparelho for detectado.
3. Escolha cada ação e siga o pedido: mova o manche ou o acelerador para o lado indicado e segure, ou aperte um botão.
4. Inicie o jogo.

- **Automático** usa o palpite do BattlePod para o seu aparelho. Se algo ficar errado, configure essa linha.
- Para inverter um eixo, configure-o de novo e mova para o lado contrário do pedido.
- O meio do acelerador é o neutro: para a frente acelera, para trás freia.
- Se você escolher um botão ou eixo já usado em outra linha, as duas trocam entre si.
- O menu inicial, a pausa e o menu do gabinete (L3) continuam precisando de teclado, mouse ou controle de Xbox. O controle de Xbox também assume qualquer eixo que o HOTAS não tenha.
- `HotasDeadzone=3`, no `BattlePod.ini`, define a área neutra no centro, de 0 a 50 por cento.

Se não funcionar, o `launcher.log` mais recente em `BattlePodStandalone\App\logs` lista os aparelhos detectados e cada eixo e botão usado, nas linhas que começam com `HOTAS:`. Envie esse arquivo ao relatar um problema.

## Privacidade: câmera do computador

O jogo original liga a câmera do computador ao abrir, sem avisar. No fliperama, ela serve para recursos como a foto do jogador. Por preocupação com a privacidade, **o BattlePod deixa a câmera desativada por padrão**: o jogo não chega a acessá-la.

A função não foi removida. Para ligar a câmera, feche o jogo, abra o arquivo `BattlePod.ini`, que fica ao lado do `BattlePod.exe`, e mude a linha:

    Camera=on

Para desativar de novo, use `Camera=off`. Se o arquivo ou a linha ainda não existir, inicie o jogo uma vez pelo menu.

## Instalar o jogo pela release

1. Extraia a pasta da release em um lugar com cerca de 5 GB livres, fora de Arquivos de Programas.
2. Abra o `BattlePod.exe` e escolha a sua cópia do jogo: o `.zip` ou a pasta já descompactada. O original não é alterado.
3. Ao terminar, a tela avisa que a origem pode ser excluída, se você quiser, e abre o menu.

Requer Windows 10 ou 11 de 64 bits. Linux e SteamOS (Proton) não foram testados. O .NET já vai embutido. O jogo também precisa do Visual C++ 2010 SP1 (x64) e do DirectX End-User Runtimes (June 2010), da Microsoft; a tela avisa se faltarem. Veja também a [versão necessária do jogo](#versão-necessária-do-jogo). Se o instalador der erro, veja [Instalação manual](#instalação-manual).

## Instalação manual

Se o instalador der erro, você pode copiar os arquivos do jogo por conta própria. São necessários cerca de 4 GB livres.

1. Extraia a pasta da release em um lugar fora de Arquivos de Programas. A pasta `BattlePod` será a pasta do jogo.
2. Extraia a sua cópia do jogo 1.00 em outro lugar e abra a pasta que contém `Launcher`, `Binaries`, `Engine` e `SWArcGame`.
3. Copie tudo o que está nela para dentro da pasta `BattlePod`, menos os arquivos `.ps1` (`init.ps1` e `project.ps1`). **Nunca execute esses arquivos:** o `init.ps1` altera firewall, discos e BitLocker.
4. Confira se as pastas do jogo ficaram ao lado do `BattlePod.exe`:

       BattlePod\
         BattlePod.exe
         BattlePodStandalone\
         Binaries\
         Engine\
         Launcher\
         SWArcGame\
         ...

5. Instale o Visual C++ 2010 SP1 (x64) e o DirectX End-User Runtimes (June 2010), da Microsoft, se ainda não tiver. Na instalação manual, o BattlePod não avisa se eles faltarem.
6. Abra o `BattlePod.exe`. Ele deve ir direto para o menu. Se a tela de instalação aparecer, as pastas do jogo não estão ao lado do `BattlePod.exe`.

## Pastas

| Pasta | Conteúdo |
|---|---|
| `App` | `BattlePod.exe` (C#): menu inicial e opções (a placa de vídeo é gravada nas preferências gráficas do Windows), servidor JVS, abertura do jogo, controle, pausa e saída |
| `BattlePodIO` | `BattlePodIO.dll` (C++): porta COM3 virtual usada pelo servidor e pelo jogo |
| `GameDll` | `BattlePodGame.dll` (C++): carregada no launcher e no jogo. Derivada do OpenParrot; mudanças em `GameDll\NOTICE.md` |
| `Tests` | Testes da comunicação JVS e serial, sem abrir o jogo |
| `Ferramentas` | Medição de acesso a disco com o Process Monitor, que não está incluído |
| `Docs` | Notas de continuidade e documentação da BattlePodIO |
| `Historico` | Servidor JVS original, scripts de compilação e inicializadores das etapas anteriores |

## Compilar e instalar

Requer o .NET 8 SDK e o Visual Studio 2022 Build Tools com C++ x64.

    powershell -ExecutionPolicy Bypass -File Compilar.ps1
    powershell -ExecutionPolicy Bypass -File Instalar.ps1
    powershell -ExecutionPolicy Bypass -File Publicar.ps1

`Compilar.ps1` gera tudo em `bin` e roda os testes, sem tocar no jogo. `Instalar.ps1` compila, testa e só então troca o `BattlePod.exe` e a BattlePodGame.dll da pasta do jogo, guardando os anteriores em `bin\anterior`. Com `-BattlePodIO`, instala também a BattlePodIO.dll. `Publicar.ps1` monta a pasta da release em `bin\release\BattlePod` e o `BattlePod-<versão>.zip` ao lado dela. A versão, que também aparece no menu, fica em `App\App.csproj`. Com `-Destino`, monta só a pasta, onde for indicado. Ele na primeira vez baixa de nuget.org os pacotes do .NET que vão embutidos.

Esta é a pasta principal do código. As cópias dos fontes em `Star Wars Battle Pod\BattlePodStandalone` ficaram só como registro. `Instalar.ps1` também copia `Docs\RECOMP_NOTES.md` para a pasta do jogo: edite as notas aqui.

Os scripts em `Historico` foram guardados como registro. Eles esperam a organização de pastas original e não funcionam a partir daqui.

## O que não está aqui

- **O jogo**, o launcher e os scripts do fabricante.
- **Binários**, logs, saídas de compilação e cópias de referência.

O `Instalar.ps1` ainda espera a organização de pastas usada no desenvolvimento, com o jogo ao lado deste repositório e a pasta `BattlePodStandalone` dentro dele. Para uma cópia nova do jogo, use a release.

## Créditos e licenças de terceiros

### SDL (zlib)

O [SDL 3](https://github.com/libsdl-org/SDL), de Sam Lantinga e colaboradores, lê o HOTAS e os joysticks. A `SDL3.dll` é a oficial, sem mudanças; o `Compilar.ps1` a baixa do GitHub.

Este projeto só existe por causa do trabalho das equipes do TeknoParrot e do OpenParrot.

### OpenParrot (GPL-3.0)

[teknogods/OpenParrot](https://github.com/teknogods/OpenParrot), por NTA, avail, Reaver e colaboradores. Base usada: commit fc8ba63. A BattlePodGame.dll é uma versão reduzida e modificada dele e usa:

- suporte ao Star Wars Battle Pod: `StarWars.cpp`, com a emulação da chave HASP, e ajustes do launcher;
- carregamento da DLL no jogo: `ES3XLauncherHook.cpp`, modificado para abrir mais rápido;
- porta JVS: `amJvs.cpp`, modificado para usar a BattlePodIO;
- modo janela: `WindowedDx9.cpp` e `WindowedDxgi.cpp`;
- `DirectInputWrapper.cpp`, `FpsLimiter.cpp` e os utilitários (`PE`, `InitFunction`, `Utils`, `GameDetect`, `win64init.asm`);
- entrada e identificação do jogo, reescritas em `Main.cpp` a partir de `dllmain.cpp`, `GameDetect.cpp` e `Global.cpp`.

As etapas antigas também usaram o OpenParrotLoader e a OpenParrot64.dll completos. O método de carregar a DLL no ponto de entrada, em `App\GameProcess.cs`, segue a mesma técnica do loader, com código próprio.

### TeknoParrotUI (GPL-3.0)

Consultado pelo fork [mightymikem/TeknoParrotUI](https://github.com/mightymikem/TeknoParrotUI). O servidor JVS deste projeto (`App\JvsServer.cs` e `Historico\JvsStandalone\Program.cs`) foi escrito usando como referência `SerialPortHandler.cs`, `JvsHelper.cs`, `JvsPackageEmulator.cs` e `amJvsPipe.cs`. Os nomes `TeknoParrot_JVS` e `TeknoParrot_JvsState` e a identificação da placa JVS são os mesmos, para manter a compatibilidade. Uma comparação linha a linha não encontrou trechos copiados, além de linhas padrão do .NET e do Windows.

### Outros componentes da BattlePodGame.dll

| Componente | Autor | Licença |
|---|---|---|
| [MinHook](https://github.com/TsudaKageyu/minhook) | Tsuda Kageyu | BSD de 2 cláusulas |
| Hacker Disassembler Engine | Vyacheslav Patkov | BSD de 2 cláusulas, incluída na do MinHook |
| injector | LINK/2012 (Denilson das Mercês Amorim) | Permissiva, no início de cada arquivo |
| Limitador de quadros, via OpenParrot | [ThirteenAG/d3d9-wrapper](https://github.com/ThirteenAG/d3d9-wrapper) | Unlicense |

### Licença deste projeto

Todo o repositório é distribuído sob a GPL-3.0, em `LICENSE`. Os componentes de terceiros mantêm os avisos e as licenças originais: `GameDll\LICENSE`, `GameDll\deps\MinHook-LICENSE.txt` e o início de cada arquivo. Quem distribuir os binários deve oferecer também o código-fonte correspondente.

## Avisos legais

- Projeto de fã, não oficial e sem fins lucrativos, voltado à preservação e à interoperabilidade. Não tem afiliação, patrocínio ou aprovação das empresas e dos projetos citados.
- **Star Wars** e todos os nomes, personagens e elementos relacionados são marcas registradas e/ou direitos autorais da Lucasfilm Ltd., empresa da The Walt Disney Company.
- **Star Wars Battle Pod** é um jogo de arcade desenvolvido e publicado pela Bandai Namco sob licença. Bandai Namco e Namco são marcas de seus respectivos donos.
- Unreal Engine é marca da Epic Games. Windows, DirectX, Xbox e .NET são marcas da Microsoft. As demais marcas pertencem a seus respectivos donos.
- O logotipo usado no ícone e no menu, as capturas de tela e a fotografia dos gabinetes pertencem aos respectivos titulares e não são cobertos pela licença deste projeto.
- Este repositório não inclui o jogo, seus arquivos, chaves ou dados, nem indica onde obtê-los. Use apenas com uma cópia que você tenha o direito de usar.
- O software é fornecido como está, sem garantia de qualquer tipo.
