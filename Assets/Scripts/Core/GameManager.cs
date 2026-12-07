using System;
using System.Collections.Generic;
using UnityEngine;

namespace OfflineBR
{
    public interface ICombatant
    {
        string DisplayName { get; }
        bool IsPlayer { get; }
        bool IsAlive { get; }
        Vector3 Position { get; }
        Vector3 AimTargetPosition { get; }
        void ApplyDamage(float amount, bool isHeadshot, ICombatant attacker, Vector3 hitPoint);
    }

    public class KillFeedEntry
    {
        public string Text;
        public float ExpireTime;
        public bool IsHeadshot;
        public bool InvolvesPlayer;
    }

    public class FloatingDamage
    {
        public Vector3 WorldPos;
        public int Amount;
        public bool IsHeadshot;
        public float ExpireTime;
    }

    public class GunfireBlip
    {
        public Vector3 WorldPos;
        public float ExpireTime;
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public int TotalBots = 29;
        public bool MatchEnded { get; private set; }
        public bool PlayerWon { get; private set; }
        public int PlayerKills { get; private set; }
        public int AliveCount { get; private set; }
        public int TotalCombatants { get; private set; }
        public float MatchElapsed { get; private set; }

        public ThirdPersonController Player { get; private set; }
        public ProceduralIslandMap Map { get; private set; }
        public SafeZoneController SafeZone { get; private set; }
        public LootSystem Loot { get; private set; }
        public BattleRoyaleHUD Hud { get; private set; }

        public readonly List<ICombatant> Combatants = new List<ICombatant>();
        public readonly List<KillFeedEntry> KillFeed = new List<KillFeedEntry>();
        public readonly List<FloatingDamage> DamagePopups = new List<FloatingDamage>();
        public readonly List<GunfireBlip> GunfireBlips = new List<GunfireBlip>();

        private float _hitmarkerTimer;
        private bool _hitmarkerHeadshot;

        public bool HitmarkerActive { get { return _hitmarkerTimer > 0f; } }
        public bool HitmarkerIsHeadshot { get { return _hitmarkerHeadshot; } }

        private void Awake()
        {
            Instance = this;
        }

        public void InitializeMatch()
        {
            MatchEnded = false;
            PlayerWon = false;
            PlayerKills = 0;
            MatchElapsed = 0f;
            Combatants.Clear();
            KillFeed.Clear();
            DamagePopups.Clear();
            GunfireBlips.Clear();

            // 1. Lighting & Sky
            SetupAtmosphere();

            // 2. Build 100% Procedural Tactical Island Map
            var mapGo = new GameObject("ProceduralIslandMap");
            Map = mapGo.AddComponent<ProceduralIslandMap>();
            Map.BuildIsland(2026);

            // 3. Loot System
            var lootGo = new GameObject("LootSystem");
            Loot = lootGo.AddComponent<LootSystem>();
            Loot.SpawnInitialMapLoot(Map);

            // 4. Safe Zone Controller
            var zoneGo = new GameObject("SafeZoneController");
            SafeZone = zoneGo.AddComponent<SafeZoneController>();
            SafeZone.Initialize(Map.MapHalfSize * 1.15f);

            // 5. Spawn Player
            Vector3 playerSpawn = Map.GetSafeSpawnPoint(0);
            var playerGo = new GameObject("Player");
            playerGo.transform.position = playerSpawn;
            Player = playerGo.AddComponent<ThirdPersonController>();
            Combatants.Add(Player);

            // 6. Camera
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 650f;
            var tpsCam = cam.gameObject.GetComponent<ThirdPersonCamera>();
            if (tpsCam == null) tpsCam = cam.gameObject.AddComponent<ThirdPersonCamera>();
            tpsCam.SetTarget(Player);
            Player.SetCamera(tpsCam);

            // 7. Spawn Offline Bots
            var botRoot = new GameObject("OfflineBots");
            for (int i = 0; i < TotalBots; i++)
            {
                Vector3 pos = Map.GetSafeSpawnPoint(i + 1);
                var botGo = new GameObject("Bot_" + (i + 1));
                botGo.transform.SetParent(botRoot.transform, false);
                botGo.transform.position = pos;
                var bot = botGo.AddComponent<OfflineBotAI>();
                bot.Initialize("Bot_" + (i + 1).ToString("00"), i);
                Combatants.Add(bot);
            }

            TotalCombatants = Combatants.Count;
            AliveCount = TotalCombatants;

            // 8. HUD & Mobile Touch Controls
            var hudGo = new GameObject("BattleRoyaleHUD");
            Hud = hudGo.AddComponent<BattleRoyaleHUD>();
            hudGo.AddComponent<MobileTouchInput>();

            if (!Application.isMobilePlatform)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void SetupAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.68f, 0.82f, 0.94f);
            RenderSettings.fogStartDistance = 135f;
            RenderSettings.fogEndDistance = 380f;
            RenderSettings.ambientLight = new Color(0.52f, 0.56f, 0.62f);

