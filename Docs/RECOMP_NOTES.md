# Star Wars Battle Pod — notas de continuidade

## Estado atual (30/12/2026)

- **Como jogar:** `BattlePod.exe`, na pasta do jogo. Não usa o TeknoParrot nem nada do D:.
- **Código:** `<Projetos>\BattlePod_Recomp`. Compilar, testar e instalar com `Instalar.ps1`.
- **Pronto e confirmado pelo usuário, tudo na `main` (PRs 1 a 11 e 13 a 17):** launcher e DLL próprios, menu inicial, escolha da placa de vídeo e da resolução, três modos de tela, câmera desativada por padrão, pausa com Esc, menu em seções e traduzido, dificuldade, volumes, idioma, Free Play com fichas, fim do uso do `teknoparrot.ini`, troca de botões e inversões pelo menu, ícone, logotipo, aviso de marcas, tela de instalação do jogo e release (`Publicar.ps1`), versão do programa no menu, proteções do Windows, scripts do fabricante fora da instalação, aviso sobre a 1.10, resoluções ultrawide e opção para o menu do gabinete (L3).
- **Versão do jogo:** 1.00 (2014), com as 5 fases originais. Ver "Versão do jogo e montagem do zero".
- **Release 0.9.0:** publicada pelo usuário em 26/12/2026 (tag `v0.9.0`, commit `c0bd352`). O repositório é privado: só quem tem acesso a ele baixa.
- **Release 0.9.1:** publicada em 30/12/2026 como pré-lançamento (tag `v0.9.1`, commit `adf2657`), com o aviso de que o ultrawide não foi testado em um monitor ultrawide real.
- **Release 0.9.1.1:** publicada em 30/12/2026 como pré-lançamento e adendo da 0.9.1 (tag `v0.9.1.1`, commit `5907465`). Traz a opção para ligar ou desligar o menu do gabinete (L3). Ver "Menu do gabinete".
- **Release 0.9.1.2:** publicada em 30/12/2026 como pré-lançamento (tag `v0.9.1.2`, commit `9fa5276`), com o aviso de que não foi testada numa Steam Machine e com o passo a passo da instalação manual, que também está nos READMEs. Traz a correção do espaço livre na instalação. Uma pessoa relatou falta de espaço numa Steam Machine; não há contato com ela nem aparelho para testar. Causa provável: `DriveInfo` media a raiz da unidade, e no Proton `Z:` é a raiz do Linux, uma partição pequena. Agora `GamePackage.FreeSpace` mede a pasta (`GetDiskFreeSpaceExW`) e, se não conseguir, não bloqueia. O jogo em si nunca foi testado no Linux.
- **Escolhas do menu:** ficam em `BattlePod.ini`, ao lado do `BattlePod.exe`; a placa de vídeo, nas preferências do Windows. `Camera` está no mesmo arquivo, sem item no menu.
- **Fluxo de trabalho, definido pelo usuário:** mudança no código vai em branch nova a partir da `main`. Desde 30/12/2026, o assistente pode criar o PR com o `gh`, quando o usuário pede; o merge é sempre do usuário. Mudança só em documentos podia ir direto na `main`; desde 26/12/2026, o GitHub recusa push direto nela e exige PR para tudo.
- **Versão japonesa do jogo:** resolução, opções do jogo, bloqueio da câmera e pausa não funcionam nela, porque os endereços são outros.

As próximas seções detalham cada parte. As marcadas como histórico descrevem etapas superadas. De "Objetivo" até o fim, tudo é anterior ao `BattlePod.exe`: continuam valendo os "Cuidados", o protocolo JVS e o mapa dos controles.

## Histórico: caminho 1, modo Local (26/12/2026)

Etapa anterior ao `BattlePod.exe`. O modo Local continua disponível para comparação.

- O modo Local repete o ClientIO, mas passa `-TeknoParrotRoot Runtime` ao Live. O loader fica em `Runtime\openparrotx64\OpenParrotLoader64.exe`, cópia idêntica à do D:, e o script confere o SHA-256 antes de iniciar.
- `bngrw.dll`, `iDmacDrv64.dll` e a `OpenParrot64.dll` do D: não foram copiadas. O jogo funcionou sem elas em Runtime.
- Usuário confirmou jogo e controles no modo Local em 26/12/2026.
- Nas duas aberturas os três processos rodaram do C:, sem módulos do D:, com COM3 aberta e XInput no slot 0. Após fechar a primeira, o servidor saiu e o pipe foi liberado. A segunda abertura conectou normalmente.
- `Native write 109` seguido de `DISCONNECTED` no fim do jvs.log é o pipe interrompido ao fechar o jogo.
- Logs em `BattlePodStandalone\ClientIO\logs\<sessão>-local`. Referência com hashes em `BattlePodStandalone\Baseline\Local-20261226`.
- Acesso ao D: medido com o Process Monitor 4.21 (`Tools\Test-AcessoD.ps1 -AceitoEula`), 180 s cobrindo a abertura e o jogo em execução. Nenhum acesso a arquivos do D: por loader, RSLauncher, jogo ou servidor JVS (64.120 eventos desses processos na captura filtrada). O controle do teste detectou as consultas propositais ao D:. Dados em `BattlePodStandalone\AcessoD\20261226-010701`.
- Limites: a captura cobre só eventos de arquivos e processos, em uma sessão de 3 minutos. Não houve teste com o D: desconectado. Os modos Live, ClientIO e Standalone continuam usando o loader do D:.
- O `procmonc64` só publica o PML no fim da captura.

### Histórico: loader compilado do clone local

- `BattlePodStandalone\Build-Loader.ps1` compila o clone (commit fc8ba63) em `BattlePodStandalone\Loader\bin`, sem alterar o clone nem Runtime. Executável de 334.336 bytes, com as mesmas quatro dependências estáticas da referência.
- `Start-BattlePod-Compilado.ps1` usa esse loader. O modo Local e o loader de Runtime ficam preservados para retorno em caso de regressão.
- Diferença entre versões: o loader de referência é de julho de 2025 e não contém `TP_REMOTETHREAD`; ignora o valor definido pelo Live e injeta pelo ponto de entrada. A opção entrou no código em 28/09/2025 (09ce848). No código novo basta a variável não estar vazia, mesmo com valor 0, para trocar o método. Por isso o novo script não chama o Live e remove a variável no modo padrão.
- `-Injecao EntryPoint` (padrão) repete o método validado. `-Injecao RemoteThread` não funciona neste código e não deve ser usado.
- Falha do RemoteThread em 26/12/2026: `Failed to find KERNEL32.DLL in target process` e `Error 2b`. O loader cria o RSLauncher suspenso e procura kernel32.dll na lista de módulos do processo, mas ela ainda não aparece ali. A busca foi introduzida em 30/07/2026 (e9ec1d1). Antes, o código usava direto o endereço local de LoadLibraryW. A alternativa para esse caso existe só no x86. O loader encerra o RSLauncher ao falhar, e o jogo não chega a abrir.
- Primeiro teste, EntryPoint, 26/12/2026: conexão JVS em 16 s, COM3 aberta, XInput no slot 0, OpenParrot64.dll e BattlePodIO.dll carregadas no RSLauncher e no jogo, sem módulos do D:. O usuário confirmou o jogo funcionando com o loader compilado. Referência com hashes em `BattlePodStandalone\Baseline\Compilado-20261226`, incluindo o fonte do loader.

## Como cada parte funciona

### BattlePod.exe: inicializador próprio

