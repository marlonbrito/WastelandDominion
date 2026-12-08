# Política de uso de IA e conteúdo gerado

Este documento existe porque parte do código deste projeto foi escrita com assistência de IA.
Ele registra **o que isso significa**, **o que o titular garante** e **o que ainda precisa ser
verificado** antes de uma distribuição comercial.

---

## 1. Situação atual

O código deste repositório foi escrito com assistência de ferramentas de IA (modelos de
linguagem), sob direção, revisão e decisão do titular. Não é código "gerado e colado": as
decisões de arquitetura, os requisitos, a revisão e a verificação automatizada são humanas.

Todo o código é verificado por testes que rodam no build (`Tools\build.ps1`), e cada alteração
passa por revisão antes do commit.

## 2. Posição sobre direitos autorais

| Questão | Posição do projeto |
|---|---|
| O titular reivindica copyright sobre o projeto como um todo? | **Sim**, sobre a obra como conjunto: arquitetura, seleção, organização, documentação, arte procedural, nomes e identidade visual |
| Há código de terceiros copiado? | **Não.** Não há trechos colados de repositórios, livros ou código proprietário de terceiros |
| Assets de terceiros? | **Somente CC0 de apoio** (texturas ambientCG e efeitos Kenney); a base da arte é procedural. Ver [CREDITS.md](../CREDITS.md) |
| Dependências? | Unity, URP, uGUI, TextMeshPro, Burst e Mono — sob licenças próprias. Ver [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) |

## 3. O que é incerto (e como o projeto trata)

A lei de direitos autorais no Brasil e na maioria das jurisdições **ainda não pacificou** se
conteúdo gerado por IA é protegível e por quem. As implicações práticas para este projeto:

1. **O registro do projeto como um todo é sólido** — o conjunto (design, organização,
   documentação, arte procedural, marca) tem contribuição humana clara e é protegível.
2. **Um arquivo isolado gerado por IA pode ser mais difícil de proteger** do que uma obra
   composta. Por isso a proteção prática do projeto apoia-se no conjunto, não em cada linha.
3. **A marca é o ativo mais forte.** O nome WASTELAND DOMINION e a identidade visual são
   registráveis e são o que impede um concorrente de se apropriar do produto — ver
   [RELEASE-CHECKLIST.md](RELEASE-CHECKLIST.md), seção de marca.

## 4. Regras para contribuições

- **Não envie código de terceiros** (de repositórios, livros, cursos ou produtos) sem informar
  a origem e a licença. Código copiado sem licença compatível não entra.
- **Não envie assets** sem autor, URL e licença registrados em [CREDITS.md](../CREDITS.md).
- Ao usar IA para gerar código, **revise e entenda** o que foi gerado. Código não compreendido
  não é mantido.
- Não gerar código que reproduza implementações proprietárias conhecidas (por exemplo, código
  descompilado de outro jogo).

## 5. Auditoria recomendada antes de uso comercial

Antes de vender ou licenciar o jogo, e se houver investimento relevante em jogo, vale:

- [ ] Revisar o código com alguém de confiança para detectar trechos de origem duvidosa.
- [ ] Verificar se as dependências (Unity etc.) estão em versão/licença compatível com
      distribuição comercial — ver [RELEASE-CHECKLIST.md](RELEASE-CHECKLIST.md).
- [ ] Consultar um advogado sobre a proteção do conjunto e o registro da marca.
- [ ] Manter este documento atualizado se o uso de IA mudar (por exemplo, arte gerada por IA).

## 6. Compromisso

O objetivo deste projeto é ser **original de verdade**: nenhum personagem, modelo, som, mapa ou
logotipo de KKnD ou de outra franquia comercial é usado, e nenhuma referência visual foi
copiada — apenas inspiração de gênero (RTS pós-apocalíptico), que é livre.