            Light sun = FindObjectOfType<Light>();
            if (sun == null)
            {
                var sunGo = new GameObject("SunDirectionalLight");
                sun = sunGo.AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.color = new Color(1.0f, 0.96f, 0.88f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        }

        private void Update()
        {
            if (!MatchEnded)
                MatchElapsed += Time.deltaTime;

            if (_hitmarkerTimer > 0f)
                _hitmarkerTimer -= Time.deltaTime;

            float now = Time.time;
            for (int i = KillFeed.Count - 1; i >= 0; i--)
                if (now >= KillFeed[i].ExpireTime) KillFeed.RemoveAt(i);
            for (int i = DamagePopups.Count - 1; i >= 0; i--)
                if (now >= DamagePopups[i].ExpireTime) DamagePopups.RemoveAt(i);
            for (int i = GunfireBlips.Count - 1; i >= 0; i--)
                if (now >= GunfireBlips[i].ExpireTime) GunfireBlips.RemoveAt(i);

            // Unlock cursor with Esc/Tab; click back in to lock
            if (Input.GetKeyDown(KeyCode.Escape) && !MatchEnded)
            {
                bool locked = Cursor.lockState == CursorLockMode.Locked;
                Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = locked;
            }

            if (MatchEnded && Input.GetKeyDown(KeyCode.R))
            {
                RestartOfflineMatch();
            }
        }

        public void RegisterGunfire(Vector3 pos, bool isPlayer)
        {
            if (!isPlayer)
            {
                GunfireBlips.Add(new GunfireBlip { WorldPos = pos, ExpireTime = Time.time + 2.5f });
            }
        }

        public void RegisterPlayerHit(Vector3 worldPos, int damage, bool isHeadshot)
        {
            _hitmarkerTimer = 0.22f;
            _hitmarkerHeadshot = isHeadshot;

            DamagePopups.Add(new FloatingDamage
            {
                WorldPos = worldPos + Vector3.up * 0.25f,
                Amount = damage,
                IsHeadshot = isHeadshot,
                ExpireTime = Time.time + 0.85f
            });

            if (Player != null)
            {
                Player.PlaySfx(isHeadshot ? "headshot" : "hit", isHeadshot ? 0.85f : 0.65f);
            }
        }

        public void OnCombatantEliminated(ICombatant victim, ICombatant killer, bool isHeadshot)
        {
            int alive = 0;
            for (int i = 0; i < Combatants.Count; i++)
                if (Combatants[i] != null && Combatants[i].IsAlive) alive++;
            AliveCount = alive;

            if (killer != null && killer.IsPlayer && !victim.IsPlayer)
                PlayerKills++;

            string killerName = killer != null ? killer.DisplayName : "Zona Segura";
            string suffix = isHeadshot ? " [HEADSHOT]" : "";
            KillFeed.Add(new KillFeedEntry
            {
                Text = killerName + " eliminou " + victim.DisplayName + suffix,
                ExpireTime = Time.time + 5.5f,
                IsHeadshot = isHeadshot,
                InvolvesPlayer = (killer != null && killer.IsPlayer) || victim.IsPlayer
            });
            if (KillFeed.Count > 5) KillFeed.RemoveAt(0);

            if (Loot != null && !victim.IsPlayer)
                Loot.SpawnDeathLootBox(victim.Position);

            if (victim.IsPlayer)
            {
                MatchEnded = true;
                PlayerWon = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (AliveCount <= 1 && Player != null && Player.IsAlive)
            {
                MatchEnded = true;
                PlayerWon = true;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        public void RestartOfflineMatch()
        {
            // Cleanly destroy dynamic objects and re-initialize
            var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var go in roots)
            {
                if (go == gameObject || go.GetComponent<AutoSceneBootstrap>() != null) continue;
                if (go.GetComponent<Camera>() != null) continue;
                Destroy(go);
            }
            StartCoroutine(ReinitNextFrame());
        }

        private System.Collections.IEnumerator ReinitNextFrame()
        {
            yield return null;
            InitializeMatch();
        }
    }
}
