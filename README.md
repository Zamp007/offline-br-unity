# Offline BR Unity — Reconstrução Clean-Room Sem Direito Autoral

Projeto Unity 3D **100% offline** e **livre de direitos autorais**, criado com base na análise arquitetural via **REA** de `ff.ipa` (Free Fire 1.132.1 / Unity 2018.4.12f1 IL2CPP) — sem copiar nenhum modelo 3D, textura, áudio, logotipo ou código proprietário.

## Como Abrir e Jogar no Unity
1. Abra o **Unity Hub** e clique em **Add > Add project from disk**.
2. Selecione esta pasta (`offline-br-unity`) usando **Unity 2022.3 LTS** (ou Unity 6).
3. No menu superior do Unity, clique em **`Tools > Offline BR > Criar e Abrir Cena Offline`** (ou apenas pressione **Play** em qualquer cena vazia — o `AutoSceneBootstrap` monta o jogo inteiro automaticamente).

## Recursos Implementados (100% Procedurais / Sem Copyright)
- **Mapa Ilha Tática 400m×400m (`ProceduralIslandMap.cs`)**: 5 zonas nomeadas (*Base Central*, *Vila Norte*, *Porto Sul*, *Torre Leste*, *Acampamento Oeste*), estradas, casas com entrada/cobertura, contêineres, torres de vigia com rampa, árvores, rochas, caixas e oceano — com texturas geradas proceduralmente em runtime.
- **Movimentação TPS (`ThirdPersonController.cs` + `ThirdPersonCamera.cs`)**: andar (`WASD`), correr (`Shift`), agachar (`C`), deitar (`Z`), pular (`Espaço`), câmera sobre o ombro direito com colisão de parede e zoom ADS / Mira Sniper 4× (`Botão Direito`).
- **5 Armas Originais (`WeaponData.cs` + `WeaponSystem.cs`)**: `AR-47 Tático`, `SMG-9 Viper`, `SG-12 Impact` (7 projéteis), `SR-50 Falcon` (Sniper com luneta) e `P-18 Compact` — modelos 3D procedurais, recuo, dispersão dinâmica, recarga (`R`), troca rápida (`1/2/3`/Scroll) e **Headshot 2.5×**.
- **Sobrevivência & Parede Tática (`LootSystem.cs`)**: Kit Médico (`H` / `4`), Colete Tático, **Parede Tática Destrutível (`G`)** e coleta de loot no chão/caixas de eliminação (`E`/`F`).
- **29 Bots Offline com IA (`OfflineBotAI.cs`)**: patrulha, rotação automática para dentro da Safe Zone, combate contra o jogador e entre si, drop de loot ao morrer.
- **Safe Zone Retrátil (`SafeZoneController.cs`)** + **HUD Completo (`BattleRoyaleHUD.cs`)**: minimapa radar em tempo real, círculos da zona segura, blips de tiro, kill feed, hitmarkers e dano flutuante.
- **Áudio Sintetizado em Memória (`ProceduralAssets.cs`)**: tiros, recarga, passos, hitmarker, headshot e cura gerados via `AudioClip.Create` (zero arquivos externos).
