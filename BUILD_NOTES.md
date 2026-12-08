# WASTELAND DOMINION — Notas de build (Protótipo 0.2.1)

Build funcional para Windows x64, gerado a partir deste repositório.

| Item | Valor |
|---|---|
| Versão | Protótipo 0.2.1 |
| Engine | Unity **6000.3.30f1** (6.3 LTS) |
| Pipeline | Universal Render Pipeline **17.3.0** |
| Backend | Mono, build x86_64 |
| Executável | `Builds/Win64/WastelandDominion.exe` |
| Pacote | `Builds/WastelandDominion-Prototype-0.2.1-win64.zip` (38.9 MB, 173 arquivos) |
| Tamanho da pasta | ~93 MB (168 arquivos) |
| Licença | Proprietária — [LICENSE.md](LICENSE.md) + [EULA.md](EULA.md) |
| Gerado em | 2026-12-08 |

## Como executar

1. Rode `Builds/Win64/WastelandDominion.exe` (mantenha a pasta `WastelandDominion_Data` ao lado).
2. SmartScreen pode avisar porque o executável não é assinado: "Mais informações" → "Executar assim mesmo".
3. O jogo abre direto em uma partida, sem menu.

Parâmetros úteis:

```
WastelandDominion.exe -seed 12345 -mapsize 140 -difficulty 1
WastelandDominion.exe -unlimited -nofog
```

## Checklist do Protótipo 0.2.1

| Requisito | Estado |
|---|---|
| Câmera RTS (WASD, borda, zoom, rotação, H) | ✅ |
| Seleção por clique, caixa, shift, duplo clique, grupos | ✅ |
| **Pathfinding A\* (grid 2 m, 8 direções, suavizado)** | ✅ |
| **Rota recalculada quando um prédio é construído/destruído** | ✅ |
| **Minimapa (terreno, unidades, prédios, petróleo, clique para navegar)** | ✅ |
| Ataque, atacar em movimento e auto-defesa de torres | ✅ |
| Dois QGs (Remnants e Ascendants) | ✅ |
| Extração de petróleo (plataformas + refinarias) | ✅ |
| Construção com prévia, custo, inclinação e colisão | ✅ |
| Produção de veículos e fila com reembolso | ✅ |
| Torres de defesa e torre pesada | ✅ |
| Terreno procedural por seed + props + poços | ✅ |
| IA inimiga (economia, expansão, exército, ondas) | ✅ |
| HUD em português (recursos, seleção, fila, comandos) | ✅ |
| **HUD 2.0: cartões com ícones procedurais, custos e atalhos** | ✅ |
| **Tooltips com descrição, custo, tempo e estatísticas** | ✅ |
| **Fila com barra de progresso por item e cancelamento** | ✅ |
| **Painel de seleção com barra de vida e status** | ✅ |
| Áudio (28 efeitos CC0, mudo com `M`) | ✅ |
| Texturas CC0 de chão e rocha | ✅ |
| Tela de vitória/derrota | ✅ |
| Instalador / launcher / multiplayer | ⏳ fase seguinte |

## Verificações executadas

### 1. Testes de dados, mapa e navegação (editor, batchmode)

`WastelandDominion.EditorTools.SelfTest.Run` — **29 checagens**:

- 4 unidades por facção, 7 construções por facção;
- custo e tempo de construção em todas;
- determinismo do mapa por seed e diferença entre seeds;
- áreas de spawn planas, 8 poços de petróleo sem sobreposição;
- economia: recursos iniciais, débito, bloqueio por saldo, reembolso e renda;
- grade de navegação: cobertura, fração caminhável, rota entre as bases,
  segmentos com linha de visão e desvio de muro bloqueado;
- **áudio e arte**: 28 clipes CC0 carregados, nenhum ausente, todas as
  `AudioCue` resolvem, texturas de chão e rocha presentes e legíveis.

### 2. Smoke test do executável final

`WastelandDominion.exe -smoke` — **43 checagens, todas aprovadas**:

- câmera, mapa, HUD, serviços e exército inicial;
- 254 props e 254 obstáculos registrados;
- renda de petróleo;
- movimento de unidade (≈18 m);
- combate causando dano;
- fila de produção entregando um tanque;
- construção de torre validada e cobrada;
- IA expandindo a base e produzindo unidades;
- **A\* em partida real**: rota com desvio contornando um muro de células
  bloqueadas, destino alcançado com 0,2 m de erro;
- **custo do pathfinding**: 0,08 ms em média, 0,11 ms no pior caso (40 rotas);
- **convergência de grupo**: 15 unidades para o mesmo ponto, nenhuma presa;
- **estrutura bloqueia e libera o grid** ao ser construída/destruída;
- **minimapa**: terreno pintado (369 cores distintas), clique move a câmera
  para o ponto clicado e o clique é consumido pela UI;
- **HUD 2.0**: 7 cartões de construção na aba CONSTRUIR, fila com uma linha
  ativa e tooltip abrindo/fechando;
