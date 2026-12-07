# Checklist de publicação — WASTELAND DOMINION

Usar antes de publicar qualquer build (Release do GitHub, itch.io, launcher ou link direto).
Cada item tem o motivo e onde resolver. **Nenhum item é opcional** para distribuição pública.

---

## 1. Licença e termos (bloqueante)

- [ ] `LICENSE.md` está com a decisão final (hoje: proprietária, todos os direitos reservados).
- [ ] `EULA.md` revisado — é o contrato que o jogador aceita ao executar.
- [ ] `LICENCA.txt` e `EULA.txt` dentro do zip correspondem aos arquivos da raiz.
      O `Tools\package.ps1` copia automaticamente; confira no zip extraído.
- [ ] `Docs/THIRD-PARTY-NOTICES.md` atualizado com todas as dependências do momento.
- [ ] `CREDITS.md` com autor e URL de todo asset não original.

> **Por que importa:** sem EULA, o jogador recebe o binário sem termo de uso, e você fica sem
> base para proibir redistribuição. Um zip publicado não pode ser "recolhido".

## 2. Versão e identificação

- [ ] `bundleVersion` em `Assets/_Project/Editor/ProjectSetup.cs` é a versão que está sendo
      publicada. É a fonte única — o `package.ps1` lê daqui.
- [ ] `ProjectSettings/ProjectSettings.asset` reflete o mesmo número (o setup reescreve).
- [ ] Nome do zip: `WastelandDominion-Prototype-<versão>-win64.zip`.
- [ ] `LEIA-ME.txt` no zip mostra a versão certa (o empacotador injeta `{VERSION}`).
- [ ] Tag do Git anotada criada **no commit que gerou aquele binário**:

      git tag -a v0.2.0 -m "Fase 0.2 - pathfinding A* e minimapa (31/31)"

## 3. Verificação automática

- [ ] `powershell -ExecutionPolicy Bypass -File Tools\build.ps1 -Smoke -Shot Builds\smoke.png`
      termina com `exit=0` e todas as checagens passando.
- [ ] `SelfTest` no editor passou (é a etapa 03 do script).
- [ ] Zero `FAIL` em `Logs/05_smoke_player.log`.
- [ ] Nenhum shader rosa no frame (`magenta` = 0%).

## 4. Pacote

- [ ] `powershell -ExecutionPolicy Bypass -File Tools\package.ps1` gerou zip + `.sha256`.
- [ ] Zip **não** contém a pasta `*_BurstDebugInformation_DoNotShip`.
- [ ] Zip **não** contém `.pdb` nem arquivos de símbolo.
- [ ] Hash confere:

      Get-FileHash Builds\WastelandDominion-Prototype-0.2.0-win64.zip -Algorithm SHA256

- [ ] Extraído em pasta limpa, `WastelandDominion.exe -smoke` retorna **exit 0**.
      (Passar na pasta de build não basta: o zip pode ter perdido um arquivo.)

## 5. Conteúdo do zip (conferir extraindo)

- [ ] `WastelandDominion.exe`, `UnityPlayer.dll`, `UnityCrashHandler64.exe`
- [ ] `WastelandDominion_Data/`, `MonoBleedingEdge/`, `D3D12/`
- [ ] `LEIA-ME.txt` (com versão correta)
- [ ] `LICENCA.txt`
- [ ] `EULA.txt`
- [ ] `CREDITOS.md`
- [ ] `AVISOS-TERCEIROS.md`
- [ ] screenshots opcionais

Nada além disso. Se aparecer `Library/`, `Logs/`, `obj/` ou `.cs`, o empacotamento está errado.

## 6. Publicação

- [ ] Notas da release escritas em pt-BR (o que mudou, o que quebrou, como testar).
- [ ] Aviso de SmartScreen mencionado (o `.exe` não é assinado — decisão pendente).
- [ ] Upload do zip **e** do `.sha256` juntos.
- [ ] `git push origin main --tags` feito depois do upload, nunca antes.
- [ ] Link do download testado em uma máquina/conta diferente (ou janela anônima).

## 7. Pendências conhecidas (aceitas nesta fase)

| Pendência | Impacto | Quando resolve |
|---|---|---|
| Executável sem assinatura Authenticode | SmartScreen avisa; alguns antivírus podem sinalizar falso positivo | Fase 0.4 (instalador) |
| Sem instalador/desinstalador | Distribuição por zip, o jogador extrai onde quiser | Fase 0.4 |
| Sem menu principal/opções | O jogo abre direto na partida | Fase 0.3 |
| Sem salvamento | Sessões não persistem | Fase 0.3 |

## 8. Depois de publicar

- [ ] Guardar o zip e o `.sha256` em armazenamento próprio (não depender só do GitHub).
- [ ] Registrar data, versão, hash e resultado do smoke em `BUILD_NOTES.md`.
- [ ] Se o build for retirado do ar, manter o registro — releases públicas ficam em cache e
      em espelhos.
