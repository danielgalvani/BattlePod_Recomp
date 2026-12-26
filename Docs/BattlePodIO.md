# BattlePodIO x64

Execute .\Build.cmd nesta pasta com Visual Studio 2022 Build Tools (C++ x64) e SDK .NET 8. O script compila o servidor normal em Stock e testa o cliente nativo em Build. Os testes usam canais com GUID e entradas simuladas. O jogo pode continuar aberto.

## Controle físico

Após compilar, execute `dotnet .\Build\Tests.dll --live` nesta pasta. Mova os dois analógicos, pressione A e RT e solte tudo em até 30 segundos. O teste lê o XInput, envia cada amostra pelo servidor privado e compara os bytes recebidos pelo cliente nativo com os esperados. O resumo mostra quais entradas foram observadas. OK indica que as respostas conferem, mesmo se algum botão ficou sem uso. A janela pode terminar antes se todos os comandos forem detectados e o controle voltar ao neutro.

## Componentes

- O cliente em BattlePodIO.cpp oferece OpenJvsPort para COM3 e GetJvsStatus para ler CTS e DSR. O chamador fecha o HANDLE. O sufixo vazio aponta para o servidor normal. Os testes usam 32 dígitos hexadecimais.
- O servidor em ../JvsStandalone mantém o protocolo, o estado compartilhado e o XInput. Tests.csproj compila os mesmos fontes com BATTLEPOD_NATIVE_TEST para exercitar a DLL pelo cliente de teste. O servidor normal continua usando o cliente gerenciado no autoteste.
- A referência de comportamento é amJvs.cpp do OpenParrot. Esta DLL usa APIs do Windows e o runtime C++ dinâmico. Não inclui detecção de jogos, suporte a outras placas, portas reais, multitoque, redirecionamento de arquivos ou inicialização do jogo.

## Porta virtual

Serial.cpp guarda DCB, máscara de eventos, tamanhos sugeridos das filas e tempos por contexto. A configuração inicial de 115200 8N1 é uma escolha de teste. O transporte continua sendo um pipe. A máscara não gera eventos e os tamanhos sugeridos não redimensionam o pipe.

GetJvsCommStatus informa os bytes disponíveis. DiscardJvsInput pressupõe um leitor exclusivo sem novos pedidos. ReadJvsTimed e WriteJvsTimed exigem um handle assíncrono aberto com overlapped ativado e prazo total finito positivo. Cada operação transfere um bloco, usando constante mais multiplicador por byte solicitado. O tempo entre bytes não é aplicado. A operação é cancelada individualmente ao vencer o prazo. Mantenha o handle aberto até o retorno. Um timeout de escrita pode ocorrer após transferência parcial.

## Cliente C++ separado

Build.cmd executa também o teste que pode ser repetido com `dotnet Build\Tests.dll --cpp`. O servidor inicia SerialClient.exe com o identificador do canal privado. O cliente usa BattlePodIO.h e a DLL x64 para endereçar a placa, consultar 100 amostras neutras, reiniciar a placa e fechar a conexão. Outro canal privado testa o cancelamento de escrita com um leitor parado. A sequência é sintética, sem captura do jogo.

## Adaptador Win32

GetJvsWin32(sizeof(JvsWin32)) devolve uma tabela de funções da DLL. O cliente seleciona o canal privado antes da abertura e usa a tabela explicitamente. Os testes `dotnet Build\Tests.dll --cpp --ansi` e `dotnet Build\Tests.dll --cpp --wide` cobrem os nomes COM3 e `\\.\COM3`, abertura exclusiva, configuração, leitura imediata, modem, limpeza de fila, respostas e fechamento.

O adaptador aceita uma conexão por processo, com chamadas síncronas serializadas pelo cliente. Usa 2 segundos como limite quando não há prazo total configurado, exceto na consulta imediata de leitura. Só descarta bytes já disponíveis. Não registra uma porta no Windows. A tabela não redireciona automaticamente as funções importadas por outros programas.

## Integração experimental com amJvs

Execute `Test-OpenSerial.cmd` com o clone local do OpenParrot na pasta de projetos. O script testa o módulo serial com e sem BATTLEPOD_IO na compilação. O executável OpenSerial.exe usa o código de amJvs.cpp com BATTLEPOD_SERIAL_TEST para desativar a instalação de interceptadores e o mapeamento global. Cada perfil é selecionado pelo teste, em processo separado. As chamadas de configuração e estado passam pelas funções de amJvs e pela API de baixo nível de BattlePodIO. ReadFile e WriteFile usam o canal do Windows diretamente. Os prazos armazenados no contexto serial não controlam essas operações diretas. O processo de teste tem limite externo de 10 segundos.

O teste usa entradas neutras, um único ciclo de abertura e fechamento por processo e chamadas síncronas. Não valida reabertura da porta no mesmo processo, simultaneidade, detecção automática do jogo ou execução do arcade. O código opcional não está habilitado no projeto padrão do OpenParrot. A cópia anterior de amJvs.cpp está em Baseline/amJvs.cpp.orig.

## Teste no servidor com o arcade aberto

Compile com `Build-Live.cmd` com o servidor experimental fechado. Na pasta do jogo, execute `Start-BattlePod-Live.ps1`. Para voltar à versão anterior, feche a partida e use `Start-BattlePod-Standalone.ps1`. O processo Live.dll carrega sua própria cópia de BattlePodIO.dll, recebe os pedidos por ReadJvsTimed e envia respostas por WriteJvsTimed. O servidor mantém o protocolo e o mapeamento XInput do JvsStandalone. Não execute os dois servidores ao mesmo tempo.

O log de cada partida fica em `Live/bin/x64/jvs.log` e é substituído na próxima execução. READY confirma inicialização, FIRST confirma os primeiros bytes recebidos e enviados. O log amostra uma transação a cada mil após as primeiras 200. Uma pressão breve pode não aparecer.

Este modo mantém o OpenParrot64.dll de referência no lado do jogo. O modo opcional de amJvs.cpp foi testado separadamente e não é ativado pelo Live.

## ClientIO no jogo

O script `Start-BattlePod-ClientIO.ps1` da pasta do jogo usa o servidor Live e seleciona a compilação opcional de OpenParrot em ClientIO/bin. O processo do jogo chama BattlePodIO para abrir a COM3, consultar o modem e configurar a porta. ReadFile e WriteFile continuam operando no canal do Windows. O jogo, o RSLauncher e o servidor usam a mesma versão de BattlePodIO. Cada processo mantém seu próprio estado.

Para compilar, feche a partida. Build-ClientIO.ps1 requer o projeto x64 local já gerado, as bibliotecas de dependências do build de referência e o build Live. O arquivo ClientIO.targets separa os objetos e a saída. A referência permanece no diretório original. O log por execução fica em ClientIO/logs, com o PID, a abertura da COM3 e as mudanças nos sinais de modem. O servidor registra os pacotes em Live/bin/x64/jvs.log. Para comparar com o modo anterior, feche o jogo e execute Start-BattlePod-Live.ps1.

## Limites

ClientIO continua usando o OpenParrot completo como adaptador e o loader existente. Esta etapa verifica a integração da porta e não reduz o tamanho total do conjunto. Não renomeie BattlePodIO.dll para OpenParrot64.dll.

Baseline guarda cópias locais dos binários de referência, configurações, script e fontes do servidor antes das mudanças, com SHA256.txt. Para iniciar a versão validada continue usando o script original na pasta do jogo. Baseline não é uma instalação executável independente.