- frame renderizado (luma ~0,30) **sem shader rosa** (0,0%);
- **áudio**: diretor presente, efeito de UI toca, pool de vozes criado e
  nenhum clipe ausente no build;
- **arte**: chão e rocha CC0 presentes, grão assado no albedo do terreno e o
  terreno **não depende de variante de shader** (que é removida do player);
- vitória ao destruir o QG inimigo e liberação do grid no local;
- zero exceções em runtime.

Screenshots de evidência: `Builds/smoke.png` (HUD 2.0 com fila ativa),
`Builds/smoke-produce.png` (aba PRODUZIR), `Builds/smoke-tooltip.png`
(tooltip aberto) e `Builds/smoke-overview.png` (campo de batalha).

## Como reconstruir

Pré-requisitos: Unity 6000.3.30f1 com licença ativada no Unity Hub.

```powershell
powershell -ExecutionPolicy Bypass -File Tools\build.ps1 -Smoke
powershell -ExecutionPolicy Bypass -File Tools\package.ps1
```

O `build.ps1` roda, na ordem:

1. `ProjectSetup.Configure` (ambiente URP, player settings, shaders always-included);
2. `SelfTest.Run` (dados, determinismo de mapa, economia, navegação) e aborta se algo falhar;
3. `BuildWin64.Build` → `Builds/Win64/WastelandDominion.exe`;
4. `-Smoke`: executa o autoteste dentro do player e falha se alguma checagem reprovar.

O `package.ps1` monta o zip de distribuição: copia o build (sem a pasta
`*_BurstDebugInformation_DoNotShip`), injeta a versão no `LEIA-ME.txt`, embarca
`LICENCA.txt`, `EULA.txt`, `AVISOS-TERCEIROS.md`, `CREDITOS.md` e os screenshots, grava o
`.sha256` e **valida o conteúdo do zip** antes de terminar (falha se faltar arquivo
obrigatório ou sobrar lixo). A versão sai de `bundleVersion` (`ProjectSetup.cs`) — nenhum
número duplicado no repositório. O zip é escrito com caminhos em `/` e timestamps fixos, então
o mesmo build gera o mesmo SHA-256.

O zip é escrito com caminhos em `/` (exigência da especificação ZIP). O método padrão do
.NET Framework grava `\`, o que quebra a extração em `unzip`/macOS/Linux — por isso o
empacotador monta o arquivo entrada por entrada. Timestamps são fixos, então o mesmo build
gera o mesmo hash.

## Arquitetura em uma frase

A cena é vazia; `GameBootstrap` cria luz, terreno, bases, serviços e HUD em
runtime, com definições de unidades/construções em código e materiais URP
cacheados. Isso mantém o repositório sem dados binários de cena e permite
reconstruir qualquer mapa a partir de uma seed.

## Limitações conhecidas da 0.2.1

- Áudio e arte são CC0 de apoio: 28 efeitos sonoros Kenney e texturas de grão
  ambientCG sobre a arte procedural. Ainda faltam modelos de veículos/prédios
  e música; a direção de arte final entra na fase 0.3.
- Pathfinding é por grid 2 m com suavização, não NavMesh: unidades grandes
  (tanques) ainda podem raspar em quinas apertadas.
- Sem salvamento, opções gráficas in-game ou menu principal.
- IA 1v1 scriptada; dificuldade muda intervalos de produção/ataque.
- Multiplayer e instalador ficam para as fases seguintes.

## Distribuição

O executável não é assinado digitalmente, então o Windows SmartScreen exibe um aviso
na primeira execução — esperado nesta fase. A assinatura de código (certificado
Authenticode) entra junto com o instalador, na fase 0.4.

Licença: o projeto é **proprietário**. O código fica público para leitura e avaliação, mas
não há concessão de uso, modificação ou redistribuição. Três documentos regem isso e são
embarcados no pacote:

| Arquivo | Papel |
|---|---|
| `LICENSE.md` → `LICENCA.txt` | licença do código-fonte e do projeto |
| `EULA.md` → `EULA.txt` | contrato de uso aceito pelo jogador |
| `Docs/THIRD-PARTY-NOTICES.md` → `AVISOS-TERCEIROS.md` | Unity, URP, Mono e bibliotecas |

O `Tools\package.ps1` falha se algum desses arquivos estiver ausente, e valida o conteúdo do
zip (9 arquivos obrigatórios, 0 proibidos) antes de declarar sucesso. O checklist completo de
publicação está em `Docs/RELEASE-CHECKLIST.md`.

### Sobre o motor Unity

O build foi gerado com **Unity Personal**. O limite de faturamento/funding dessa licença é
**US$ 200.000 nos últimos 12 meses**; acima disso é obrigatório passar para Unity Pro.
O splash "Made with Unity" está **mantido** (`m_ShowUnitySplashScreen: 1`), que é o padrão
seguro da licença Personal — não desative sem verificar a licença vigente.

O Runtime Fee da Unity **foi cancelado** (set/2024) e não se aplica a projetos Unity 6: não há
royalty nem cobrança por instalação a pagar.
