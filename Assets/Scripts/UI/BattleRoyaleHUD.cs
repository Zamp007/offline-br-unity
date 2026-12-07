using UnityEngine;

namespace OfflineBR
{
    /// <summary>
    /// Complete Offline Battle Royale HUD rendered with zero external UI textures:
    /// Live Radar Minimap, Safe Zone countdown, Alive/Kills badges, HP/Armor/Medkit/Cover bars,
    /// Weapon slots, dynamic Crosshair & Hitmarkers, Floating Damage, Sniper Scope & Victory/Defeat screen.
    /// </summary>
    public class BattleRoyaleHUD : MonoBehaviour
    {
        private Texture2D _whiteTex;
        private GUIStyle _boxStyle;
        private GUIStyle _boldLabel;
        private GUIStyle _smallLabel;
        private GUIStyle _centerBold;
        private GUIStyle _bigTitle;

        private void Awake()
        {
            _whiteTex = new Texture2D(1, 1);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();
        }

        private void EnsureStyles()
        {
            if (_boxStyle != null) return;

            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = _whiteTex;

            _boldLabel = new GUIStyle(GUI.skin.label);
            _boldLabel.fontStyle = FontStyle.Bold;
            _boldLabel.fontSize = 14;
            _boldLabel.normal.textColor = Color.white;

            _smallLabel = new GUIStyle(GUI.skin.label);
            _smallLabel.fontSize = 12;
            _smallLabel.normal.textColor = new Color(0.88f, 0.90f, 0.94f);

            _centerBold = new GUIStyle(_boldLabel);
            _centerBold.alignment = TextAnchor.MiddleCenter;

            _bigTitle = new GUIStyle(_centerBold);
            _bigTitle.fontSize = 36;
        }

        private void OnGUI()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Player == null) return;
            EnsureStyles();

            var player = gm.Player;
            bool isSniperScope = player.TpsCamera != null && player.TpsCamera.IsAiming &&
                                 player.Weapons != null && player.Weapons.ActiveWeapon != null &&
                                 player.Weapons.ActiveWeapon.Spec.Archetype == WeaponArchetype.SniperRifle;

            if (isSniperScope && player.IsAlive && !gm.MatchEnded)
                DrawSniperScope();

            DrawMinimap(gm);
            DrawTopRightCounters(gm);
            DrawKillFeed(gm);
            DrawBottomHealthAndUtilities(player);
            DrawWeaponPanel(player);
            DrawFloatingDamages(gm);

            if (player.IsAlive && !gm.MatchEnded)
            {
                if (!isSniperScope) DrawCrosshair(gm, player);
                DrawLootAndActionPrompts(player);
                DrawOutsideZoneWarning(gm, player);
            }

