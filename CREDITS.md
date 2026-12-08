## Créditos e licenças

## Arte do protótipo 0.2

A maior parte da arte do Protótipo 0.2 é **procedural**: terreno, ruínas, destroços, veículos,
estruturas, explosões, HUD e minimapa são gerados por código em tempo de execução. Sobre essa
base entram duas famílias de assets **CC0** — texturas de superfície (chão e rocha) e efeitos
sonoros —, sempre carregadas por caminho em `Assets/_Project/Resources/` e registradas abaixo.

Nenhum modelo, personagem, som ou logotipo de KKnD é usado. As texturas são aplicadas apenas
como grão/detalhe sobre a pintura procedural, e os sons são efeitos genéricos de interface,
impacto e ficção científica.

## Nenhum conteúdo de KKnD

Wasteland Dominion é um trabalho original inspirado no gênero RTS pós-apocalíptico.
Não usa nomes, modelos, personagens, sons, músicas, logotipos, mapas ou qualquer outro
conteúdo de *Krush, Kill 'n' Destroy* nem de outras franquias comerciais.

## Assets CC0 incluídos

Todos os itens abaixo são **CC0 1.0 (domínio público)**. A atribuição não é exigida pela
licença, mas é registrada por transparência e para rastrear a origem de cada arquivo.

### Texturas (ambientCG)

| Asset | Arquivo no projeto | Uso | Licença | Origem |
|---|---|---|---|---|
| ambientCG — Ground102 | `Resources/Art/GroundAlbedo.jpg` | Grão de chão (assado no albedo do terreno) | CC0 1.0 | <https://ambientcg.com/view?id=Ground102> |
| ambientCG — Rock061 | `Resources/Art/RockAlbedo.jpg` | Albedo das rochas | CC0 1.0 | <https://ambientcg.com/view?id=Rock061> |

As fontes originais (1K JPG) foram reduzidas para 512 px e redistribuídas dentro do build.

### Sons (Kenney)

| Pacote | Pasta no projeto | Uso | Licença | Origem |
|---|---|---|---|---|
| Kenney — Interface Sounds | `Resources/Audio/Ui/` | Cliques e avisos do HUD | CC0 1.0 | <https://kenney.nl/assets/interface-sounds> |
| Kenney — Sci-Fi Sounds | `Resources/Audio/Weapons/` | Disparos e motores | CC0 1.0 | <https://kenney.nl/assets/sci-fi-sounds> |
| Kenney — Impact Sounds | `Resources/Audio/Explosions/`, `Resources/Audio/Impacts/`, `Resources/Audio/Engine/` | Explosões, impactos e esteira do motor | CC0 1.0 | <https://kenney.nl/assets/impact-sounds> |

## Fontes CC0 previstas para fases futuras

| Fonte | Uso previsto | Licença |
|---|---|---|
| [Quaternius](https://quaternius.com/) — Animated Tanks Pack | Veículos blindados (FBX) | CC0 1.0 |
| [Quaternius](https://quaternius.com/) — kits de veículos/robôs | Variantes de facção | CC0 1.0 |
| [Poly Haven](https://polyhaven.com/) | HDRI de deserto, materiais | CC0 1.0 |
| [Poly Pizza](https://poly.pizza/) | Espelho de modelos Quaternius | CC0 1.0 (verificar item a item — há itens CC-BY) |

Regra do projeto: **somente CC0 ou licença permissiva registrada aqui**, com autor e URL no
momento da inclusão. Itens CC-BY só entram se a atribuição estiver visível no jogo e neste arquivo.

Ao incluir qualquer asset, atualize também [Docs/THIRD-PARTY-NOTICES.md](Docs/THIRD-PARTY-NOTICES.md)
e rode `Tools\package.ps1` — o empacotador falha se os documentos legais não existirem.

## Ferramentas

- Unity 6.3 LTS (6000.3.30f1), Universal Render Pipeline — Unity Companion License.
- Ícones de UI: nenhum importado; os pictogramas dos cartões de comando são desenhados por
  código em `UiIcons.cs` (silhuetas 64x64 geradas em runtime).
- Desenvolvimento assistido por IA, com revisão humana — ver [Docs/AI-POLICY.md](Docs/AI-POLICY.md).
