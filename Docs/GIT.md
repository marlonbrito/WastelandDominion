# Fluxo de trabalho (Git)

O repositório `F:\Projetos\rts` é a fonte da verdade do código a partir da v0.1.0.
Não existe mais staging externo: edite os arquivos aqui e rode `Tools\build.ps1`.

## Primeira configuração

```powershell
git config user.name  "seu nome"
git config user.email "seu@email"
```

## Ciclo diário

```powershell
# 1. trabalhe
code .                      # ou abra no Unity

# 2. verifique antes de commitar
powershell -ExecutionPolicy Bypass -File Tools\build.ps1 -SkipBuild   # SelfTest
powershell -ExecutionPolicy Bypass -File Tools\build.ps1 -Smoke       # build + gameplay

# 3. registre
git add -A
git commit -m "área: o que mudou"
```

## O que nunca entra no Git

`Library/`, `Temp/`, `obj/`, `Logs/`, `Builds/`, `UserSettings/`, `.vs/`.

São regenerados pelo Unity/`build.ps1`. Se algum aparecer no `git status`, o
`.gitignore` está quebrado — corrija antes de commitar.

**`.meta` sempre entra.** O Unity gera um `.meta` por arquivo/pasta e o GUID
dentro dele é o que mantém referências de cena/prefab válidas. Perder `.meta`
quebra a cena `Battlefield.unity` e os assets URP.

## Commits

Formato sugerido: `área: resumo no imperativo`

| Área | Exemplo |
|---|---|
| `core` | `core: corrige teleporte de unidade ao receber ordem` |
| `map` | `map: reduz granulação do albedo do terreno` |
| `ai` | `ai: IA constrói refinaria antes da segunda onda` |
| `ui` | `ui: tooltip nos botões de construção` |
| `build` | `build: adiciona etapa de smoke test ao pipeline` |
| `docs` | `docs: atualiza controles no README` |

## Tags de entrega

```powershell
git tag -a v0.2.1 -m "Fase 0.2.1 - HUD 2.0: cartoes de comando, tooltips e fila"
```

Uma tag por build entregue ao usuário. A mensagem deve dizer o que o build
contém e o resultado das verificações.

## Publicar um build

O build em si (`Builds/`) não entra no Git: o que se versiona é o código e a tag.
O binário é publicado como artefato (Release do GitHub, launcher, servidor).

```powershell
# 1. confirme que a versão em ProjectSetup.cs está correta (bundleVersion)
powershell -ExecutionPolicy Bypass -File Tools\build.ps1 -Smoke -Shot Builds\smoke.png

# 2. empacote (gera zip + .sha256 em Builds\)
powershell -ExecutionPolicy Bypass -File Tools\package.ps1

# 3. valide o pacote em uma pasta limpa
Expand-Archive Builds\WastelandDominion-Prototype-0.2.1-win64.zip -DestinationPath $env:TEMP\wd
& "$env:TEMP\wd\WastelandDominion.exe" -smoke     # exit 0 = ok

# 4. publique
git tag -a v0.2.1 -m "Fase 0.2.1 - HUD 2.0 (43/43)"
git push origin main --tags
```

O `.sha256` acompanha o zip para o jogador conferir o download. O `package.ps1`
injeta a versão no `LEIA-ME.txt` e embarca `LICENCA.txt`, `EULA.txt`,
`AVISOS-TERCEIROS.md` e `CREDITOS.md` — não edite esses arquivos dentro de
`Builds/`, eles são regenerados.

Antes de publicar, siga `Docs/RELEASE-CHECKLIST.md`. Licença e termos estão em
`LICENSE.md` e `EULA.md`; se a decisão de licenciamento mudar, esses dois arquivos
são o lugar, e o `package.ps1` propaga para o zip.

## Desfazer

```powershell
git restore Arquivo.cs            # descarta alteração não commitada
git restore --staged Arquivo.cs   # tira do stage
git reset --soft HEAD~1           # desfaz o commit, mantém as mudanças
```

Evite `git reset --hard` com trabalho não commitado: `Library/` é descartável,
código não.

## Se o Unity reimportar tudo

Normal ao trocar de branch ou depois de um `git clean`. O `Library/` é
reconstruído no primeiro open — alguns minutos. Não versione esse diretório
para "acelerar" o clone: são ~1,7 GB e mudam a cada sessão.
