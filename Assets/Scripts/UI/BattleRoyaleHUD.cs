using UnityEngine;

namespace OfflineBR
{
    /// <summary>
    /// Full Mobile Battle Royale HUD:
    /// - Top-center Compass Bar (N/NE/E/SE/S/SW/W/NW)
    /// - Top-left Radar Minimap (Safe Zone, Next Zone, Airdrops, Gunfire Blips, Player arrow)
    /// - Top-right Alive / Kills / Config (Pause) badges + Kill Feed
    /// - Bottom-center HP (200) + EP (100) + Vest/Helmet indicators
    /// - Bottom-right Tappable Weapon Cards (tap to switch / tap active to reload)
    /// - Dynamic Red-on-Enemy Crosshair + Headshot X Hitmarker + Floating Damage Numbers
    /// - In-Match Quick Settings Overlay (Aim Mode: Padrao / Mira Precisa / Controle Total + Sensitivity + Return to Lobby)
    /// </summary>
    public class BattleRoyaleHUD : MonoBehaviour
    {
        private Texture2D _whiteTex;
        private GUIStyle _boldLabel;
        private GUIStyle _smallLabel;
        private GUIStyle _centerBold;
        private GUIStyle _bigTitle;
        private GUIStyle _btnStyle;

        private void Awake()
        {
            _whiteTex = new Texture2D(1, 1);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();
        }

        private void EnsureStyles()
        {
            if (_boldLabel != null) return;
            float sc = Mathf.Clamp(Screen.height / 720f, 0.75f, 1.55f);

            _boldLabel = new GUIStyle(GUI.skin.label);
            _boldLabel.fontStyle = FontStyle.Bold;
            _boldLabel.fontSize = Mathf.RoundToInt(14 * sc);
            _boldLabel.normal.textColor = Color.white;

            _smallLabel = new GUIStyle(GUI.skin.label);
            _smallLabel.fontSize = Mathf.RoundToInt(12 * sc);
            _smallLabel.normal.textColor = new Color(0.90f, 0.92f, 0.96f);

            _centerBold = new GUIStyle(_boldLabel);
            _centerBold.alignment = TextAnchor.MiddleCenter;

            _bigTitle = new GUIStyle(_centerBold);
            _bigTitle.fontSize = Mathf.RoundToInt(36 * sc);

            _btnStyle = new GUIStyle(GUI.skin.button);
            _btnStyle.fontStyle = FontStyle.Bold;
            _btnStyle.fontSize = Mathf.RoundToInt(14 * sc);
            _btnStyle.normal.textColor = Color.white;
        }

        private void OnGUI()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Player == null) return;
            EnsureStyles();

            var player = gm.Player;
            bool isSniperScope = player.TpsCamera != null && player.TpsCamera.IsAiming &&
                                 player.Weapons != null && player.Weapons.ActiveWeapon != null &&
                                 player.Weapons.ActiveWeapon.Spec.Archetype == WeaponArchetype.AWMApex;

            if (isSniperScope && player.IsAlive && !gm.MatchEnded && !gm.IsPaused)
                DrawSniperScope();

            DrawCompass(player);
            DrawMinimap(gm);
            DrawTopRightCounters(gm);
            DrawKillFeed(gm);
            DrawBottomHealthAndEP(player);
            DrawWeaponPanel(player);
            DrawFloatingDamages(gm);

            if (player.IsAlive && !gm.MatchEnded && !gm.IsPaused)
            {
                if (!isSniperScope) DrawCrosshair(gm, player);
                DrawProgressAndWarnings(gm, player);
            }

            if (gm.IsPaused && !gm.MatchEnded)
                DrawPauseSettingsOverlay(gm);