- Objetivo combinado: port nativo independente. Recompilação estática descartada, porque o jogo já é um executável Windows x64.
- `BattlePod.exe`, na pasta do jogo, reúne o servidor JVS e a abertura do jogo em um processo. Não usa o OpenParrotLoader64 nem o servidor Live separado. O executável do `Instalar.ps1` requer o .NET 8 instalado; o da release já o leva embutido.
- Fontes em `App`, neste repositório. No início ficavam em `BattlePodStandalone\App`, compilados por `Build-App.ps1`, que reaproveitava `Controls.cs`, `NativeTransport.cs` e as DLLs de `ClientIO\bin`. `Respond` e `Encode` são cópias de `JvsStandalone\Program.cs`: mudanças no protocolo precisam ir para os dois.
- Método EntryPoint: cria o RSLauncher suspenso, espera o ponto de entrada, carrega a DLL na thread principal, restaura o contexto e libera o processo.
- Logs por sessão em `BattlePodStandalone\App\logs`: `launcher.log`, `jvs.log` e `client.log`. Falhas também aparecem em uma janela.
- Primeiro teste em 26/12/2026: conexão em 12 s, COM3 aberta, XInput no slot 0, DLLs carregadas no RSLauncher e no jogo, sem módulos do D:. O usuário confirmou que o jogo funciona.
- Fechamento: o jogo não tem opção de sair. `ExitControl.cs` encerra com Esc (ou a tecla de `ExitKey`, opcional no `BattlePod.ini`), só com o jogo em foco (ver a ressalva sobre a OpenParrot64.dll na seção da DLL própria), e com `BattlePod.exe --close`. Pedia o fechamento normal da janela e forçava após 3 s (comportamento atual em "Tela de saída"). Esc confirmado pelo usuário: jogo fechado em cerca de 1 s, sem processos restantes. O atalho Back+Start foi testado pelo usuário, não funcionou e foi removido a pedido dele: manter só o Esc.
- Referência com hashes em `BattlePodStandalone\Baseline\App-20261226`.

### Tela de saída

- Esc com o jogo em foco pausa e abre "Jogo pausado" por cima do jogo, sem tirar o foco (`ExitPrompt.cs`). Esquerda e direita (setas, direcional ou analógico esquerdo) escolhem entre Sair e Continuar; a opção selecionada fica amarela. Enter ou A confirma; Esc ou B volta ao jogo. Abre sempre em Continuar. O `launcher.log` registra o motivo de cada resposta. O jogo recebe comandos neutros do controle enquanto ela está aberta. Até a pausa existir, a tela perguntava "Deseja sair do jogo?", cancelava sozinha após 20 s ou ao trocar de janela, e o jogo seguia rodando atrás. `BattlePod.exe --close` fecha sem perguntar.
- Primeira tentativa, 26/12/2026: falhou. O jogo também reage ao Esc e fechou; o RSLauncher o reabriu; o servidor JVS atendia só uma conexão, e o jogo reaberto recebeu o erro 231 (pipe ocupado) e mostrou erro de PCB.
- Correções: a BattlePodGame.dll retira a tecla de saída das mensagens do jogo e do RSLauncher (variável `BATTLEPOD_EXIT_KEY`, definida pelo `BattlePod.exe`); o servidor JVS aceita nova conexão quando o jogo é reaberto; ao sair, o RSLauncher é encerrado antes do jogo, para não reabri-lo. O jogo tem até 8 s para fechar antes de ser forçado.
- Com `--openparrot` a tecla não é filtrada: o Esc continua fechando o jogo direto.
- Teste automático no jogo real em 26/12/2026, com teclas simuladas: Esc abre, Esc cancela e o mesmo processo continua; o jogo, fechado de propósito pela janela, foi reaberto e reconectou ao JVS; Esc e Enter fecharam em cerca de 1 s, sem processos restantes. O usuário confirmou essa versão, com A para sair e B para continuar (referência `Baseline\Pergunta-20261226`). Depois pediu a seleção com esquerda e direita, testou e confirmou (referência `Baseline\Selecao-20261226`).

### Pausa

- Desde 26/12/2026 (branch `pausa`), Esc pausa o jogo e abre "Jogo pausado", com Continuar e Sair. Substitui a pergunta "Deseja sair do jogo?" e não fecha mais sozinha após 20 s. Ao trocar de programa, a tela some, o jogo continua pausado e ela reaparece na volta.
- **Como funciona.** O `BattlePod.exe` liga o evento `BattlePod-Pause` do Windows. Em `StarWars.cpp`, a DLL o consulta em duas funções do jogo: `+43B110`, em que o motor (Unreal 3) pergunta se está pausado, e `+A21110`, que diz quantos trechos de som preparar (zero durante a pausa). Nada é gravado na memória do jogo. Vale só para a versão usada aqui; na japonesa, a tela abre, mas o jogo não para.
- **Não bloquear a mistura de som inteira (`+A26000`).** Foi a primeira tentativa: a fila de comandos do Wwise enche em segundos, e o jogo trava esperando por ela até a pausa acabar.
- Um Esc não foi reconhecido em um teste, causa não descoberta. A checagem de foco agora se repete enquanto a tecla está apertada; depois disso, oito de oito funcionaram.
- Testado no jogo real, na demonstração: pausado, imagem parada, som em zero e janela respondendo, inclusive após uns 25 s e com outro programa na frente; ao retomar, imagem e som voltam. O usuário testou e confirmou. O botão Start não pausa.

### Janela do launcher

- O usuário decidiu manter a janela do RSLauncher visível. Em 26/12/2026 o título passou a ser "BattlePodLauncher": a BattlePodGame.dll troca o texto em `CreateWindowExW` (`src\Main.cpp`). A classe da janela continua RSLauncher. Título confirmado pelo usuário (referência `Baseline\Titulo-20261226`).
- Teste automático no jogo real: título novo, conexão em 12 s e fechamento normal em cerca de 1 s.
- Nome no Gerenciador de Tarefas: o RSLauncher.exe não tem descrição interna, então vale o nome do arquivo. O `BattlePod.exe` abre `Launcher\BattlePodLauncher.exe`, cópia idêntica que ele mesmo cria ou refaz se estiver diferente do original. O RSLauncher.exe não foi alterado e precisa continuar na pasta. `--openparrot` e os scripts antigos usam o nome original; esses scripts só detectam o launcher novo pelo processo do jogo.
- Cuidado com ajustes do Windows por nome de arquivo: o registro tem `HIGHDPIAWARE` só para o RSLauncher.exe. Sem ele a janela do jogo muda de tamanho. O `BattlePod.exe` agora define `__COMPAT_LAYER=HighDpiAware`, sem mexer no registro. Detalhes em "Histórico: medições antes da escolha da resolução".

### Modo de tela

- Pedido do usuário: três botões de opção no menu, um por vez, na branch `tela-cheia`. Hoje os nomes seguem o idioma do menu; em português, Janela, Tela cheia sem borda e Tela cheia. **Windowed**: janela no tamanho da resolução. **Borderless full screen**: janela cobrindo a tela toda. **Full screen**: modo exclusivo.
- A escolha fica em `BattlePod.ini` (`Mode=`), vale também com `--play` e chega à DLL por `BATTLEPOD_MODE`. O padrão é `borderless`.
- No Borderless, a janela tem o tamanho da tela e a resolução escolhida vira o tamanho do desenho (`BATTLEPOD_RENDER`). `PresentCentered`, em `WindowedDx9.cpp`, põe a imagem no centro em 16:9 e pinta as sobras de preto, sem distorcer.
- Testado no jogo real em 26/12/2026, tela 2560x1600: janela 2560x1600 cobrindo a barra de tarefas, faixas pretas, demonstração 3D na proporção certa e pergunta de saída por cima do jogo. O usuário testou e confirmou em 26/12/2026.
- **Full screen (exclusivo)**, na branch `tela-cheia-exclusiva`. O DirectX assume o monitor na resolução e na frequência atuais da tela; a resolução do menu define o desenho. `MakeExclusive` e `PresentExclusive`, em `WindowedDx9.cpp`, copiam a imagem, ampliam em 16:9 e completam com preto. O motor do jogo continua achando que está em janela. Se o DirectX recusar na abertura, fica como borderless.
- **O monitor não muda de resolução.** Pedir 1920x1080 exclusivo falhou com `80070057` em 60 e 180 Hz e deixou a tela preta; 2560x1600, a nativa, funcionou. A causa não foi descoberta.
- **Não usar a tela cheia do próprio motor.** Ela grava `Fullscreen=True` em `SWArcSystemSettings.ini`, e a abertura seguinte pode parar com "Failed to create the D3D9 Device".
- **Alt+Tab no exclusivo.** O Windows mantinha o jogo por cima de tudo mesmo sem foco. `MinimizeWithoutFocus` o minimiza 200 ms depois de perder o foco.
- Testado no jogo real em 26/12/2026: NVIDIA e Intel, 180 Hz, ida e volta de Alt+Tab, abertura pelo menu, demonstração 3D e pergunta de saída por cima (as duas últimas na NVIDIA). O usuário testou e confirmou.

### Escolha da resolução

