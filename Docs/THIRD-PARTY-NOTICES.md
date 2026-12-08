# Avisos de terceiros — WASTELAND DOMINION

O build distribui código de terceiros. Este arquivo lista os componentes, a licença de cada um
e onde encontrar o texto completo. Quando o aviso exige atribuição visível, ela aparece no
`LEIA-ME.txt` que acompanha o pacote.

## Resumo

| Componente | Versão | Licença | Como entra no build |
|---|---|---|---|
| Unity Engine (runtime) | 6000.3.30f1 | Unity Companion License | `UnityPlayer.dll`, `UnityCrashHandler64.exe`, pastas `*_Data`, `MonoBleedingEdge` |
| Universal Render Pipeline | 17.3.0 | Unity Companion License | `Unity.RenderPipelines.*.dll` |
| uGUI / TextMeshPro | 2.0.0 | Unity Companion License | `UnityEngine.UI.dll`, `Unity.TextMeshPro.dll` |
| Burst + Collections + Mathematics | 1.x | Unity Companion License | `Unity.Burst.dll`, `Unity.Collections.dll`, `Unity.Mathematics.dll` |
| Mono runtime | 6.x (bundled) | MIT | `MonoBleedingEdge/`, `mscorlib.dll` e afins |
| Biblioteca padrão .NET (Mono BCL) | — | MIT / Microsoft Reference Source License | `System.*.dll`, `netstandard.dll` |
| Textura do cursor e fontes | — | Sem asset externo | Fonte do sistema (`LegacyRuntime.ttf` ou "Segoe UI") |
| ambientCG — Ground102, Rock061 | 1K → 512 px | CC0 1.0 | `Resources/Art/*.jpg` |
| Kenney — Interface/Sci-Fi/Impact Sounds | — | CC0 1.0 | `Resources/Audio/**/*.ogg` |

**Nenhum caractere, modelo, som, mapa ou logotipo de KKnD** é usado. A base da arte é gerada
por código; as texturas CC0 entram apenas como grão de superfície e os sons são efeitos
genéricos de interface, impacto e ficção científica.

## Unity Companion License

Aplica-se ao motor e aos pacotes oficiais da Unity Technologies ApS. O texto está disponível em:
<https://unity.com/legal/licenses/unity-companion-license>

Trecho de referência (URP 17.3.0, `LICENSE.md` do pacote):

> com.unity.render-pipelines.universal copyright © 2020 Unity Technologies ApS
> Licensed under the Unity Companion License for Unity-dependent projects.
> Unless expressly provided otherwise, the Software under this license is made available
> strictly on an "AS IS" BASIS WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED.

Requisito prático: o aviso de copyright da Unity deve ser preservado. Ele já vem embutido no
`UnityPlayer.dll` e nos arquivos de dados gerados pelo build — **não remova nem edite** esses
arquivos ao preparar o pacote.

## Mono

Runtime usado no backend Mono (scripting backend do build). Licença MIT.
Texto: <https://github.com/mono/mono/blob/main/LICENSE>

Copyright (c) 2004-2024 Novell, Inc., Xamarin Inc., Microsoft Corporation e colaboradores.

> Permission is hereby granted, free of charge, to any person obtaining a copy of this software
> and associated documentation files (the "Software"), to deal in the Software without
> restriction, including without limitation the rights to use, copy, modify, merge, publish,
> distribute, sublicense, and/or sell copies of the Software, subject to the following
> conditions: The above copyright notice and this permission notice shall be included in all
> copies or substantial portions of the Software. THE SOFTWARE IS PROVIDED "AS IS", WITHOUT
> WARRANTY OF ANY KIND.

## Bibliotecas da BCL (.NET)

`mscorlib.dll`, `System.dll`, `System.Core.dll`, `System.Xml.dll` e demais `System.*.dll` vêm
do Mono/.NET e são distribuídas sob MIT ou Microsoft Reference Source License, conforme o
arquivo. São dependências de runtime do motor, não código do projeto.

## Ícones e fontes

Nenhum arquivo `.ttf`/`.otf` é versionado no repositório. O HUD usa a fonte embutida
`LegacyRuntime.ttf` do Unity, com fallback para a fonte do sistema operacional
(`Font.CreateDynamicFontFromOSFont`). **Antes de publicar, confirme que a fonte escolhida
permite redistribuição embutida** — a fonte do sistema não é redistribuída neste projeto, mas
também não está sob seu controle.

## Assets CC0 incluídos

Os assets **CC0 1.0** já embarcados estão listados em [CREDITS.md](../CREDITS.md), com autor,
URL e arquivo de destino: texturas `ambientCG` (Ground102, Rock061) e sons `Kenney`
(Interface, Sci-Fi, Impact). CC0 não exige atribuição, mas o registro é mantido por
transparência.

**Ao incluir novos assets**, registre autor, URL e licença nesta tabela e no `CREDITS.md`;
itens CC-BY exigem atribuição visível no jogo.

## Como manter este arquivo

Sempre que adicionar uma dependência ou asset:

1. Adicione uma linha na tabela de resumo.
2. Inclua o texto da licença (ou o link) na seção correspondente.
3. Se a licença exigir atribuição no produto, atualize `Docs/release/LEIA-ME.txt`.
4. Rode `Tools\package.ps1` — ele embarca este arquivo como `AVISOS-TERCEIROS.md` no zip.