            if (gm.MatchEnded)
                DrawMatchSummary(gm);
        }

        private void DrawCompass(ThirdPersonController player)
        {
            float w = 240f;
            float x = (Screen.width - w) * 0.5f;
            DrawSolidRect(new Rect(x, 10f, w, 24f), new Color(0.06f, 0.08f, 0.12f, 0.72f));
            float yaw = player.TpsCamera != null ? ((player.TpsCamera.Yaw % 360f) + 360f) % 360f : 0f;
            string[] dirs = { "N", "NE", "L", "SE", "S", "SO", "O", "NO" };
            int idx = Mathf.RoundToInt(yaw / 45f) % 8;
            GUI.Label(new Rect(x, 10f, w, 24f), dirs[idx] + "   " + Mathf.RoundToInt(yaw) + "\u00B0  |  " + PlayerProfile.GetAimModeLabel(PlayerProfile.AimMode), _centerBold);
        }

        private void DrawMinimap(GameManager gm)
        {
            float s = Mathf.Clamp(Screen.height / 720f, 0.75f, 1.45f);
            float size = 140f * s;
            float pad = 12f * s;
            Rect mapRect = new Rect(pad, pad, size, size);

            DrawSolidRect(new Rect(pad - 2f, pad - 2f, size + 4f, size + 4f), new Color(0.08f, 0.10f, 0.14f, 0.88f));
            DrawSolidRect(mapRect, new Color(0.18f, 0.34f, 0.17f, 0.90f));

            float halfMap = gm.Map != null ? gm.Map.MapHalfSize : 180f;

            DrawSolidRect(new Rect(mapRect.x + size * 0.5f - 2f, mapRect.y, 4f, size), new Color(0.30f, 0.31f, 0.33f, 0.85f));
            DrawSolidRect(new Rect(mapRect.x, mapRect.y + size * 0.5f - 2f, size, 4f), new Color(0.30f, 0.31f, 0.33f, 0.85f));

            if (gm.SafeZone != null)
            {
                DrawMapCircle(mapRect, halfMap, gm.SafeZone.CurrentCenter, gm.SafeZone.CurrentRadius, new Color(0.22f, 0.76f, 1f, 0.95f));
                DrawMapCircle(mapRect, halfMap, gm.SafeZone.NextCenter, gm.SafeZone.NextRadius, new Color(1f, 1f, 1f, 0.85f));
            }

            // Airdrop gold diamonds
            if (gm.Map != null)
            {
                for (int i = 0; i < gm.Map.ActiveAirdrops.Count; i++)
                {
                    Vector2 ap = WorldToMinimap(mapRect, halfMap, gm.Map.ActiveAirdrops[i]);
                    DrawSolidRect(new Rect(ap.x - 4f, ap.y - 4f, 8f, 8f), new Color(1f, 0.80f, 0.12f, 0.98f));
                }
            }

            // Enemy gunfire red dots
            for (int i = 0; i < gm.GunfireBlips.Count; i++)
            {
                Vector2 pt = WorldToMinimap(mapRect, halfMap, gm.GunfireBlips[i].WorldPos);
                DrawSolidRect(new Rect(pt.x - 3f, pt.y - 3f, 6f, 6f), new Color(1f, 0.22f, 0.18f, 0.95f));
            }

            // Player dot + look direction
            Vector2 pPos = WorldToMinimap(mapRect, halfMap, gm.Player.Position);
            Vector3 fwd = gm.Player.transform.forward;
            Vector2 tip = pPos + new Vector2(fwd.x, -fwd.z).normalized * 7f;
            DrawSolidRect(new Rect(tip.x - 2f, tip.y - 2f, 4f, 4f), Color.yellow);
            DrawSolidRect(new Rect(pPos.x - 3.5f, pPos.y - 3.5f, 7f, 7f), new Color(0.15f, 0.98f, 0.38f));

            if (gm.SafeZone != null)
            {
                Rect timerRect = new Rect(pad, pad + size + 5f, size, 22f * s);
                DrawSolidRect(timerRect, new Color(0.08f, 0.10f, 0.14f, 0.82f));
                string state = gm.SafeZone.IsShrinking ? "FECHANDO: " : "ZONA " + (gm.SafeZone.Stage + 1) + ": ";
                int secs = Mathf.CeilToInt(Mathf.Max(0f, gm.SafeZone.PhaseTimeRemaining));
                GUI.Label(new Rect(timerRect.x + 6f, timerRect.y + 2f, timerRect.width - 8f, 20f * s), state + secs + "s", _smallLabel);
            }
        }

        private Vector2 WorldToMinimap(Rect mapRect, float halfMap, Vector3 worldPos)
        {
            float nx = Mathf.Clamp01((worldPos.x / (halfMap * 2f)) + 0.5f);
            float nz = Mathf.Clamp01(0.5f - (worldPos.z / (halfMap * 2f)));
            return new Vector2(mapRect.x + nx * mapRect.width, mapRect.y + nz * mapRect.height);
        }

        private void DrawMapCircle(Rect mapRect, float halfMap, Vector3 center, float radius, Color col)
        {
            int steps = 48;
            for (int i = 0; i < steps; i++)
            {
                float a = (i / (float)steps) * Mathf.PI * 2f;
                Vector3 wp = new Vector3(center.x + Mathf.Cos(a) * radius, 0f, center.z + Mathf.Sin(a) * radius);
                Vector2 mp = WorldToMinimap(mapRect, halfMap, wp);
                if (mapRect.Contains(mp))
                    DrawSolidRect(new Rect(mp.x - 1f, mp.y - 1f, 2f, 2f), col);
            }
        }

        private void DrawTopRightCounters(GameManager gm)
        {
            float s = Mathf.Clamp(Screen.height / 720f, 0.75f, 1.45f);
            float x = Screen.width - 275f * s;

            DrawSolidRect(new Rect(x, 12f * s, 94f * s, 32f * s), new Color(0.08f, 0.10f, 0.14f, 0.84f));
            GUI.Label(new Rect(x, 12f * s, 94f * s, 32f * s), "VIVOS: " + gm.AliveCount, _centerBold);

            DrawSolidRect(new Rect(x + 98f * s, 12f * s, 96f * s, 32f * s), new Color(0.72f, 0.18f, 0.12f, 0.88f));
            GUI.Label(new Rect(x + 98f * s, 12f * s, 96f * s, 32f * s), "ABATES: " + gm.PlayerKills, _centerBold);

            // Settings / Pause Gear button
            Rect gearRect = new Rect(x + 198f * s, 12f * s, 66f * s, 32f * s);
            DrawSolidRect(gearRect, new Color(0.14f, 0.18f, 0.25f, 0.88f));
            if (GUI.Button(gearRect, "MENU", _centerBold))
            {
                gm.IsPaused = !gm.IsPaused;
                if (!Application.isMobilePlatform)
                {
                    Cursor.lockState = gm.IsPaused ? CursorLockMode.None : CursorLockMode.Locked;
                    Cursor.visible = gm.IsPaused;
                }
            }
        }

        private void DrawKillFeed(GameManager gm)
        {
            float s = Mathf.Clamp(Screen.height / 720f, 0.75f, 1.45f);
            float y = 52f * s;
            for (int i = 0; i < gm.KillFeed.Count; i++)
            {
                var k = gm.KillFeed[i];
                Rect r = new Rect(Screen.width - 295f * s, y, 282f * s, 22f * s);
                DrawSolidRect(r, k.InvolvesPlayer ? new Color(0.76f, 0.44f, 0.08f, 0.86f) : new Color(0.08f, 0.10f, 0.14f, 0.72f));
                GUI.Label(new Rect(r.x + 8f, r.y + 1f, r.width - 12f, 20f * s), k.Text, _smallLabel);
                y += 24f * s;
            }
        }

        private void DrawBottomHealthAndEP(ThirdPersonController player)
        {
            float s = Mathf.Clamp(Screen.height / 720f, 0.75f, 1.45f);
            float barW = 280f * s;
            float x = (Screen.width - barW) * 0.5f;
            float y = Screen.height - 54f * s;

            // EP (Yellow-Orange Energy bar) + Armor Vest bar side by side above HP
            float halfW = barW * 0.49f;
            DrawSolidRect(new Rect(x, y - 12f * s, halfW, 9f * s), new Color(0.08f, 0.10f, 0.14f, 0.86f));
            DrawSolidRect(new Rect(x + 1f, y - 11f * s, (halfW - 2f) * Mathf.Clamp01(player.EP / player.MaxEP), 7f * s), new Color(0.98f, 0.68f, 0.12f));

            DrawSolidRect(new Rect(x + halfW + 4f, y - 12f * s, halfW, 9f * s), new Color(0.08f, 0.10f, 0.14f, 0.86f));
            DrawSolidRect(new Rect(x + halfW + 5f, y - 11f * s, (halfW - 2f) * Mathf.Clamp01(player.Armor / player.MaxArmor), 7f * s), new Color(0.20f, 0.68f, 0.98f));

            // HP bar
            DrawSolidRect(new Rect(x, y, barW, 22f * s), new Color(0.08f, 0.10f, 0.14f, 0.90f));
            float hpPct = Mathf.Clamp01(player.Health / player.MaxHealth);
            Color hpCol = hpPct > 0.35f ? new Color(0.92f, 0.95f, 0.98f) : new Color(0.95f, 0.22f, 0.18f);
            DrawSolidRect(new Rect(x + 2f, y + 2f, (barW - 4f) * hpPct, 18f * s), hpCol);

            var oldCol = _centerBold.normal.textColor;
            _centerBold.normal.textColor = new Color(0.10f, 0.12f, 0.15f);
            GUI.Label(new Rect(x, y, barW, 22f * s), "HP " + Mathf.CeilToInt(player.Health) + " / " + (int)player.MaxHealth + "   (Cap.Lv" + player.HelmetLevel + ")", _centerBold);
            _centerBold.normal.textColor = oldCol;
        }

        private void DrawWeaponPanel(ThirdPersonController player)
        {
            if (player.Weapons == null) return;
            float s = Mathf.Clamp(Screen.height / 720f, 0.75f, 1.45f);
            float panelW = 228f * s;
            float x = Screen.width - panelW - 12f * s;
            float y = Screen.height - 92f * s;

            for (int i = 0; i < 3; i++)
            {
                var slot = player.Weapons.Slots[i];
                bool active = (i == player.Weapons.ActiveSlot);
                Rect r = new Rect(x, y + i * 28f * s, panelW, 25f * s);
                DrawSolidRect(r, active ? new Color(0.90f, 0.56f, 0.12f, 0.92f) : new Color(0.08f, 0.10f, 0.14f, 0.78f));
                string txt = slot != null
                    ? "[" + (i + 1) + "] " + slot.Spec.Name + "   " + slot.AmmoInMag + "/" + slot.ReserveAmmo
                    : "[" + (i + 1) + "] Vazio";
                if (GUI.Button(r, txt, active ? _boldLabel : _smallLabel) && slot != null)
                {
                    player.Weapons.SelectSlot(i);
                }
            }
        }

        private void DrawCrosshair(GameManager gm, ThirdPersonController player)
        {
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            float gap = 5f + (player.Weapons != null ? player.Weapons.CurrentSpreadDegrees * 3.0f : 4f);
            float len = 10f;

            bool enemyInCone = player.TpsCamera != null && player.TpsCamera.HasEnemyInCrosshair;
            Color c = gm.HitmarkerActive
                ? (gm.HitmarkerIsHeadshot ? new Color(1f, 0.12f, 0.10f) : new Color(1f, 0.88f, 0.15f))
                : (enemyInCone ? new Color(1f, 0.22f, 0.18f) : Color.white);

            DrawSolidRect(new Rect(cx - gap - len, cy - 1f, len, 2f), c);
            DrawSolidRect(new Rect(cx + gap, cy - 1f, len, 2f), c);
            DrawSolidRect(new Rect(cx - 1f, cy - gap - len, 2f, len), c);
            DrawSolidRect(new Rect(cx - 1f, cy + gap, 2f, len), c);
            DrawSolidRect(new Rect(cx - 1.5f, cy - 1.5f, 3f, 3f), c);
        }

        private void DrawSniperScope()
        {
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            float side = Screen.width * 0.22f;
            Color blk = new Color(0f, 0f, 0f, 0.92f);
            DrawSolidRect(new Rect(0, 0, side, Screen.height), blk);
            DrawSolidRect(new Rect(Screen.width - side, 0, side, Screen.height), blk);
            DrawSolidRect(new Rect(0, cy - 0.5f, Screen.width, 1f), new Color(0.15f, 0.95f, 0.30f, 0.85f));
            DrawSolidRect(new Rect(cx - 0.5f, 0, 1f, Screen.height), new Color(0.15f, 0.95f, 0.30f, 0.85f));
            DrawSolidRect(new Rect(cx - 2f, cy - 2f, 4f, 4f), Color.red);
        }

        private void DrawProgressAndWarnings(GameManager gm, ThirdPersonController player)
        {
            float cx = Screen.width * 0.5f;

            if (!Application.isMobilePlatform && player.NearbyLoot != null)
            {
                Rect r = new Rect(cx - 140f, Screen.height * 0.62f, 280f, 30f);
                DrawSolidRect(r, new Color(0.08f, 0.10f, 0.14f, 0.85f));
                GUI.Label(r, "[F] Pegar " + player.NearbyLoot.Label, _centerBold);
            }

            if (player.IsHealing)
                DrawProgressPrompt(cx, Screen.height * 0.70f, "Usando Kit Médico...", player.HealProgress, new Color(0.2f, 0.88f, 0.35f));
            else if (player.Weapons != null && player.Weapons.IsReloading)
                DrawProgressPrompt(cx, Screen.height * 0.70f, "Recarregando...", player.Weapons.ReloadProgress, new Color(0.98f, 0.72f, 0.15f));

            if (gm.SafeZone != null && !gm.SafeZone.IsInsideSafeZone(player.Position))
            {
                Rect r = new Rect(cx - 175f, 44f, 350f, 28f);
                DrawSolidRect(r, new Color(0.78f, 0.14f, 0.12f, 0.88f));
                GUI.Label(r, "FORA DA ZONA SEGURA! CORRA PARA O CÍRCULO!", _centerBold);
            }
        }

        private void DrawProgressPrompt(float cx, float y, string title, float progress, Color barColor)
        {
            Rect r = new Rect(cx - 110f, y, 220f, 36f);
            DrawSolidRect(r, new Color(0.08f, 0.10f, 0.14f, 0.85f));
            GUI.Label(new Rect(r.x, r.y + 2f, r.width, 18f), title, _centerBold);
            DrawSolidRect(new Rect(r.x + 8f, r.y + 23f, (r.width - 16f) * Mathf.Clamp01(progress), 7f), barColor);
        }

        private void DrawFloatingDamages(GameManager gm)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            for (int i = 0; i < gm.DamagePopups.Count; i++)
            {
                var d = gm.DamagePopups[i];
                Vector3 sp = cam.WorldToScreenPoint(d.WorldPos);
                if (sp.z <= 0f) continue;
                var prev = _centerBold.normal.textColor;
                _centerBold.normal.textColor = d.IsHeadshot ? new Color(1f, 0.14f, 0.12f) : new Color(1f, 0.90f, 0.22f);
                string txt = d.IsHeadshot ? d.Amount + "!" : d.Amount.ToString();
                GUI.Label(new Rect(sp.x - 32f, Screen.height - sp.y - 22f, 64f, 26f), txt, _centerBold);
                _centerBold.normal.textColor = prev;
            }
        }

        private void DrawPauseSettingsOverlay(GameManager gm)
        {
            DrawSolidRect(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.65f));
            float w = 390f, h = 330f;
            Rect c = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            DrawSolidRect(c, new Color(0.09f, 0.11f, 0.16f, 0.96f));

            GUI.Label(new Rect(c.x, c.y + 12f, w, 30f), "CONFIGURAÇÕES DA PARTIDA", _centerBold);

            AimAssistMode[] modes = { AimAssistMode.Padrao, AimAssistMode.MiraPrecisa, AimAssistMode.ControleTotal };
            float my = c.y + 52f;
            for (int i = 0; i < modes.Length; i++)
            {
                bool sel = (PlayerProfile.AimMode == modes[i]);
                DrawSolidRect(new Rect(c.x + 20f, my, w - 40f, 34f), sel ? new Color(0.18f, 0.62f, 0.92f) : new Color(0.16f, 0.20f, 0.28f));
                if (GUI.Button(new Rect(c.x + 20f, my, w - 40f, 34f), PlayerProfile.GetAimModeLabel(modes[i]), _centerBold))
                {
                    PlayerProfile.AimMode = modes[i];
                    PlayerProfile.Save();
                }
                my += 40f;
            }

            GUI.Label(new Rect(c.x + 20f, my + 6f, w - 40f, 24f), "Sensibilidade: " + Mathf.RoundToInt((PlayerProfile.Sensitivity / 5.5f) * 100f) + "%", _centerBold);
            PlayerProfile.Sensitivity = GUI.HorizontalSlider(new Rect(c.x + 24f, my + 32f, w - 48f, 24f), PlayerProfile.Sensitivity, 0.6f, 5.5f);
            PlayerProfile.Save();

            DrawSolidRect(new Rect(c.x + 20f, c.y + h - 94f, w - 40f, 36f), new Color(0.20f, 0.66f, 0.30f));
            if (GUI.Button(new Rect(c.x + 20f, c.y + h - 94f, w - 40f, 36f), "CONTINUAR PARTIDA", _centerBold))
            {
                gm.IsPaused = false;
                if (!Application.isMobilePlatform) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            }

            DrawSolidRect(new Rect(c.x + 20f, c.y + h - 50f, w - 40f, 36f), new Color(0.76f, 0.20f, 0.16f));
            if (GUI.Button(new Rect(c.x + 20f, c.y + h - 50f, w - 40f, 36f), "VOLTAR AO LOBBY", _centerBold))
            {
                gm.ReturnToLobby();
            }
        }

        private void DrawMatchSummary(GameManager gm)
        {
            DrawSolidRect(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.68f));
            float w = 460f, h = 250f;
            Rect card = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            DrawSolidRect(card, new Color(0.09f, 0.11f, 0.16f, 0.96f));

            var prev = _bigTitle.normal.textColor;
            _bigTitle.normal.textColor = gm.PlayerWon ? new Color(1f, 0.78f, 0.18f) : new Color(0.95f, 0.26f, 0.22f);
            GUI.Label(new Rect(card.x, card.y + 18f, w, 52f), gm.PlayerWon ? "BOOYAH! VITÓRIA #1" : "ELIMINADO", _bigTitle);
            _bigTitle.normal.textColor = prev;

            GUI.Label(new Rect(card.x, card.y + 82f, w, 26f),
                "Abates: " + gm.PlayerKills + "   |   Capas: " + gm.PlayerHeadshots + "   |   Posição: #" + (gm.PlayerWon ? 1 : gm.AliveCount + 1), _centerBold);
            GUI.Label(new Rect(card.x, card.y + 114f, w, 24f),
                "Tempo sobrevivido: " + Mathf.FloorToInt(gm.MatchElapsed) + "s", _centerBold);

            DrawSolidRect(new Rect(card.x + 30f, card.y + 172f, 190f, 44f), new Color(0.92f, 0.62f, 0.12f));
            if (GUI.Button(new Rect(card.x + 30f, card.y + 172f, 190f, 44f), "JOGAR NOVAMENTE", _centerBold))
                gm.RestartOfflineMatch();

            DrawSolidRect(new Rect(card.x + 240f, card.y + 172f, 190f, 44f), new Color(0.18f, 0.34f, 0.56f));
            if (GUI.Button(new Rect(card.x + 240f, card.y + 172f, 190f, 44f), "VOLTAR AO LOBBY", _centerBold))
                gm.ReturnToLobby();
        }

        private void DrawSolidRect(Rect r, Color col)
        {
            Color prev = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = prev;
        }
    }
}