- Item da seção Gráficos, feito na branch `resolucao` (26/12/2026). Em 16:9, lista os tamanhos que cabem na tela, de 1280x720 a 3840x2160 (21:9 e 32:9: ver "Ultrawide"); o padrão continua 1920x1080. A escolha fica em `BattlePod.ini`, ao lado do `BattlePod.exe`, e também vale com `--play`. Código em `App\Resolution.cs`.
- **O jogo tem dois tamanhos separados.** A janela era sempre 1920x1080. O desenho é feito em 3520x1980 e reduzido para a janela, o que melhora a imagem e pesa mais na placa.
- **Origem.** Função `SWArcGame+9F8F60`, chamada por script cerca de 1 s após a abertura e de novo antes da demonstração: guarda o tamanho do desenho em `+14FF6B0` e `+14FF6B4` e chama a troca de tamanho (`+9DEC50`) com 1920 e 1080 fixos no código. Retorno da chamada em `+9F904D`.
- **Solução.** `ResizeHook` em `StarWars.cpp` altera só essa chamada: `BATTLEPOD_WINDOW` (janela, definida pelo menu) e `BATTLEPOD_RENDER` (desenho; nos modos Borderless e Full screen é a resolução do menu, e no Windowed fica o original do jogo). Vale só para a versão do jogo usada aqui; a japonesa tem outros endereços.
- `ResX=`/`ResY=` na linha de comando funciona, mas só até o script trocar o tamanho. Por isso não é usado.
- O jogo grava o último tamanho em `Documentos\My Games\UnrealEngine3\...\SWArcSystemSettings.ini` e o usa só no primeiro segundo da abertura seguinte.
- Medido no jogo real: janelas de 1280x720, 1920x1080 e 2560x1440 corretas; em 1920x1080 e 2560x1440, demonstração 3D completa e na proporção certa. Desenho reduzido para 1920x1080 também funciona, mas o uso da Intel ficou parecido (cerca de 90%); os quadros por segundo não foram medidos.
- O `client.log` registra `video CreateDevice/Reset` (tamanho do desenho pedido ao DirectX) e `resolucao original`.
- O usuário testou e confirmou em 26/12/2026.

### Histórico: medições antes da escolha da resolução

Texto anterior à implementação, mantido como histórico. Ver "Escolha da resolução".

O usuário quer poder mudar a resolução. Ainda não implementado nem testado; isto é o que foi medido e lido em 26/12/2026.

- **Medido.** Tela 2560x1600, escala do Windows em 150%:

| `HighDpiAware` | Tela que o jogo enxerga | Janela em pixels reais |
|---|---|---|
| Ligado (atual) | 2560x1600 | 1920x1080 |
| Desligado | cerca de 1707x1067 | 2561x1440 |

- **Isto muda a escala, não prova mudança de resolução.** Sem o ajuste, 2561x1440 dividido por 1,5 dá uma janela de cerca de 1707x960, que o Windows estica. A janela fica maior, mas a resolução interna do desenho não foi medida. Interruptor: a linha `__COMPAT_LAYER` em `App\Main.cs`. Para mudar a resolução de verdade, manter ligado.
- **Configuração do jogo.** `SWArcGame\Config\DefaultEngine.ini` tem `ResX=2560` e `ResY=1440` nas linhas 164-165 e 177-178 (a segunda dupla em `[SystemSettingsEditor]`). A janela medida é 1920x1080, então algo ignora ou substitui esse valor. Origem ainda desconhecida.
- **Linha de comando.** O executável do jogo contém `ResX=`, `ResY=` e `SETRES`, opções usuais da Unreal Engine 3. Não foi testado se funcionam nesta versão. A BattlePodGame.dll já intercepta o `CreateProcessW` com que o RSLauncher abre o jogo (`ES3XLauncherHook.cpp`), ponto natural para acrescentar esses argumentos.
- **Função interna.** `WindowResHook` em `StarWars.cpp` intercepta `imageBase + 0x9DEC50` e trocava largura e altura pelas da tela, com `Borderless Fullscreen=1` no `teknoparrot.ini`. Foi removida em 26/12/2026. Trocar esses valores por outros configuráveis é candidato forte.
- **DirectX 9.** `WindowedDx9.cpp` recebe `BackBufferWidth` e `BackBufferHeight` em `CreateDeviceWrap` e `ResetWrap`: bom lugar para registrar no log a resolução real do desenho.
- **Ordem sugerida.** 1) registrar a resolução real; 2) testar `ResX=`/`ResY=` na linha de comando; 3) se for ignorado, usar `WindowResHook`; 4) conferir mira, textos e proporção, pois a tela original pode exigir 16:9; 5) levar a escolha para o menu de opções.

### Abertura mais rápida

- Medido em 26/12/2026, do início do `BattlePod.exe` até a conexão JVS. Primeira abertura de cada série: 11,6 s antes, 8,4 s depois. Aberturas seguintes: 9,7 s antes, 6,5 s depois. A janela do jogo aparece cerca de 3 s mais cedo.
- Mudança: `ES3XLauncherHook.cpp` tinha cerca de 3 s de esperas fixas ao carregar a DLL no jogo. Agora confere a cada poucos ms se a thread chegou ao endereço esperado, com limite de 30 s, e detecta se o processo encerrou.
- Estabilidade: 7 aberturas seguidas com a DLL nova, todas com um só jogo, conexão JVS sem erros e fechamento normal. O usuário confirmou (referência `Baseline\Rapido-20261226`, que inclui o nome BattlePodLauncher no Gerenciador de Tarefas).
- O que resta não são esperas nossas: carregamento do jogo e cerca de 2,6 s entre abrir a COM3 e a placa JVS responder. O jogo tem um `Sleep(3000)` próprio (`SWArcGame+9DCE6C`) nessa fase; não foi alterado, por risco de voltar o erro de PCB.
- O `client.log` agora registra o horário de cada linha.

### Menu inicial

- `BattlePod.exe` abre uma tela própria (`App\StartMenu.cs`) antes do jogo. Enter, A ou clique confirma; Esc, B ou × fecha sem abrir nada nem salvar.
- **Seções**, na ordem pedida pelo usuário: Geral (idioma), Jogo (dificuldade, volumes, Free Play), Controles e Gráficos (placa de vídeo, resolução, tela). LB/RB ou Page Up/Page Down trocam de seção. O botão "Iniciar jogo" fica sempre visível, abaixo de uma linha de separação; Start ou F5 iniciam de qualquer item. Abre com o foco no botão.
- As escolhas são salvas em `BattlePod.ini` (`App\Settings.cs`) só ao iniciar o jogo. Só as chaves do menu são trocadas; o resto do arquivo é preservado.
- **Idioma do menu** (`App\Texts.cs`): muda na hora da escolha e vale também para a tela de pausa. As traduções não foram revisadas por falantes de russo, indonésio e tailandês. Mensagens de erro raras continuam só em português.
- Depois de iniciar, mostra "Iniciando..." e some quando a janela do jogo aparece, passando o foco para ele. O launcher só abre depois do botão.
- `BattlePod.exe --play` pula o menu, para atalhos. `--quiet` só esconde as janelas de erro.
- Cores comuns às janelas em `App\Theme.cs` (preto, cinza e amarelo).
- Teste automático no jogo real em 26/12/2026: Esc fecha o menu; Enter inicia; o foco vai para o jogo igual com e sem menu; janela em 1920x1080. O usuário confirmou (referência `Baseline\Menu-20261226`).

### Opções do jogo: dificuldade, volume, idioma e Free Play

