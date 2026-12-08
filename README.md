# WASTELAND DOMINION
### The Last Resource War — Protótipo 0.2.1

RTS pós-apocalíptico 3D para Windows, feito em Unity 6.3 LTS (URP). Duas facções originais,
guerra por petróleo, construção de base, veículos, torres, mapa procedural por seed, IA hostil,
pathfinding A\* e minimapa interativo. O HUD 2.0 traz cartões de comando com custos visíveis,
tooltips e fila de produção com progresso.

![Base do jogador](Docs/screenshots/base.png)

![Campo de batalha](Docs/screenshots/mapa.png)

> Este repositório contém o **Protótipo 0.2.1 jogável**. Multiplayer, launcher e instalador
> entram nas próximas fases.

---

## Como jogar

1. Abra o projeto no Unity **6000.3.30f1** (via Hub ou `Tools\build.ps1`).
2. Rode `Wasteland Dominion > Configurar Projeto` (apenas na primeira vez).
3. Abra `Assets/_Project/Scenes/Battlefield.unity` e pressione **Play**.
4. Ou rode o executável em `Builds/Win64/WastelandDominion.exe`.

> Se o Hub disser que a versão **6000.3.30f1** está ausente, ele está apontando para outra pasta:
> veja [Ambiente](#ambiente) abaixo.

### Controles

| Entrada | Ação |
|---|---|
| WASD / borda da tela | Mover câmera |
| Roda do mouse | Zoom |
| Botão do meio (arrastar) | Girar / inclinar câmera |
| Q / E | Rotacionar 45° |
| Clique esquerdo | Selecionar |
| Arrastar com esquerdo | Seleção em caixa |
| Duplo clique | Selecionar todas do mesmo tipo na tela |
| Shift + clique | Adicionar à seleção |
| Clique no minimapa | Pular a câmera para aquele ponto |
| Botão direito | Mover / atacar |
| A + botão direito | Atacar em movimento |
| Ctrl + 1–9 | Criar grupo |
| 1–9 | Chamar grupo |
| H | Centralizar na base |
| T / O / V / B / R / P / Y | Torres / petróleo / fábrica / quartel / refinaria / energia / torre pesada |
| R (com construção ativa) | Girar a estrutura |
| Esc | Cancelar construção / limpar seleção |
| F5 | Reiniciar partida |

> Observação: `A` também move a câmera para a esquerda (como no documento de design original).
> Para atacar em movimento, use `A` + botão direito rapidamente, ou clique em "Atacar em movimento"
> no aviso da HUD.

### Objetivo

Destruir o Quartel-General inimigo. O petróleo vem das plataformas (25 a cada 5 s, +25% por
refinaria). Sucata é gerada passivamente e consumida por unidades pesadas.

---

## Arquitetura

```
Assets/_Project/
├── Scripts/
│   ├── Core/       Bootstrap, serviços, economia, seleção, comandos, câmera, config, smoke test
│   ├── Map/        Noise, layout, terreno, props, NAVEGAÇÃO (NavGrid + A*), obstáculos
│   ├── Units/      Unit, motor (segue path), arma, projétil, barra de vida, construção de veículos
│   ├── Buildings/  Building, factory de visuais, fila de produção, posicionamento
│   ├── AI/         Comandante inimigo
│   ├── UI/         HUD uGUI em pt-BR + minimapa
│   └── Fx/         Explosões, tracers
├── Editor/         Configuração do projeto, build, verificação automática
├── Scenes/         Battlefield.unity (vazia de propósito: tudo é gerado em runtime)
└── Settings/       URP assets (gerados pelo setup)
```

Decisões de projeto:

- **Cena vazia + bootstrap em runtime**: evita conflitos de merge em YAML de cena e permite
  reconstruir a partida inteira com uma seed.
- **Determinismo**: mapa, props e depósitos usam `Noise` + `System.Random` semeados.
  O mesmo `-seed N` gera o mesmo campo de batalha.
- **Navegação em duas camadas**: `NavGrid` guarda o que é permanentemente intransitável
  (inclinação do terreno e props) e um contador de ocupantes por célula para estruturas
  dinâmicas. Construir bloqueia, destruir libera — sem reconstruir o grid inteiro.
- **A\* com 8 direções e sem corte de esquina**: usa heap binário, buffers reaproveitados
  (zero alocação por consulta), teto de nós expandidos e suavização por linha de visão.
  Medido em ~0,09 ms por rota em mapa de 140 m.
- **Steering como fallback**: distâncias curtas com linha de visão livre vão direto, sem
  consultar o pathfinder; a separação entre unidades continua cuidando do empurra-empurra.
- **Sem singleton onipresente**: `GameServices` guarda referências de partida; sistemas recebem
  o que precisam e nada é estático mutável fora dele.
- **Materiais por instância** onde a cor varia (barras de vida); materiais compartilhados e
  cacheados onde a cor é fixa (`MaterialLibrary`).
- **Colisores só na raiz** de unidades/estruturas; partes visuais não têm física.

Separar tudo em ScriptableObjects (`UnitDefinition`, `BuildingDefinition`) é o próximo passo
da 0.2, quando os valores vão sair do código para assets versionados.

---

## Verificação e build

Tudo é feito por um script do próprio repositório (idempotente, sem dependência de caminhos
externos):

```powershell
# pipeline completo: setup -> SelfTest -> build -> smoke test no executável
powershell -ExecutionPolicy Bypass -File Tools\build.ps1 -Smoke -Shot Builds\smoke.png

# só as checagens de editor (dados, determinismo de mapa, economia)
powershell -ExecutionPolicy Bypass -File Tools\build.ps1 -SkipBuild

# só o smoke test do executável já compilado
powershell -ExecutionPolicy Bypass -File Tools\build.ps1 -SkipSetup -SkipTest -SkipBuild -Smoke
```

Etapas puláveis com `-SkipSetup`, `-SkipTest`, `-SkipBuild`, `-Smoke`.
O executável tem um autoteste embutido (`-smoke`) que abre uma partida real, cobre os
sistemas principais e verifica se o frame não está preto/rosa; o processo retorna 0 quando
todas as checagens passam. Logs ficam em `Logs/` (ignorado pelo Git).

Checagens atuais: **23 no editor** (dados, mapa, economia, navegação) e **31 no executável**
(gameplay, A\* em partida real, minimapa, render).

### Empacotar para distribuição

```powershell
powershell -ExecutionPolicy Bypass -File Tools\package.ps1
```

Gera `Builds/WastelandDominion-Prototype-<versão>-win64.zip` mais o `.sha256`, com
`LEIA-ME.txt` (versão injetada), `LICENCA.txt`, `EULA.txt`, `AVISOS-TERCEIROS.md`,
`CREDITOS.md` e screenshots dentro. A versão vem de `bundleVersion` em
`Assets/_Project/Editor/ProjectSetup.cs` — um lugar só.

O empacotador valida o próprio zip (arquivos obrigatórios presentes, nada de `DoNotShip`,
`.pdb`, `Library/` ou `.cs`) e falha se algo estiver errado. Ele também grava os caminhos
internos com `/`, exigência da especificação ZIP que o `.NET Framework` viola por padrão.

O checklist de publicação, com o motivo de cada item, está em `Docs/RELEASE-CHECKLIST.md`.

O relatório detalhado do build atual está em `BUILD_NOTES.md`.

---

## Ambiente

| Item | Valor |
|---|---|
| Engine | Unity **6000.3.30f1** (6.3 LTS) |
| Pipeline | URP 17.3.0 (embutido no editor, resolve offline) |
| Editor instalado em | `D:\Program Files\Unity\Hub\Editor\6000.3.30f1` |
| Link para o Hub | `C:\Program Files\Unity\Hub\Editor\6000.3.30f1` (junction) |

O Hub só varre `C:\Program Files\Unity\Hub\Editor`. Como o editor está em `D:`, foi criado um
junction apontando para ele, senão o Hub reporta "versão ausente" ao abrir o projeto.
Se precisar recriar (Prompt de Administrador):

```powershell
New-Item -ItemType Junction `
  -Path   'C:\Program Files\Unity\Hub\Editor\6000.3.30f1' `
  -Target 'D:\Program Files\Unity\Hub\Editor\6000.3.30f1'
```

Para remover o link depois: `Remove-Item` na pasta em `C:` (apaga só o atalho).

---

## Roadmap

- **0.2** — A* / NavMesh ✅, minimapa ✅, áudio ✅, arte CC0 ✅, HUD 2.0 ✅, balanceamento (em ajuste).
- **0.3** — menu principal, progressão com sucata, mais mapas/unidades, ScriptableObjects.
- **0.4** — Netcode for GameObjects + Relay/Lobby, 2v2 / 1v1 / FFA, launcher e instalador.

---

## Licença

Projeto **proprietário** — © 2026 Marlon Brito, todos os direitos reservados. O código fica
público para leitura e avaliação técnica; isso não concede uso, modificação ou redistribuição.

| Documento | O que rege |
|---|---|
| [LICENSE.md](LICENSE.md) | licença do código-fonte e do projeto |
| [EULA.md](EULA.md) | contrato de uso aceito ao executar o jogo |
| [CREDITS.md](CREDITS.md) | autoria dos assets |
| [Docs/THIRD-PARTY-NOTICES.md](Docs/THIRD-PARTY-NOTICES.md) | licenças de Unity, URP, Mono e bibliotecas |
| [Docs/AI-POLICY.md](Docs/AI-POLICY.md) | uso de IA no desenvolvimento |
| [Docs/RELEASE-CHECKLIST.md](Docs/RELEASE-CHECKLIST.md) | checklist antes de publicar um build |

Resumo: pode jogar, gravar vídeos e fazer streams. Não pode redistribuir, vender, modificar
nem usar as marcas do projeto. O jogo não coleta dados pessoais.
