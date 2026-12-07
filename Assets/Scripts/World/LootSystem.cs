using System.Collections.Generic;
using UnityEngine;

namespace OfflineBR
{
    public enum LootKind
    {
        Weapon = 0,
        Ammo = 1,
        Medkit = 2,
        ArmorVest = 3,
        CoverWall = 4,
        Helmet = 5
    }

    public class LootPickup : MonoBehaviour
    {
        public LootKind Kind;
        public WeaponArchetype WeaponType;
        public int Amount;
        public string Label;

        private float _baseY;

        private void Start()
        {
            _baseY = transform.position.y;
        }

        private void Update()
        {
            transform.Rotate(0f, 65f * Time.deltaTime, 0f);
            var p = transform.position;
            p.y = _baseY + Mathf.Sin(Time.time * 2.5f) * 0.08f;
            transform.position = p;
        }
    }

    public class LootSystem : MonoBehaviour
    {
        public readonly List<LootPickup> ActivePickups = new List<LootPickup>();

        public void SpawnInitialMapLoot(ProceduralIslandMap map)
        {
            ActivePickups.Clear();
            var rng = new System.Random(1337);

            // In Training Island mode, spawn all 8 weapons right in front of the player!
            if (PlayerProfile.SelectedMatchMode == MatchMode.TrainingIsland)
            {
                for (int w = 0; w < WeaponDatabase.AllWeapons.Length; w++)
                {
                    Vector3 wp = new Vector3(-7f + w * 2.0f, 0.38f, -20f);
                    SpawnPickup(wp, LootKind.Weapon, WeaponDatabase.AllWeapons[w], 1);
                }
            }

            for (int i = 0; i < map.LootPoints.Count; i++)
            {
                Vector3 pos = map.LootPoints[i];
                int roll = rng.Next(100);
                if (roll < 44)
                {
                    WeaponArchetype wt = WeaponDatabase.AllWeapons[rng.Next(WeaponDatabase.AllWeapons.Length)];
                    SpawnPickup(pos, LootKind.Weapon, wt, 1);
                }
                else if (roll < 64)
                {
                    SpawnPickup(pos, LootKind.Ammo, WeaponArchetype.AKVortex, 50);
                }
                else if (roll < 78)
                {
                    SpawnPickup(pos, LootKind.Medkit, WeaponArchetype.DesertEagleX, 1);
                }
                else if (roll < 88)
                {
                    SpawnPickup(pos, LootKind.ArmorVest, WeaponArchetype.DesertEagleX, 55);
                }
                else if (roll < 94)
                {
                    SpawnPickup(pos, LootKind.Helmet, WeaponArchetype.DesertEagleX, 1);
                }
                else
                {
                    SpawnPickup(pos, LootKind.CoverWall, WeaponArchetype.DesertEagleX, 2);
                }
            }
        }

        public void SpawnAirdropRewards(Vector3 pos)
        {
            Vector3 p = new Vector3(pos.x, 0.42f, pos.z);
            SpawnPickup(p + new Vector3(1.6f, 0f, 0f), LootKind.Weapon, WeaponArchetype.AWMApex, 1);
            SpawnPickup(p + new Vector3(-1.6f, 0f, 0f), LootKind.ArmorVest, WeaponArchetype.DesertEagleX, 100);
            SpawnPickup(p + new Vector3(0f, 0f, 1.6f), LootKind.Helmet, WeaponArchetype.DesertEagleX, 2);
            SpawnPickup(p + new Vector3(0f, 0f, -1.6f), LootKind.CoverWall, WeaponArchetype.DesertEagleX, 3);
        }

        public void SpawnDeathLootBox(Vector3 pos)
        {
            Vector3 p = new Vector3(pos.x, 0.35f, pos.z);
            SpawnPickup(p + new Vector3(0.45f, 0f, 0f), LootKind.Ammo, WeaponArchetype.AKVortex, 45);
            SpawnPickup(p + new Vector3(-0.45f, 0f, 0.25f), LootKind.Medkit, WeaponArchetype.DesertEagleX, 1);
            SpawnPickup(p + new Vector3(0f, 0f, -0.45f), LootKind.CoverWall, WeaponArchetype.DesertEagleX, 1);
        }

        public LootPickup SpawnPickup(Vector3 pos, LootKind kind, WeaponArchetype weaponType, int amount)
        {
            var go = GameObject.CreatePrimitive(kind == LootKind.Medkit ? PrimitiveType.Cube : PrimitiveType.Cylinder);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(pos.x, Mathf.Max(0.32f, pos.y), pos.z);

            Color c;
            string label;
            if (kind == LootKind.Weapon)
            {
                c = ProceduralAssets.GetWeaponAccentColor(weaponType);
                label = WeaponDatabase.Create(weaponType).Name;
                go.transform.localScale = new Vector3(0.58f, 0.16f, 0.58f);
            }
            else if (kind == LootKind.Medkit)
            {
                c = new Color(0.18f, 0.85f, 0.35f);
                label = "Kit Médico (+75 HP)";
                go.transform.localScale = new Vector3(0.42f, 0.26f, 0.34f);
            }
            else if (kind == LootKind.ArmorVest)
            {
                c = new Color(0.20f, 0.60f, 0.95f);
                label = "Colete Tático (+" + amount + ")";
                go.transform.localScale = new Vector3(0.46f, 0.22f, 0.46f);
            }
            else if (kind == LootKind.Helmet)
            {
                c = new Color(0.65f, 0.72f, 0.82f);
                label = "Capacete Tático";
                go.transform.localScale = new Vector3(0.44f, 0.24f, 0.44f);
            }
            else if (kind == LootKind.CoverWall)
            {
                c = new Color(0.15f, 0.85f, 0.90f);
                label = "Parede de Gel x" + amount;
                go.transform.localScale = new Vector3(0.44f, 0.20f, 0.44f);
            }
            else
            {
                c = new Color(0.95f, 0.78f, 0.20f);
                label = "Munição +" + amount;
                go.transform.localScale = new Vector3(0.36f, 0.20f, 0.36f);
            }

            go.name = "Loot_" + label;
            go.GetComponent<Renderer>().sharedMaterial = ProceduralAssets.GetMaterial("loot_v2_" + kind + "_" + weaponType, c, c * 1.15f);

            var pickup = go.AddComponent<LootPickup>();
            pickup.Kind = kind;
            pickup.WeaponType = weaponType;
            pickup.Amount = amount;
            pickup.Label = label;
            ActivePickups.Add(pickup);
            return pickup;
        }

        public LootPickup FindNearestPickup(Vector3 pos, float maxDistance)
        {
            LootPickup best = null;
            float bestSq = maxDistance * maxDistance;
            for (int i = ActivePickups.Count - 1; i >= 0; i--)
            {
                var p = ActivePickups[i];
                if (p == null) { ActivePickups.RemoveAt(i); continue; }
                float sq = (p.transform.position - pos).sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = p;
                }
            }
            return best;
        }

        public void ConsumePickup(LootPickup pickup)
        {
            if (pickup == null) return;
            ActivePickups.Remove(pickup);
            Destroy(pickup.gameObject);
        }
    }
}