- Branch `menu-opcoes`, 26/12/2026. No fliperama ficam no menu de operador, salvas em `Launcher\OpenParrot\{f,g}\TestModeData.bin`. O menu do BattlePod não altera esses arquivos: sem escolha no `BattlePod.ini`, mostra e usa o que está salvo neles.
- **Caminho.** `App\GameOptions.cs` passa as escolhas por variáveis de ambiente (`BATTLEPOD_DIFFICULTY`, `BATTLEPOD_VOLUME`, `BATTLEPOD_DEMO_VOLUME`, `BATTLEPOD_LANGUAGE`, `BATTLEPOD_FREE_PLAY`). `ReadOptionHook`, em `StarWars.cpp`, intercepta no RSLauncher a função `+45CD0`, que lê uma opção pelo nome, e devolve a escolha. O launcher publica os valores na memória compartilhada `RSSharedData`, que o jogo lê: `+1B4` e `+1B8` custos, `+1BC` dificuldade, `+1E8` e `+1EC` volumes, `+1F0` idioma. O `client.log` registra "opcao X: salva N, usada M".
- **Dificuldade.** Muda a vida da nave (`Health` de `SWArcPrimaryPawnLeash`); não foi encontrado outro efeito. Medido na missão Yavin: Sem morrer 100.000.000, Fácil 100, Muito difícil 50. As tabelas vistas na memória são 130/100/75/50 (Fácil a Muito difícil) e uma com 100/100/75/50, que combina com o medido em Yavin. A tabela do `DefaultGame.ini` (130/100/75/60) não é a que valeu ali.
- **Idioma.** O launcher abre o jogo com `-Language=XXX`. Só inglês, espanhol, russo, indonésio e tailandês têm textos na pasta do jogo, e só para o aviso inicial, missões e legendas; o título continua em inglês. Português é só do menu: o jogo recebe inglês. Em russo, foi confirmado o parâmetro, não uma tela traduzida.
- **Volume da demonstração.** Medido: 0 fica mudo, 15 no máximo.
- **Free Play.** É custo zero. Desligado, valem os custos salvos (3 fichas para começar, 2 para continuar). A DLL também força a leitura do custo (`+4DBAF`), porque o menu de operador salvo tem Free Play ligado. No `testmode.xml`, ON e OFF valem "true", então desligar por lá não funciona.
- **Fichas.** Back no controle ou 5 no teclado (só com o jogo em foco) somam no contador do comando JVS 0x21, em `JvsServer.cs`; 0x30 desconta. Testado com a tecla 5: três fichas, e a partida começou sozinha. O Back não foi testado no jogo.
- **`teknoparrot.ini` não é mais usado**, a pedido do usuário. O jogo abriu normalmente com o arquivo renomeado. Os valores que ele tinha viraram fixos na DLL; as inversões passaram para a seção Controles do menu, e `ExitKey` é opcional no `BattlePod.ini`. Só o modo `--openparrot`, com a DLL antiga, ainda o lê.
- Nada disso vale na versão japonesa, que tem outros endereços.

### Controles

- Seção do menu feita em 26/12/2026 (`App\ControlsPage.cs`; botões e leitura em `App\Controls.cs`). Troca os botões de atirar, arma secundária, mudar visão, iniciar e ficha, inverte a mira vertical e o acelerador e restaura o padrão.
- No `BattlePod.ini`: `ButtonFire`, `ButtonSecondary`, `ButtonView`, `ButtonStart`, `ButtonCoin` (nomes em `PadButtons.Names`), `ReverseY` (padrão `on`, como no antigo `teknoparrot.ini`) e `ReverseThrottle` (padrão `off`). Nome desconhecido vale o padrão.
- **Botão já usado por outra ação da lista:** as duas trocam entre si. **Botões do operador** (L3 teste, R3 serviço, direcional cima/baixo, X) são fixos e perdem a função se escolhidos para uma ação.
- **HOTAS (30/12/2026, branch `hotas`; experimental).** Pedido do usuário, que não tem um. Escolhido em "Tipo de controle", lista suspensa no alto da seção Controles, separada do mapeamento (`MenuPage.Header`; `Controller=hotas` no `BattlePod.ini`); o padrão é o Xbox. `App\Hotas.cs` lê pelo SDL 3.4.22 (`SDL3.dll`, baixada e conferida no `Compilar.ps1`, fica ao lado da `BattlePodIO.dll`), numa thread própria. O `Controls.With` põe os eixos do HOTAS por cima dos do controle; o que faltar continua vindo do controle, e os botões dos dois valem. Qualquer falha só desliga o HOTAS.
  - **Configuração pelo menu** (`ControlsPage`, `HotasReader.Detect`): o eixo precisa andar bastante e parar perto do fim por 0,4 s, para soltar o manche ou recuar a alavanca antes não valer como comando. Botão já apertado não conta. Os comandos ficam como `HotasX=axis1@Nome` ou `auto`. As inversões da lista do Xbox não valem para o HOTAS.
  - **Testado só com aparelhos virtuais do SDL**, no autoteste, inclusive a configuração pelo menu. Em 30/12/2026, um teste avulso com o XInput do SDL desligado abriu o controle do usuário (Flydigi Vader 5 Pro) pelo DirectInput, com 5 eixos, 10 botões e 1 direcional; nenhum HOTAS real foi testado. Esse controle também expõe dois canais vazios do fabricante, que o `HotasReader` ignora. A escolha automática é um palpite: último eixo em aparelho único, terceiro em acelerador separado.

- **Menu do gabinete (30/12/2026).** Segurar L3 durante o jogo abre o menu de operador do fliperama. O usuário relatou que abri-lo sem querer reinicia o jogo e o tira do modo sem borda. A seção Jogo do menu tem a opção `OperatorMenu` (`on` ou `off` no `BattlePod.ini`), desligada por padrão. Ela e o Free Play aparecem como chave (`MenuKind.Switch`). O `Controls.Map` deixa de enviar o botão de teste quando ela está desligada. R3, direcional e X continuam como antes.
- Na espera pelo novo botão, Esc no teclado cancela, e ela desiste sozinha após cerca de 6 s. A navegação do menu não muda: A confirma, B volta.
- O autoteste cobre troca, cancelamento, gravação e restauração. No jogo real, uma mudança feita pelo menu foi gravada e usada. O usuário testou e confirmou.

### Ícone e logotipo

- Em `App\Recursos`, feitos a partir de uma imagem fornecida pelo usuário, com o fundo branco tornado transparente. `BattlePod.ico` (16 a 256 pixels) é o ícone do `BattlePod.exe` e da janela do menu. `BattlePod.png` (284x178) é o logotipo no alto do menu, embutido no programa. O rodapé do menu traz um aviso de marcas e de projeto não oficial (`Texts.Legal`), a pedido do usuário.

### Escolha da placa de vídeo

- Pedido do usuário: item do menu, em lista (seção Gráficos). Com uma placa, só mostra o nome; com duas, permite escolher. Código em `App\Graphics.cs` (placas e preferência) e `App\MenuState.cs` (navegação). Cima/baixo move, Enter/A abre e confirma, Esc/B fecha a lista; também funciona com o mouse.
- O jogo usa Direct3D 9, em que o Windows decide a placa. O menu grava a preferência por aplicativo do próprio Windows (a mesma de Configurações > Tela > Elementos gráficos): `HKCU\Software\Microsoft\DirectX\UserGpuPreferences`, valor com o caminho do `SWArcGame-Win64-Shipping.exe`, `GpuPreference=1;` (economia) ou `2;` (alto desempenho). Outras opções do mesmo valor são preservadas. Só grava ao iniciar o jogo e quando há mais de uma placa.
- Os nomes vêm do DXGI (`EnumAdapterByGpuPreference`): a primeira placa de cada preferência. Por isso a lista tem no máximo duas; três ou mais placas não são cobertas.
- Sem escolha gravada, o Windows usava a Intel; o menu sugere a de alto desempenho. `--play` não altera a preferência.
- Medido no jogo real em 26/12/2026, escolhendo pelo menu: Intel com 96% de uso 3D e NVIDIA sem uso; NVIDIA com 19% e 572 MB dedicados, e a Intel com 11%, provavelmente para exibir a imagem na tela. Janela em 1920x1080 e conexão JVS normal nos dois casos. O usuário testou e confirmou.
- Na primeira rodada do teste automático a escolha da Intel não foi registrada. Não se repetiu nas 5 sequências sem abrir o jogo nem na rodada seguinte; a causa não foi confirmada. Foi corrigido um caso possível: aviso de movimento com o mouse parado sobre a lista desfazia a escolha do controle.

### Câmera do computador

