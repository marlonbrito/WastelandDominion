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
git tag -a v0.2.0 -m "Fase 0.2 - pathfinding, minimapa, áudio"
```

Uma tag por build entregue ao usuário. A mensagem deve dizer o que o build
contém e o resultado das verificações.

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