            if (gm.MatchEnded)
                DrawMatchSummary(gm);
        }

        private void DrawMinimap(GameManager gm)
        {
            float size = 152f;
            float pad = 14f;
            Rect mapRect = new Rect(pad, pad, size, size);

            DrawSolidRect(new Rect(pad - 2f, pad - 2f, size + 4f, size + 4f), new Color(0.08f, 0.10f, 0.12f, 0.85f));
            DrawSolidRect(mapRect, new Color(0.16f, 0.28f, 0.16f, 0.90f));

            float halfMap = gm.Map != null ? gm.Map.MapHalfSize : 180f;

            // Cross roads on minimap
            DrawSolidRect(new Rect(mapRect.x + size * 0.5f - 2f, mapRect.y, 4f, size), new Color(0.30f, 0.31f, 0.33f, 0.8f));
            DrawSolidRect(new Rect(mapRect.x, mapRect.y + size * 0.5f - 2f, size, 4f), new Color(0.30f, 0.31f, 0.33f, 0.8f));

            // Safe Zone & Next Zone rings (drawn with pixel dots around perimeter)
            if (gm.SafeZone != null)
            {
                DrawMapCircle(mapRect, halfMap, gm.SafeZone.CurrentCenter, gm.SafeZone.CurrentRadius, new Color(0.22f, 0.72f, 1f, 0.95f));
                DrawMapCircle(mapRect, halfMap, gm.SafeZone.NextCenter, gm.SafeZone.NextRadius, new Color(1f, 1f, 1f, 0.8f));
            }

            // Recent gunfire blips (red dots)
            for (int i = 0; i < gm.GunfireBlips.Count; i++)
            {
                Vector2 pt = WorldToMinimap(mapRect, halfMap, gm.GunfireBlips[i].WorldPos);
                DrawSolidRect(new Rect(pt.x - 3f, pt.y - 3f, 6f, 6f), new Color(1f, 0.22f, 0.18f, 0.95f));
            }

            // Player dot + facing tick
            Vector2 pPos = WorldToMinimap(mapRect, halfMap, gm.Player.Position);
            Vector3 fwd = gm.Player.transform.forward;
            Vector2 tip = pPos + new Vector2(fwd.x, -fwd.z).normalized * 7f;
            DrawSolidRect(new Rect(tip.x - 2f, tip.y - 2f, 4f, 4f), Color.yellow);
            DrawSolidRect(new Rect(pPos.x - 3.5f, pPos.y - 3.5f, 7f, 7f), new Color(0.15f, 0.95f, 0.35f));

            // Zone Timer below minimap
            if (gm.SafeZone != null)
            {
                Rect timerRect = new Rect(pad, pad + size + 6f, size, 24f);
                DrawSolidRect(timerRect, new Color(0.08f, 0.10f, 0.14f, 0.80f));
                string state = gm.SafeZone.IsShrinking ? "FECHANDO: " : "ZONA " + (gm.SafeZone.Stage + 1) + ": ";
                int secs = Mathf.CeilToInt(Mathf.Max(0f, gm.SafeZone.PhaseTimeRemaining));
                GUI.Label(new Rect(timerRect.x + 8f, timerRect.y + 3f, timerRect.width - 10f, 20f), state + secs + "s", _smallLabel);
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
            float x = Screen.width - 210f;
            DrawSolidRect(new Rect(x, 14f, 92f, 34f), new Color(0.08f, 0.10f, 0.14f, 0.82f));
            GUI.Label(new Rect(x, 14f, 92f, 34f), "VIVOS: " + gm.AliveCount, _centerBold);

            DrawSolidRect(new Rect(x + 100f, 14f, 96f, 34f), new Color(0.65f, 0.16f, 0.12f, 0.85f));
            GUI.Label(new Rect(x + 100f, 14f, 96f, 34f), "ABATES: " + gm.PlayerKills, _centerBold);
        }

        private void DrawKillFeed(GameManager gm)
        {
            float y = 58f;
            for (int i = 0; i < gm.KillFeed.Count; i++)
            {
                var k = gm.KillFeed[i];
                Rect r = new Rect(Screen.width - 300f, y, 286f, 22f);
                DrawSolidRect(r, k.InvolvesPlayer ? new Color(0.65f, 0.42f, 0.08f, 0.82f) : new Color(0.08f, 0.10f, 0.14f, 0.72f));
                GUI.Label(new Rect(r.x + 8f, r.y + 2f, r.width - 12f, 20f), k.Text, _smallLabel);
                y += 25f;
            }
        }

        private void DrawBottomHealthAndUtilities(ThirdPersonController player)
        {
            float barW = 290f;
            float x = (Screen.width - barW) * 0.5f;
            float y = Screen.height - 62f;

            // Armor bar
            DrawSolidRect(new Rect(x, y, barW, 10f), new Color(0.08f, 0.10f, 0.14f, 0.85f));
            DrawSolidRect(new Rect(x + 1f, y + 1f, (barW - 2f) * Mathf.Clamp01(player.Armor / player.MaxArmor), 8f), new Color(0.20f, 0.65f, 0.98f));

            // HP bar
            DrawSolidRect(new Rect(x, y + 14f, barW, 22f), new Color(0.08f, 0.10f, 0.14f, 0.88f));
            float hpPct = Mathf.Clamp01(player.Health / player.MaxHealth);
            Color hpCol = hpPct > 0.35f ? new Color(0.88f, 0.92f, 0.96f) : new Color(0.92f, 0.22f, 0.18f);
            DrawSolidRect(new Rect(x + 2f, y + 16f, (barW - 4f) * hpPct, 18f), hpCol);

            var oldCol = _centerBold.normal.textColor;
            _centerBold.normal.textColor = new Color(0.10f, 0.12f, 0.15f);
            GUI.Label(new Rect(x, y + 14f, barW, 22f), "HP " + Mathf.CeilToInt(player.Health) + " / " + (int)player.MaxHealth, _centerBold);
            _centerBold.normal.textColor = oldCol;

            // Quick utility badges left of HP
            DrawSolidRect(new Rect(x - 160f, y + 4f, 72f, 32f), new Color(0.10f, 0.35f, 0.18f, 0.85f));
            GUI.Label(new Rect(x - 160f, y + 4f, 72f, 32f), "[H] Kit:" + player.Medkits, _centerBold);

            DrawSolidRect(new Rect(x - 82f, y + 4f, 74f, 32f), new Color(0.10f, 0.38f, 0.48f, 0.85f));
            GUI.Label(new Rect(x - 82f, y + 4f, 74f, 32f), "[G] Gel:" + player.CoverWalls, _centerBold);

            // Stance & Controls hint at very bottom
            string stanceTxt = player.Stance == CharacterStance.Prone ? "DEITADO" : (player.Stance == CharacterStance.Crouch ? "AGACHADO" : (player.IsSprinting ? "CORRENDO" : "EM PÉ"));
            GUI.Label(new Rect(14f, Screen.height - 26f, 520f, 22f),
                stanceTxt + "  |  WASD Mover | Shift Correr | C Agachar | Z Deitar | Espaço Pular | RMB Mira | R Recarregar | ESC Mouse", _smallLabel);
        }

        private void DrawWeaponPanel(ThirdPersonController player)
        {
            if (player.Weapons == null) return;
            float panelW = 240f;
            float x = Screen.width - panelW - 14f;
            float y = Screen.height - 102f;

            for (int i = 0; i < 3; i++)
            {
                var slot = player.Weapons.Slots[i];
                bool active = (i == player.Weapons.ActiveSlot);
                Rect r = new Rect(x, y + i * 28f, panelW, 25f);
                DrawSolidRect(r, active ? new Color(0.85f, 0.56f, 0.12f, 0.90f) : new Color(0.08f, 0.10f, 0.14f, 0.72f));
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
            float gap = 5f + (player.Weapons != null ? player.Weapons.CurrentSpreadDegrees * 3.2f : 4f);
            float len = 9f;

            Color c = gm.HitmarkerActive
                ? (gm.HitmarkerIsHeadshot ? new Color(1f, 0.18f, 0.12f) : new Color(1f, 0.85f, 0.15f))
                : Color.white;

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
            DrawSolidRect(new Rect(0, cy - 0.5f, Screen.width, 1f), new Color(0.1f, 0.9f, 0.25f, 0.85f));
            DrawSolidRect(new Rect(cx - 0.5f, 0, 1f, Screen.height), new Color(0.1f, 0.9f, 0.25f, 0.85f));
            DrawSolidRect(new Rect(cx - 2f, cy - 2f, 4f, 4f), Color.red);
        }

        private void DrawLootAndActionPrompts(ThirdPersonController player)
        {
            float cx = Screen.width * 0.5f;

            if (player.NearbyLoot != null)
            {
                Rect r = new Rect(cx - 140f, Screen.height * 0.62f, 280f, 30f);
                DrawSolidRect(r, new Color(0.08f, 0.10f, 0.14f, 0.85f));
                GUI.Label(r, "[F] Pegar " + player.NearbyLoot.Label, _centerBold);
            }

            if (player.IsHealing)
            {
                DrawProgressPrompt(cx, Screen.height * 0.70f, "Usando Kit Médico...", player.HealProgress, new Color(0.2f, 0.85f, 0.35f));
            }
            else if (player.Weapons != null && player.Weapons.IsReloading)
            {
                DrawProgressPrompt(cx, Screen.height * 0.70f, "Recarregando...", player.Weapons.ReloadProgress, new Color(0.95f, 0.72f, 0.15f));
            }
        }

        private void DrawProgressPrompt(float cx, float y, string title, float progress, Color barColor)
        {
            Rect r = new Rect(cx - 110f, y, 220f, 36f);
            DrawSolidRect(r, new Color(0.08f, 0.10f, 0.14f, 0.85f));
            GUI.Label(new Rect(r.x, r.y + 2f, r.width, 18f), title, _centerBold);
            DrawSolidRect(new Rect(r.x + 8f, r.y + 23f, (r.width - 16f) * Mathf.Clamp01(progress), 7f), barColor);
        }

        private void DrawOutsideZoneWarning(GameManager gm, ThirdPersonController player)
        {
            if (gm.SafeZone != null && !gm.SafeZone.IsInsideSafeZone(player.Position))
            {
                Rect r = new Rect(Screen.width * 0.5f - 170f, 56f, 340f, 30f);
                DrawSolidRect(r, new Color(0.75f, 0.12f, 0.10f, 0.85f));
                GUI.Label(r, "FORA DA ZONA SEGURA! CORRA PARA O CÍRCULO!", _centerBold);
            }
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
                _centerBold.normal.textColor = d.IsHeadshot ? new Color(1f, 0.20f, 0.15f) : new Color(1f, 0.90f, 0.25f);
                GUI.Label(new Rect(sp.x - 30f, Screen.height - sp.y - 20f, 60f, 24f), d.Amount.ToString(), _centerBold);
                _centerBold.normal.textColor = prev;
            }
        }

        private void DrawMatchSummary(GameManager gm)
        {
            DrawSolidRect(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.65f));
            float w = 440f, h = 230f;
            Rect card = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            DrawSolidRect(card, new Color(0.10f, 0.12f, 0.16f, 0.95f));

            var prev = _bigTitle.normal.textColor;
            _bigTitle.normal.textColor = gm.PlayerWon ? new Color(1f, 0.78f, 0.18f) : new Color(0.95f, 0.26f, 0.22f);
            GUI.Label(new Rect(card.x, card.y + 18f, w, 50f), gm.PlayerWon ? "VITÓRIA! #1" : "ELIMINADO", _bigTitle);
            _bigTitle.normal.textColor = prev;

            GUI.Label(new Rect(card.x, card.y + 82f, w, 26f),
                "Abates: " + gm.PlayerKills + "   |   Posição: #" + (gm.PlayerWon ? 1 : gm.AliveCount + 1) + " / " + gm.TotalCombatants, _centerBold);
            GUI.Label(new Rect(card.x, card.y + 112f, w, 24f),
                "Tempo sobrevivido: " + Mathf.FloorToInt(gm.MatchElapsed) + "s", _centerBold);

            if (GUI.Button(new Rect(card.x + 120f, card.y + 158f, 200f, 40f), "Jogar Novamente (R)"))
            {
                gm.RestartOfflineMatch();
            }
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