- **Origem.** Ao abrir, o script `SWArcGame.PreBeginPlay` sempre cria `SWArcWebCam`, que chama `Activate` (`SWArcGame+9FC740`). A rotina `+9FC380` pega a primeira câmera do PC e captura em 640x480 pela `nbamMfCapture.dll`. O jogo a usa para vídeo ao vivo e foto do jogador e para o teste do operador. Não se sabe em quais fases a foto aparece.
- **Decisão do usuário em 26/12/2026:** bloqueada por padrão, para não preocupar os jogadores, sem retirar nada do jogo, caso o uso real apareça depois.
- **Solução.** `BlockCamera`, em `StarWars.cpp`, faz `+9FC380` sair pelo caminho de falha do próprio jogo antes de procurar câmeras e sem o aviso de erro de 3 s. Vale só para a versão do jogo usada aqui; a japonesa não é bloqueada.
- **Para religar:** `Camera=on` no `BattlePod.ini`, ao lado do `BattlePod.exe`. Não há item no menu. O `launcher.log` mostra "Câmera: bloqueada" ou "liberada"; o `client.log` confirma o que a DLL fez.
- Testado no jogo real em 26/12/2026, branch `camera-desativada`: com `Camera=on` o processo carrega `FrameServerClient.dll` e `MFSENSORGROUP.dll`; bloqueada, não carrega. Abertura, demonstração e saída normais. O usuário testou, confirmou e manteve desligada por padrão.

### Pasta principal do código

- `<Projetos>\BattlePod_Recomp`, criada em 26/12/2026 como `BattlePod` a pedido do usuário. Não contém o jogo. Compila sozinha com `Compilar.ps1`; o `README.md` explica a organização.
- Fora da `GameDll`, que deriva do OpenParrot, nenhum arquivo próprio tinha trechos em comum com os clones do OpenParrot e do TeknoParrotUI, além de linhas padrão do .NET e do Windows. O servidor JVS, porém, foi escrito com o TeknoParrotUI como referência; os créditos e avisos estão no `README.md`.
- **É a pasta principal desde 26/12/2026.** Editar lá, inclusive estas notas (`Docs\RECOMP_NOTES.md`), e usar `Instalar.ps1`, que compila, testa, troca o `BattlePod.exe` e a BattlePodGame.dll e copia as notas para a pasta do jogo. Os fontes em `BattlePodStandalone` ficaram como registro. Está no GitHub (ver "GitHub").
- A GameDll entrou no repositório em 26/12/2026, em `GameDll`, e é compilada pelo `Compilar.ps1`. Duas aberturas do jogo com essa compilação: conexão sem erros e fechamento normal. Ao mudar arquivos dela, atualizar `GameDll\NOTICE.md`.

### Versão do jogo e montagem do zero

- **Versão usada: 1.00 (2014), Namco ES3.** Identificada em 26/12/2026: `SWArcGame-Win64-Shipping.exe` compilado em 26/11/2014 e `RSLauncher.exe` em 27/11/2014; só as 5 fases originais (Yavin, Hoth, Endor, Estrela da Morte II e Graveyard). O número 1.00 vem do nome do zip; não foi encontrado nos arquivos.
- **Existe outra versão, "The Force Awakens" (1.10, ES3X)**, com a fase Batalha de Takodana. Testada em 26/12/2026: a cópia do usuário é a japonesa (`DSW110_JP`), a mesma que a GameDll já identificava. Launcher, vídeo e JVS funcionam, mas o jogo para em "18-22 USB DONGLE ERROR 2". O trecho da chave é igual ao do OpenParrot original, e o TeknoParrotUI usa o núcleo fechado para ela. **Decisão:** não criar um contorno novo para a proteção. Retomar só se o OpenParrot publicar suporte. A instalação reconhece a 1.10 e avisa que não funciona.
- **Comparação com um zip da 1.00 obtido à parte pelo usuário:** os 589 arquivos do zip são idênticos (tamanho e CRC32) aos da pasta em uso. O zip tem a marca `[TP]` (TeknoParrot) no nome, portanto não prova ser uma cópia original da cabine. Cinco arquivos têm data de 2020 na pasta em uso e podem ter sido alterados antes de chegar a nós: `Startup.upk`, `SWArcGame.upk`, `DefaultEngine.ini`, `BaseEditor.ini` e `BaseSystemSettings.ini`.
- **Montagem do zero, confirmada pelo usuário:** os 589 arquivos do zip mais 3 nossos bastam: `BattlePod.exe` na raiz, `BattlePodStandalone\ClientIO\bin\BattlePodIO.dll` e `BattlePodStandalone\GameDll\bin\BattlePodGame.dll`. `BattlePodLauncher.exe`, `BattlePod.ini` e os dados em `Launcher\OpenParrot` são criados sozinhos. Hoje a tela de instalação faz essa montagem (ver "Instalação e release").
- **O `Instalar.ps1` ainda não serve para uma pasta limpa:** ele copia antes as DLLs anteriores, que não existem nela. Para uma pasta limpa, usar a release.

### Instalação e release

- **Quando aparece:** o `BattlePod.exe` não encontra `Launcher\RSLauncher.exe` na própria pasta. A tela (`App\InstallWindow.cs`) recebe um `.zip` ou uma pasta, pelos botões, digitando ou arrastando. Tem escolha de idioma, que passa para o menu. No fim, informa que a origem pode ser excluída e abre o menu; por decisão do usuário, não oferece excluir.
- **Modo de tela padrão:** `borderless`, a pedido do usuário (antes era `windowed`). Vale só para quem não tem `Mode` no `BattlePod.ini`.
- **Pasta do jogo:** agora é sempre a do `BattlePod.exe`. Antes, o programa também procurava nas pastas acima.
- **Cópia (`App\GamePackage.cs`):** aceita o jogo dentro de uma subpasta; confere espaço livre, tamanho e, no zip, o CRC32; recusa caminhos para fora do destino. Nunca traz `BattlePod.exe`, `BattlePod.ini`, `BattlePodStandalone`, `Licencas` nem `README.txt` do pacote. O `RSLauncher.exe` vai por último: se o programa for interrompido, a tela aparece de novo. Cancelar ou falhar apaga só o que a cópia criou.
- **Versão:** reconhece a 1.00 pelo CRC32 dos dois executáveis. Com outra, avisa e deixa instalar.
- **Release (`Publicar.ps1`):** `BattlePod.exe` com o .NET embutido (cerca de 66 MB), as duas DLLs, `README.txt` (feito de `Docs\README-release.txt`) e licenças. Gera também `bin\release\BattlePod-<versão>.zip`, sempre da pasta limpa, para nunca levar o jogo. O `Instalar.ps1` continua usando o executável pequeno, que precisa do .NET 8 instalado.
- **Para publicar uma versão nova:** 1) mudar `Version` no `App.csproj`, em branch, e fazer o merge; 2) rodar o `Publicar.ps1` em um clone novo da `main`, para o zip ter exatamente o que está no GitHub; 3) criar a release com a tag `v<versão>` e anexar o zip. Com `gh release create`, usar `--prerelease` e o commit completo em `--target`. Publicar só quando o usuário pedir.
- **Scripts do fabricante (`.ps1`):** a instalação não os copia mais. Não executar: o `init.ps1` altera firewall, discos e BitLocker; o `setip.ps1`, da 1.10, muda o IP do computador.
- **Proteções do Windows na GameDll:** o launcher só pode abrir o jogo (`CreateProcessWHook`) e não consegue reiniciar o computador (`ExitWindowsHook`).
- **Versão do programa:** só em `App\App.csproj` (`Version`); mudar a cada release. A última publicada é a 0.9.1.2; a branch `hotas` está como 0.9.3. O usuário escolhe o número. O quarto número só aparece no menu se não for zero. Começou em 0.9.0, para não ser confundida com a versão 1.00 do jogo e deixar a 1.0 para a publicação.
- **Privacidade:** os dados de depuração do `BattlePod.exe` levavam o caminho das pastas de quem compilou, com o nome do usuário do Windows. Corrigido com `PathMap` e `EnableSourceLink` no `App.csproj`, antes da primeira release. Eles vão compactados: uma busca simples no arquivo não os mostra. O `Publicar.ps1` os abre e para com erro se achar o caminho do repositório ou a pasta do usuário.
- **Fora da release:** o jogo exige Visual C++ 2010 SP1 x64 e DirectX de junho de 2010. A tela avisa se faltarem. A `BattlePodIO.dll` passou a ser compilada com `/MT`, para não exigir o Visual C++ 2015 ou mais novo.
- **Testado em 26/12/2026** com o zip da 1.00: cancelamento no meio removeu tudo; instalação em 22 a 38 s, 589 arquivos idênticos; menu aberto com o foco. A partir do zip da release, em português e com uma pasta real como origem: 17 s, arquivos idênticos, origem intacta. Não testado em computador sem os componentes.

### GitHub

- Desde 26/12/2026 o projeto fica em `<Projetos>\BattlePod_Recomp`, clone de https://github.com/danielgalvani/BattlePod_Recomp (privado). Substitui a pasta `BattlePod`. O histórico foi recomeçado para não levar caminhos pessoais; nestas notas, `<Projetos>` é a pasta que contém este clone e a do jogo.
- Decidido pelo usuário: GPL-3.0 para tudo; GameDll no repositório; commits com o perfil dele, pelo e-mail noreply do GitHub; "sem fins lucrativos" confirmado. O primeiro commit ficou com o autor genérico "BattlePod".
- Antes de tornar público: revisar o que a GameDll traz do OpenParrot e trocar o ícone e a imagem do menu, que são o logotipo oficial, por arte própria.
- PRs já na `main`: 1 (resolução e Borderless), 2 (Full screen exclusivo), 3 (câmera), 4 (pausa), 5 (seções do menu e opções do jogo), 6 (controles, ícone, logotipo e aviso de marcas), 7 (instalação do jogo e release), 8 (versão no menu), 9 (caminhos pessoais fora do executável), 10 e 11 (documentação do usuário; README em inglês e em português), 13 (proteções do Windows e ultrawide; versão 0.9.1), 14 (menu do gabinete; versão 0.9.1.1), 15 (espaço livre na instalação; versão 0.9.1.2), 16 (instalação manual nos READMEs), 17 (HOTAS; versão 0.9.3). A placa de vídeo entrou direto na `main`, antes de o fluxo com branch ser combinado.

### Ideias em aberto

Só o ultrawide foi feito; as outras não foram iniciadas.

- **Ultrawide (feito em 30/12/2026, no PR 13; ninguém testou ainda num monitor ultrawide).** O menu tem a proporção (16:9, 21:9 ou 32:9), e a lista de resoluções mostra só as dela que cabem na tela. 21:9: 2560x1080, 3440x1440, 3840x1600 e 5120x2160. 32:9: 2560x720, 3840x1080 e 5120x1440. No `BattlePod.ini` só a resolução é salva; a proporção sai dela.
  - **Como o jogo desenha:** duas câmeras giradas 45 graus para cada lado, com 90 graus cada, uma em cada metade da imagem (herança do domo). No fim, uma passada usa um mapa (textura de 1920x1080, posição em B + G/256 e R + A/256) para juntar as duas numa imagem plana. Em 16:9 ele mostra só 60 dos 90 graus de cada lado. Placar, mira, legendas, telas cheias e vídeos são painéis 3D vistos pelas mesmas câmeras.
  - **Solução:** `PerspectiveHook` (`StarWars.cpp`, +516110, retorno +5305BE) devolve às câmeras a altura de 16:9; `ExtendWarpMap` (`WindowedDx9.cpp`) estende o mapa para os lados e mantém o miolo 16:9. As faixas pretas seguem a proporção escolhida. Em 16:9 nada disso é ligado.
  - **Testado com botões automáticos:** 2560x1080 em janela até o começo da fase da Estrela da Morte; até o título em Borderless, Full screen e 3840x1080. O 16:9 continuou igual.
  - **Limites:** telas cheias (seleção de missão, vídeos) ocupam pouco mais que o centro 16:9, com o cenário aparecendo nas laterais. O serrilhado perto das bordas, leve em 16:9, fica mais visível, porque ali cada câmera tem menos pontos; mudar o filtro do mapa não ajuda.
- **Domo virtual para Meta Quest (pedido do usuário em 26/12/2026, para o futuro).** O jogo roda no PC, e o Quest mostra a imagem num domo em volta do jogador, como na cabine original, com a cabeça livre para olhar ao redor. É avaliação; nada foi testado.
  - **Caminho provável:** a GameDll já intercepta a imagem do DirectX 9 (`WindowedDx9.cpp`). Copiá-la para um programa separado, em OpenXR, que a projeta no domo. Os controles do Quest poderiam virar manche e acelerador pelo servidor JVS.
  - **Limite:** a imagem continua plana, sem profundidade 3D.
  - **Antes de começar:** o usuário testa o jogo numa tela virtual (Steam Link ou Virtual Desktop), em tela cheia sem borda, para avaliar atraso e conforto. Falta saber o modelo do Quest. Depois, protótipo só com imagem e movimento da cabeça.
  - **VR completo (reavaliado em 30/12/2026; só anotado, a pedido do usuário; nada foi testado).** Ficou mais viável do que parecia, porque o jogo já desenha a cena duas vezes por quadro, com duas câmeras giradas 45 graus para cada lado (ver "Como o jogo desenha").
    - **Ideia:** apontar as duas para a frente e afastá-las a distância entre os olhos. Cada uma vira um olho, com 90 graus na horizontal e custo parecido com o atual. O `PerspectiveHook` já altera a lente delas.
    - **Falta descobrir:** onde o jogo define a posição e a direção das câmeras (decisivo, também para o movimento da cabeça); se o cenário aparece completo fora da visão original; como ficam placar, mira e vídeos, que são painéis 3D feitos para as câmeras atuais; fluidez (o Quest trabalha a 72 Hz ou mais) e enjoo.
    - **Primeiro teste, sem o Quest:** apontar as duas para a frente, com a distância entre os olhos, e ver as duas imagens lado a lado no monitor. Se não der, seguir com o domo.
    - **Para o domo:** as duas câmeras juntas já cobrem 180 graus; a tela 16:9 mostra só 120.
    - O UEVR não serve, pois só atende Unreal 4 e 5, e o jogo é Unreal 3.
- Pausar também pelo controle. O Start já é um comando do jogo.
- Ao sair do jogo, voltar ao menu inicial em vez de fechar tudo.
- Opção de qualidade (tamanho do desenho) no modo Windowed.

### BattlePodGame.dll: DLL própria

- Objetivo do usuário: ter uma DLL própria como base para melhorias. Fontes em `GameDll`, neste repositório, com cópia própria dos arquivos usados e licença GPL-3.0 (`LICENSE`, `NOTICE.md`). O clone do OpenParrot não foi alterado. Compilada pelo `Compilar.ps1`. No início ficava em `BattlePodStandalone\GameDll`, com `Build-GameDll.cmd`.
- Tem 506.880 bytes, contra 927.744 da OpenParrot64.dll. Reconhece só os executáveis do Star Wars e não altera outros programas.
- Módulos globais do OpenParrot que agem neste jogo e foram mantidos: COM3 (`amJvs.cpp`), modo janela em DirectX 9 e DXGI, e bloqueio do DirectInput. `src\Main.cpp` substitui a entrada, a identificação do jogo e o módulo global.
- A OpenParrot64.dll tem uma thread própria que lê Esc e Pause sem verificar o foco e encerra o jogo com taskkill. Com ela, Esc em outro programa também pode fechar a partida. A DLL nova não inclui essa thread: o fechamento fica só no `BattlePod.exe`, e a tecla Pause deixa de funcionar.
- É o padrão do `BattlePod.exe`. `BattlePod.exe --openparrot` usa a OpenParrot64.dll, para comparação.
- Primeiro teste em 26/12/2026: conexão em 12 s, COM3 aberta, XInput no slot 0 e só as DLLs próprias carregadas nos dois processos. O usuário confirmou o jogo, e o Esc fechou normalmente. Som confirmado. Esc com outro programa em foco não fecha o jogo; com o jogo em foco, fecha.

Referência com hashes em `BattlePodStandalone\Baseline\GameDll-20261226`. Essa cópia é anterior à confirmação de saída. A última cópia em `Baseline` é `Menu-20261226`; desde então, a referência é o histórico do Git.

## Histórico: retomada em 24/12/2026 — caminho 1 aprovado

Sessão encerrada em 23/12/2026. O usuário confirmou jogo e controles nas três versões. Usar **ClientIO** como referência para o próximo teste. As seções abaixo desta retomada registram o histórico, inclusive pendências que já foram resolvidas.

- Pasta do jogo em uso — `<Projetos>\Star Wars Battle Pod`. Trabalhar sempre nesta cópia. Preservar a instalação do D:.
- Standalone original — `Start-BattlePod-Standalone.ps1`. Servidor JVS em C# e OpenParrot compilado localmente.
- Live — `Start-BattlePod-Live.ps1`. BattlePodIO.dll no servidor JVS .NET 8.
- ClientIO — `Start-BattlePod-ClientIO.ps1`. BattlePodIO.dll de 18.944 bytes no servidor, no RSLauncher e no jogo. COM3 confirmada pelo log do jogo. Mantém OpenParrot64.dll completo de 927.744 bytes em `BattlePodStandalone\ClientIO\bin`. Controle XInput no slot 0. A interface do TeknoParrot já é dispensável.
- Backups em `BattlePodStandalone\Baseline`, incluindo `Live-20261223` e `ClientIO-20261223` com hashes. A cópia ClientIO usa caminhos relativos a Projetos. Os backups dependem da instalação do jogo.

### Código-fonte do loader e forks verificados

O clone local de [teknogods/OpenParrot](https://github.com/teknogods/OpenParrot/tree/master/OpenParrotLoader) já contém `..\OpenParrot\OpenParrotLoader\OpenParrotLoader.vcxproj`, `premake5.lua` e os fontes em `src`. O projeto local usa v143 (Visual Studio 2022) e define o alvo x64 `OpenParrotLoader64.exe`. O repositório original indica GPL-3.0.

Os forks [ProjectAsakura/OpenParrot](https://github.com/ProjectAsakura/OpenParrot/tree/master/OpenParrotLoader) e [davidzech/OpenParrot](https://github.com/davidzech/OpenParrot/tree/master/OpenParrotLoader) contêm o fonte e a configuração x64. Na consulta, o arquivo premake5.lua do loader era idêntico nos três repositórios. O main.cpp dos dois forks era igual entre eles e diferente do original. Não foi verificada a disponibilidade de executáveis prontos nesses forks.

Primeiro validar o caminho 1 com o binário conhecido para isolar o efeito da mudança de pasta. Depois, avaliar uma compilação separada do clone local e comparar seu comportamento com o binário de referência usando o mesmo ClientIO. Ainda não compilamos nem testamos esse loader. A equivalência com o executável do D: permanece em aberto.

### Histórico: retirar a dependência do D: mantendo o loader

O caminho 1 foi escolhido e ainda não foi executado. O caminho 2, eliminar o próprio loader, fica para outra etapa. Adiar também novos cortes na DLL até validar a mudança de pasta.

1. Conferir a referência ClientIO e preservar os três scripts existentes. O script ClientIO chama Live com `-OpenParrotBuild`. Live ainda usa `D:\Emulation\Tecnoparrot` como valor padrão de `TeknoParrotRoot`, acrescenta `openparrotx64\OpenParrotLoader64.exe` e usa o diretório do loader como pasta de trabalho.
2. Preparar um inicializador separado com caminhos relativos a `$PSScriptRoot`. Copiar o loader para `Runtime\openparrotx64\` no projeto, mantendo o subdiretório esperado pelo Live. Usar a raiz local Runtime no novo modo. Preservar a seleção das DLLs ClientIO, a configuração do controle e a ordem de inicialização do servidor JVS.
3. O loader inspecionado tem 194.048 bytes. O dumpbin mostrou apenas KERNEL32.dll, VERSION.dll, ntdll.dll e SHLWAPI.dll como dependências estáticas. Também há bngrw.dll, iDmacDrv64.dll e outra OpenParrot64.dll no D:. A necessidade desses arquivos em tempo de execução ainda é desconhecida. Evitar substituir a compilação ClientIO pela DLL do D:.
4. Com o jogo fechado, testar o novo modo pelo C:. Conferir os caminhos dos processos e módulos e observar acessos a arquivos durante inicialização e partida. Só declarar independência do D: com evidência suficiente. Conferir abertura da COM3, ausência do erro 03-01 I/O PCB, apresentação, Start, mira, aceleração, A e RT. Fechar e abrir de novo para validar a liberação do canal JVS.
5. Consultar `BattlePodStandalone\ClientIO\logs\<sessão>\client.log` e `BattlePodStandalone\Live\bin\x64\jvs.log`. Guardar o log antes de uma nova partida. Em caso de regressão, voltar ao ClientIO validado. Após confirmação do usuário, registrar resultado e salvar nova referência com hashes.

Atualizado em 23/12/2026.

## Objetivo

Executar a cópia em `<Projetos>\Star Wars Battle Pod` sem depender da interface do TeknoParrot e, futuramente, sem depender do backend dele.

## Estrutura

- Executável Unreal x64: `Binaries\Win64\SWArcGame-Win64-Shipping.exe`
- Launcher: `Launcher\RSLauncher.exe`
- Assets: `SWArcGame\CookedPCConsole`
- Configuração: `BattlePod.ini`, `SWArcGame\Config`, `Launcher\testmode.xml`. `Launcher\teknoparrot.ini` só é lido pela OpenParrot64.dll
- Sistema arcade original: `AMCUS\AMAuthd.exe`, `AMCUS\AMUpdater.exe`, HASP/Sentinel

## Descobertas

1. Na execução direta apareceu uma janela "Message". O erro 03-01 foi observado com OpenParrot standalone.
2. O perfil do TeknoParrot usa `NamcoMachStorm`, `OpenParrot`, `RSLauncher.exe` e arquitetura x64.
3. A cópia em `C:` funciona quando o TeknoParrot aponta o `GamePath` para `C:`. Os assets estão corretos.
4. OpenParrot carrega `OpenParrot64.dll` no `RSLauncher` e no `SWArcGame`.
5. O módulo específico está em `OpenParrot\OpenParrot\src\Functions\Games\ES3X\StarWars.cpp`.
6. Esse módulo instala hooks de `CreateProcessW`, HASP, `COM3`, cria `OpenParrot\f/g` e faz o relay JVS.
7. O cliente OpenParrot conecta em `\\.\pipe\TeknoParrot_JVS` e usa a memória compartilhada `TeknoParrot_JvsState`.
8. O servidor do pipe não está no OpenParrot; ele está no TeknoParrotUI.
9. Os marcadores `Launcher\OpenParrot\starwars_hook_marker.txt` e `starwars_game_marker.txt` confirmaram que os hooks entram no launcher e no jogo.

## Build do OpenParrot

Foi instalado o Visual Studio 2022 Build Tools com MSVC x64 e Windows SDK. O Premake gera `vs2019`; os projetos foram ajustados de `v142` para `v143`.

DLL compilada:

`<Projetos>\OpenParrot\build\bin\release\OpenParrot64.dll`

## Launchers

`Start-BattlePod-Standalone.ps1` inicia o loader, usa a DLL OpenParrot compilada, aponta para o `RSLauncher.exe` em `C:` e inicia o servidor JVS local.

Executar:

```powershell
powershell.exe -ExecutionPolicy Bypass -File .\Start-BattlePod-Standalone.ps1
```

`Start-BattlePod-TeknoCLI.ps1` tenta usar o backend minimizado. Só foi confirmado o perfil pela interface com GamePath em C:.

## Servidor JVS standalone

Arquivos:

- `JvsStandalone\JvsStandalone.csproj`
- `JvsStandalone\Program.cs`
- `JvsStandalone\NuGet.Config`

DLL:

`JvsStandalone\bin\Controls\net8.0-windows\JvsStandalone.dll`

O servidor cria `TeknoParrot_JVS`, remove escaping `D0 CF`/`D0 DF`, recebe pacotes JVS e responde reset, endereço, versões, recursos, entradas e créditos.

O primeiro servidor já produziu progresso: o jogo passou a mostrar os logos Bandai Namco e Unreal antes do erro. Isso prova que o pipe está sendo aceito parcialmente.

Log:

`JvsStandalone\bin\Controls\net8.0-windows\jvs.log`

O quadro decodificado tem size + 3 bytes. F0 limpa o primeiro inteiro da memória compartilhada e fica sem resposta. F1 01 grava 1 nesse inteiro e envia E00003010105. O payload vazio ainda exige status, relatório e checksum.

Teste real de 23/12/2026 às 21:40 com a cópia em C: passou por F1, versões 11/12/13, identificação 10, recursos 14, comando 15 e Namco 70 18. Entrou em consultas combinadas 20/21/22/32. O log registra os primeiros 200 quadros e depois um a cada mil. Cada início substitui o log.

O launcher aguarda um evento de prontidão. O servidor encerra após 60 s sem conexão inicial ou assim que o cliente desconecta. A versão antiga reutilizava um pipe quebrado, mantinha o nome ocupado e gravava erros em loop. A correção passou em dois ciclos consecutivos e na detecção de pipe ocupado. Consulte jvs-startup.log na pasta da DLL se a inicialização falhar. Teste isolado com `JvsStandalone\bin\Controls\net8.0-windows\JvsStandalone.exe --test`. Use `--probe` para uma leitura ou `--monitor` até Ctrl+C. Nunca encerrar todos os processos dotnet.

## Próximo passo da fase inicial (histórico)

O usuário confirmou a apresentação sem erro de PCB. A versão anterior em bin/Release envia controles neutros. Reiniciar pelo script standalone para usar bin/Controls. O loader ainda vem de D:.

Controls.cs implementa XInput com reconexão; na época, lia as inversões de Launcher/teknoparrot.ini. Start inicia, esquerdo mira, direito vertical acelera/freia, RT dispara, A é a arma secundária, direcional esquerdo muda a câmera, cima/baixo navegam e X confirma. L3 aciona Test e R3 Service. Créditos continuam zerados com FreePlay configurado. Testes simulados passaram e a leitura física detectou slot 0 em repouso. Falta validar os controles durante a partida.

## Comandos úteis

Build do servidor:

```powershell
cd '<Projetos>\Star Wars Battle Pod\JvsStandalone'
$env:DOTNET_CLI_HOME=(Join-Path (Get-Location) '.dotnet-home')
$env:APPDATA=(Get-Location).Path
dotnet build --configuration Release --no-restore
```

## Cuidados

- Não executar `init.ps1`: ele altera firewall, discos, BitLocker e serviços AM.
- Evitar modificar `D:\Emulation\Tecnoparrot`.
- O jogo-alvo é sempre a cópia em `C:`.
- O repositório original `teknogods/TeknoParrotUI` está indisponível; foi clonado o fork `mightymikem/TeknoParrotUI`.
- Referências do protocolo no fork: `SerialPortHandler.cs`, `JvsHelper.cs`, `JvsPackageEmulator.cs` e `amJvsPipe.cs`.

## Modularização de I/O x64

Usuário confirmou a execução funcional. Referência preservada em BattlePodStandalone/Baseline com hashes. BattlePodStandalone/Build.cmd testa o servidor e a DLL experimental de comunicação COM3 em canais privados. Ver BattlePodStandalone/README.md. O jogo ainda usa OpenParrot64.dll completa e o loader do D. Nenhuma troca de DLL no inicializador.

### Teste físico e fila JVS
XInput 0, 440 amostras via cliente privado, A, RT, X, Y e acelerador observados. Repetir com dotnet BattlePodStandalone\Build\Tests.dll --live. Depois foram adicionados GetJvsPending e DiscardJvsInput (leitor exclusivo, sem pedidos em trânsito). Enviar 40 pedidos sem ler pode bloquear. Ler em paralelo ou alternar pedido/resposta. Corrigido conflito IOCP do FileStream com OVERLAPPED nativo usando o bit inferior do evento. Após correção passaram 100 processos de teste com 40 respostas simultâneas por sequência e descarte de 7 bytes. Integração no jogo pendente.

### Configuração serial experimental
BattlePodStandalone/BattlePodIO/Serial.cpp e Tests/Serial.cs. DLL x64 de 14 KiB. 100 execuções passaram incluindo configuração, fila, timeout de leitura de 25 ms e nova resposta pela mesma conexão. Ver README para limites. A DLL oferece funções explícitas e o jogo continua usando a interface serial do Windows via OpenParrot completo. Hashes do inicializador e binários ativos conferidos com Baseline.

### Cliente nativo separado
BattlePodStandalone/Build.cmd compila BattlePodIO.dll (15 KiB), a biblioteca de importação e SerialClient.exe. O teste dotnet Build\Tests.dll --cpp usa comandos sintéticos. Passaram 50 execuções com 100 consultas cada, timeout de escrita em canal separado e fechamento confirmado pelo servidor. O cliente chama a API de BattlePodIO.h diretamente. Ainda não há integração das chamadas seriais do executável do jogo com essa API. Os hashes ativos continuam iguais aos da referência.

### Adaptador Win32 em BattlePodIO.dll
GetJvsWin32 exporta uma tabela com 11 assinaturas do Windows. A DLL x64 tem 18,5 KiB. Testes privados em 15 processos ANSI e 15 Unicode validaram 3.000 respostas e fechamento. Importações estáticas observadas na cópia C pelo dumpbin incluem GetCommState e SetCommState nos dois executáveis, ClearCommError no RSLauncher e PurgeComm, SetCommTimeouts e GetCommModemStatus no SWArcGame. As importações não demonstram a sequência real. O jogo não consome a tabela automaticamente. Inicializador e binários ativos preservados.

### Integração opcional do módulo serial
Alterado OpenParrot/OpenParrot/src/Functions/Ring_amLib/amJvs.cpp sob BATTLEPOD_IO. Original em BattlePodStandalone/Baseline/amJvs.cpp.orig. Test-OpenSerial.cmd compilou o módulo nos dois modos. Teste isolado com perfis selecionados explicitamente, sem interceptação ativa. 20 execuções adicionais e 2.000 consultas neutras passaram, com desconexão confirmada. ReadFile e WriteFile usam o canal nativo. Não houve teste do jogo real nem substituição dos binários. Ver README sobre limites e pendências.

### Teste real pelo servidor JVS em 23/12/2026
Build-Live.cmd compilou a versão de servidor com ReadJvsTimed e WriteJvsTimed. Passou em 15 autotestes. Start-BattlePod-Live.ps1 iniciou a cópia do jogo no C. Servidor PID 12652 carregou BattlePodStandalone/Live/bin/x64/BattlePodIO.dll e Live.dll. Log jvs.log mostrou CONNECTED, FIRST RX=18 TX=6, XINPUT slot=0 e a amostra do milésimo pedido. XInput separado detectou Start e A. Falta confirmação visual e de jogabilidade. Modo Live mantém a DLL completa no jogo e o loader do D. Não é o teste do modo opcional de amJvs.cpp. Inicializador padrão e binários de referência conferidos por hash.

### Live validado no jogo em 23/12/2026
O usuário confirmou que o jogo e os controles funcionaram com Start-BattlePod-Live.ps1. Nenhum erro JVS registrado até a conferência. A validação cobre BattlePodIO.dll no servidor Live, com OpenParrot64.dll completo no lado do jogo e loader no D. A integração opcional de amJvs.cpp ainda aguarda teste dentro do jogo. Cópia de referência em BattlePodStandalone/Baseline/Live-20261223 com arquivos relativos à pasta do jogo, SHA256.txt e registro parcial session.log. Autoteste isolado da cópia aprovado. A cópia não inclui o jogo nem as dependências externas.

### ClientIO no processo do jogo em 23/12/2026
Criados Build-ClientIO.ps1, ClientIO.targets e Start-BattlePod-ClientIO.ps1. Build separado com BATTLEPOD_IO ativado. Os processos RSLauncher 26076 e SWArcGame 14888 carregaram ClientIO/bin/OpenParrot64.dll e BattlePodIO.dll. O cliente registrou profile=game COM3_flags=128 e modem=48 em ClientIO/logs/20261223-221943-982/client.log. O servidor Live 24068 confirmou XINPUT slot=0, inicialização JVS e consultas de controles. Teste visual e dos controles solicitado. A compilação experimental completa tem 927744 bytes e a DLL de I/O tem 18944 bytes. Ainda depende de OpenParrot e do loader do D. Os modos anteriores foram preservados.

### ClientIO validado em partida
Usuário confirmou jogo e controles funcionando em 23/12/2026. O log registrou movimento dos eixos e, até a conferência durante a partida, nenhum erro JVS. Referência para os próximos testes: Start-BattlePod-ClientIO.ps1. O inicializador padrão continua inalterado. Cópia em BattlePodStandalone/Baseline/ClientIO-20261223, caminhos relativos à pasta Projetos, com SHA256.txt e amostra session.log. Não é uma instalação independente. A próxima etapa de redução de componentes deve ser comparada com esta versão.
