using System.Collections.Generic;
using UnityEngine;

namespace OfflineBR
{
    public class MapZoneInfo
    {
        public string Name;
        public Vector3 Center;
    }

    public class ExplosiveBarrel : MonoBehaviour
    {
        public float Health = 60f;
        private bool _exploded;

        public void TakeDamage(float dmg, ICombatant attacker)
        {
            if (_exploded) return;
            Health -= dmg;
            if (Health <= 0f)
            {
                _exploded = true;
                ProceduralAssets.SpawnExplosionVfx(transform.position);
                if (GameManager.Instance != null)
                {
                    if (GameManager.Instance.Player != null)
                        GameManager.Instance.Player.PlaySfx("explosion", 0.85f);

                    var list = GameManager.Instance.Combatants;
                    for (int i = 0; i < list.Count; i++)
                    {
                        var c = list[i];
                        if (c == null || !c.IsAlive) continue;
                        float d = Vector3.Distance(transform.position, c.Position);
                        if (d < 9.5f)
                        {
                            float blast = Mathf.Lerp(155f, 35f, d / 9.5f);
                            c.ApplyDamage(blast, false, attacker, c.Position);
                        }
                    }
                }
                Destroy(gameObject);
            }
        }
    }

    public class AirdropCrate : MonoBehaviour
    {
        private bool _landed;
        private GameObject _parachute;
        private GameObject _smokeBeacon;

        public void Init(GameObject parachute, GameObject smokeBeacon)
        {
            _parachute = parachute;
            _smokeBeacon = smokeBeacon;
        }

        private void Update()
        {
            if (!_landed)
            {
                transform.position += Vector3.down * (9.5f * Time.deltaTime);
                if (transform.position.y <= 0.8f)
                {
                    var p = transform.position;
                    p.y = 0.8f;
                    transform.position = p;
                    _landed = true;
                    if (_parachute != null) Destroy(_parachute);
                    if (GameManager.Instance != null && GameManager.Instance.Loot != null)
                        GameManager.Instance.Loot.SpawnAirdropRewards(transform.position);
                }
            }
            else if (_smokeBeacon != null)
            {
                _smokeBeacon.transform.Rotate(0f, 30f * Time.deltaTime, 0f);
            }
        }
    }

    /// <summary>
    /// Stylized 400m x 400m Battle Royale Island with sky dome, clouds, roads, gabled houses,
    /// containers, watchtowers, trees, boulders, explosive red fuel barrels, and sky Airdrops.
    /// </summary>
    public class ProceduralIslandMap : MonoBehaviour
    {
        public float MapHalfSize = 180f;
        public readonly List<Vector3> LootPoints = new List<Vector3>();
        public readonly List<Vector3> CoverPoints = new List<Vector3>();
        public readonly List<MapZoneInfo> NamedZones = new List<MapZoneInfo>();
        public readonly List<Bounds> BuildingFootprints = new List<Bounds>();
        public readonly List<Vector3> ActiveAirdrops = new List<Vector3>();

        private float _airdropTimer = 32f;

        public void BuildIsland(int seed)
        {
            var rng = new System.Random(seed);
            LootPoints.Clear();
            CoverPoints.Clear();
            NamedZones.Clear();
            BuildingFootprints.Clear();
            ActiveAirdrops.Clear();

            Material grassMat = ProceduralAssets.GetMaterial("map_grass_v2", new Color(0.32f, 0.56f, 0.24f), new Color(0.24f, 0.45f, 0.18f));
            Material sandMat = ProceduralAssets.GetMaterial("map_sand_v2", new Color(0.84f, 0.76f, 0.54f), new Color(0.74f, 0.66f, 0.46f));
            Material waterMat = ProceduralAssets.GetMaterial("map_water_v2", new Color(0.08f, 0.52f, 0.78f, 0.88f), new Color(0.14f, 0.62f, 0.86f, 0.88f), 0f, 0f, true);
            Material roadMat = ProceduralAssets.GetMaterial("map_road_v2", new Color(0.26f, 0.27f, 0.30f), new Color(0.20f, 0.21f, 0.24f));
            Material roadLineMat = ProceduralAssets.GetMaterial("map_road_line", new Color(0.95f, 0.84f, 0.28f), new Color(0.90f, 0.78f, 0.22f));
            Material cloudMat = ProceduralAssets.GetMaterial("map_cloud", new Color(0.98f, 0.99f, 1f, 0.82f), new Color(0.92f, 0.95f, 1f, 0.82f), 0f, 0f, true);

            // 1. Ground, Beach, Ocean & Procedural Clouds
            CreateBox("IslandGround", new Vector3(0f, -1f, 0f), new Vector3(MapHalfSize * 2f, 2f, MapHalfSize * 2f), grassMat, true);
            CreateBox("BeachBorder", new Vector3(0f, -1.25f, 0f), new Vector3(MapHalfSize * 2.18f, 2f, MapHalfSize * 2.18f), sandMat, true);

            var ocean = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ocean.name = "OceanPlane";
            Destroy(ocean.GetComponent<Collider>());
            ocean.transform.SetParent(transform, false);
            ocean.transform.position = new Vector3(0f, -0.42f, 0f);
            ocean.transform.localScale = new Vector3(98f, 1f, 98f);
            ocean.GetComponent<Renderer>().sharedMaterial = waterMat;

            for (int c = 0; c < 18; c++)
            {
                Vector3 cp = new Vector3((float)(rng.NextDouble() * 440 - 220), 62f + (float)rng.NextDouble() * 26f, (float)(rng.NextDouble() * 440 - 220));
                CreateBox("Cloud_" + c, cp, new Vector3(24f + (float)rng.NextDouble() * 24f, 4.5f, 14f + (float)rng.NextDouble() * 14f), cloudMat, false);
            }

            // 2. Roads with yellow center stripes
            CreateBox("Road_NS", new Vector3(0f, 0.02f, 0f), new Vector3(9.5f, 0.06f, MapHalfSize * 1.92f), roadMat, false);
            CreateBox("Road_EW", new Vector3(0f, 0.025f, 0f), new Vector3(MapHalfSize * 1.92f, 0.06f, 9.5f), roadMat, false);
            CreateBox("RoadStripe_NS", new Vector3(0f, 0.055f, 0f), new Vector3(0.32f, 0.02f, MapHalfSize * 1.88f), roadLineMat, false);
            CreateBox("RoadStripe_EW", new Vector3(0f, 0.058f, 0f), new Vector3(MapHalfSize * 1.88f, 0.02f, 0.32f), roadLineMat, false);

            // 3. Five Named Tactical Zones
            NamedZones.Add(new MapZoneInfo { Name = "BASE CENTRAL", Center = new Vector3(0f, 0f, 0f) });
            NamedZones.Add(new MapZoneInfo { Name = "VILA NORTE", Center = new Vector3(-75f, 0f, 80f) });
            NamedZones.Add(new MapZoneInfo { Name = "PORTO SUL", Center = new Vector3(78f, 0f, -82f) });
            NamedZones.Add(new MapZoneInfo { Name = "TORRE LESTE", Center = new Vector3(88f, 0f, 72f) });
            NamedZones.Add(new MapZoneInfo { Name = "ACAMPAMENTO OESTE", Center = new Vector3(-86f, 0f, -70f) });

            BuildCompound(new Vector3(0f, 0f, 0f), 4, rng);
            BuildCompound(new Vector3(-75f, 0f, 80f), 5, rng);
            BuildCompound(new Vector3(78f, 0f, -82f), 4, rng);
            BuildCompound(new Vector3(88f, 0f, 72f), 3, rng);
            BuildCompound(new Vector3(-86f, 0f, -70f), 4, rng);

            BuildContainerYard(new Vector3(68f, 0f, -66f), rng);
            BuildContainerYard(new Vector3(-24f, 0f, 26f), rng);

            BuildWatchtower(new Vector3(90f, 0f, 74f));
            BuildWatchtower(new Vector3(-92f, 0f, -68f));
            BuildWatchtower(new Vector3(22f, 0f, -22f));

            // 4. Trees, Boulders, Crates & Explosive Fuel Barrels
            Material trunkMat = ProceduralAssets.GetMaterial("tree_trunk_v2", new Color(0.38f, 0.25f, 0.14f), new Color(0.28f, 0.18f, 0.10f));
            Material leafMat = ProceduralAssets.GetMaterial("tree_leaf_v2", new Color(0.16f, 0.44f, 0.15f), new Color(0.24f, 0.54f, 0.20f));
            Material rockMat = ProceduralAssets.GetMaterial("map_rock_v2", new Color(0.48f, 0.49f, 0.52f), new Color(0.36f, 0.38f, 0.40f));
            Material crateMat = ProceduralAssets.GetMaterial("map_crate_v2", new Color(0.60f, 0.43f, 0.22f), new Color(0.48f, 0.34f, 0.16f));
            Material barrelMat = ProceduralAssets.GetMaterial("exp_barrel", new Color(0.86f, 0.16f, 0.14f), new Color(0.68f, 0.10f, 0.10f));

            for (int i = 0; i < 95; i++)
            {
                Vector3 p = RandomOpenPoint(rng, MapHalfSize - 16f);
                if (IsInsideRoadOrBuilding(p, 5f)) continue;
                BuildTree(p, trunkMat, leafMat, 0.85f + (float)rng.NextDouble() * 0.55f);
                CoverPoints.Add(p);
            }

            for (int i = 0; i < 55; i++)
            {
                Vector3 p = RandomOpenPoint(rng, MapHalfSize - 14f);
                if (IsInsideRoadOrBuilding(p, 4f)) continue;
                float s = 1.6f + (float)rng.NextDouble() * 2.4f;
                CreateBox("Boulder_" + i, new Vector3(p.x, s * 0.38f, p.z), new Vector3(s * 1.25f, s * 0.85f, s), rockMat, true, (float)rng.NextDouble() * 180f);
                CoverPoints.Add(p);
            }

            for (int i = 0; i < 36; i++)
            {
                Vector3 p = RandomOpenPoint(rng, MapHalfSize - 20f);
                if (IsInsideRoadOrBuilding(p, 3.5f)) continue;
                CreateBox("CrateCover_" + i, new Vector3(p.x, 0.75f, p.z), new Vector3(2.2f, 1.5f, 1.4f), crateMat, true, (float)rng.NextDouble() * 180f);
                CoverPoints.Add(p);
                LootPoints.Add(new Vector3(p.x + 1.8f, 0.32f, p.z));
            }

            // Scatter 22 explosive red fuel barrels near compounds & roads!
            for (int i = 0; i < 22; i++)
            {
                Vector3 p = RandomOpenPoint(rng, MapHalfSize - 24f);
                if (IsInsideRoadOrBuilding(p, 2.2f)) continue;
                var barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                barrel.name = "ExplosiveBarrel_" + i;
                barrel.transform.SetParent(transform, false);
                barrel.transform.position = new Vector3(p.x, 0.65f, p.z);
                barrel.transform.localScale = new Vector3(0.75f, 0.65f, 0.75f);
                barrel.GetComponent<Renderer>().sharedMaterial = barrelMat;
                barrel.AddComponent<ExplosiveBarrel>();
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.MatchEnded) return;
            if (PlayerProfile.SelectedMatchMode != MatchMode.BattleRoyale) return;

            _airdropTimer -= Time.deltaTime;
            if (_airdropTimer <= 0f && ActiveAirdrops.Count < 4)
            {
                _airdropTimer = 42f;
                SpawnAirdrop();
            }
        }

        private void SpawnAirdrop()
        {
            Vector3 center = GameManager.Instance.SafeZone != null ? GameManager.Instance.SafeZone.NextCenter : Vector3.zero;
            float rad = GameManager.Instance.SafeZone != null ? Mathf.Max(14f, GameManager.Instance.SafeZone.NextRadius * 0.65f) : 55f;
            Vector2 rnd = Random.insideUnitCircle * rad;
            Vector3 dropXZ = new Vector3(center.x + rnd.x, 0f, center.z + rnd.y);

            var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "AirdropSupplyCrate";
            crate.transform.SetParent(transform, false);
            crate.transform.position = new Vector3(dropXZ.x, 70f, dropXZ.z);
            crate.transform.localScale = new Vector3(1.8f, 1.5f, 1.8f);
            crate.GetComponent<Renderer>().sharedMaterial = ProceduralAssets.GetMaterial("airdrop_box", new Color(0.88f, 0.65f, 0.14f), new Color(0.76f, 0.22f, 0.16f));

            var chute = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(chute.GetComponent<Collider>());
            chute.transform.SetParent(crate.transform, false);
            chute.transform.localPosition = new Vector3(0f, 2.8f, 0f);
            chute.transform.localScale = new Vector3(2.8f, 1.4f, 2.8f);
            chute.GetComponent<Renderer>().sharedMaterial = ProceduralAssets.GetMaterial("airdrop_chute", new Color(0.96f, 0.96f, 0.98f), new Color(0.85f, 0.20f, 0.18f));

            var beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(beacon.GetComponent<Collider>());
            beacon.transform.SetParent(crate.transform, false);
            beacon.transform.localPosition = new Vector3(0f, 14f, 0f);
            beacon.transform.localScale = new Vector3(0.18f, 14f, 0.18f);
            beacon.GetComponent<Renderer>().sharedMaterial = ProceduralAssets.GetMaterial("airdrop_smoke", new Color(1f, 0.82f, 0.16f, 0.35f), new Color(1f, 0.32f, 0.14f, 0.35f), 0f, 0f, true);

            var comp = crate.AddComponent<AirdropCrate>();
            comp.Init(chute, beacon);
            ActiveAirdrops.Add(dropXZ);
        }

        private void BuildCompound(Vector3 center, int houseCount, System.Random rng)
        {
            Material wallMat = ProceduralAssets.GetMaterial("bldg_wall_v2", new Color(0.82f, 0.79f, 0.72f), new Color(0.74f, 0.70f, 0.64f));
            Material roofMat = ProceduralAssets.GetMaterial("bldg_roof_v2", new Color(0.58f, 0.24f, 0.16f), new Color(0.46f, 0.18f, 0.12f));
            Material floorMat = ProceduralAssets.GetMaterial("bldg_floor_v2", new Color(0.44f, 0.44f, 0.46f), new Color(0.36f, 0.36f, 0.38f));

            for (int i = 0; i < houseCount; i++)
            {
                float angle = (i / (float)houseCount) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.4f;
                float dist = 16f + (float)rng.NextDouble() * 18f;
                Vector3 pos = center + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                if (Mathf.Abs(pos.x) < 12f || Mathf.Abs(pos.z) < 12f) continue;

                float w = 9f + (float)rng.NextDouble() * 4f;
                float d = 8f + (float)rng.NextDouble() * 4f;
                float h = 3.8f;

                var bRoot = new GameObject("House_" + pos.x.ToString("0") + "_" + pos.z.ToString("0"));
                bRoot.transform.SetParent(transform, false);
                bRoot.transform.position = pos;

                CreateBoxIn(bRoot.transform, "Floor", new Vector3(0, 0.08f, 0), new Vector3(w, 0.16f, d), floorMat, true);
                CreateBoxIn(bRoot.transform, "RoofBase", new Vector3(0, h + 0.15f, 0), new Vector3(w + 0.7f, 0.32f, d + 0.7f), roofMat, true);
                CreateBoxIn(bRoot.transform, "RoofPeak", new Vector3(0, h + 0.65f, 0), new Vector3(w * 0.68f, 0.7f, d * 0.68f), roofMat, false);

                CreateBoxIn(bRoot.transform, "WallNorth", new Vector3(0, h * 0.5f, d * 0.5f), new Vector3(w, h, 0.35f), wallMat, true);
                CreateBoxIn(bRoot.transform, "WallWest", new Vector3(-w * 0.5f, h * 0.5f, 0), new Vector3(0.35f, h, d), wallMat, true);
                CreateBoxIn(bRoot.transform, "WallEast", new Vector3(w * 0.5f, h * 0.5f, 0), new Vector3(0.35f, h, d), wallMat, true);

                float doorW = 2.6f;
                float segW = (w - doorW) * 0.5f;
                CreateBoxIn(bRoot.transform, "WallSouthL", new Vector3(-(doorW + segW) * 0.5f, h * 0.5f, -d * 0.5f), new Vector3(segW, h, 0.35f), wallMat, true);
                CreateBoxIn(bRoot.transform, "WallSouthR", new Vector3((doorW + segW) * 0.5f, h * 0.5f, -d * 0.5f), new Vector3(segW, h, 0.35f), wallMat, true);

                BuildingFootprints.Add(new Bounds(pos, new Vector3(w + 3f, 6f, d + 3f)));
                LootPoints.Add(pos + new Vector3(-1.5f, 0.35f, 0.5f));
                LootPoints.Add(pos + new Vector3(1.8f, 0.35f, -0.5f));
                CoverPoints.Add(pos + new Vector3(0f, 0f, -d * 0.5f - 2.5f));
            }
        }

        private void BuildContainerYard(Vector3 center, System.Random rng)
        {
            Color[] colors = { new Color(0.76f, 0.22f, 0.18f), new Color(0.18f, 0.44f, 0.72f), new Color(0.22f, 0.58f, 0.32f), new Color(0.84f, 0.62f, 0.16f) };
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = center + new Vector3((i % 3) * 8.5f - 8.5f, 1.4f, (i / 3) * 7.5f - 3.5f);
                Material mat = ProceduralAssets.GetMaterial("cont_v2_" + (i % colors.Length), colors[i % colors.Length], colors[i % colors.Length] * 0.8f);
                CreateBox("Container_" + i, p, new Vector3(6.2f, 2.8f, 2.6f), mat, true, (i % 2 == 0) ? 0f : 90f);
                BuildingFootprints.Add(new Bounds(new Vector3(p.x, 0f, p.z), new Vector3(7f, 4f, 4f)));
                LootPoints.Add(new Vector3(p.x, 0.35f, p.z + 2.3f));
                CoverPoints.Add(new Vector3(p.x, 0f, p.z - 2.4f));
            }
        }

        private void BuildWatchtower(Vector3 pos)
        {
            Material metal = ProceduralAssets.GetMaterial("tower_metal_v2", new Color(0.36f, 0.38f, 0.42f), new Color(0.28f, 0.30f, 0.34f));
            Material wood = ProceduralAssets.GetMaterial("tower_wood_v2", new Color(0.50f, 0.35f, 0.19f), new Color(0.40f, 0.28f, 0.14f));

            var root = new GameObject("Watchtower");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;

            float h = 4.2f;
            float s = 2.2f;
            CreateBoxIn(root.transform, "Leg1", new Vector3(-s, h * 0.5f, -s), new Vector3(0.3f, h, 0.3f), metal, true);
            CreateBoxIn(root.transform, "Leg2", new Vector3(s, h * 0.5f, -s), new Vector3(0.3f, h, 0.3f), metal, true);
            CreateBoxIn(root.transform, "Leg3", new Vector3(-s, h * 0.5f, s), new Vector3(0.3f, h, 0.3f), metal, true);
            CreateBoxIn(root.transform, "Leg4", new Vector3(s, h * 0.5f, s), new Vector3(0.3f, h, 0.3f), metal, true);
            CreateBoxIn(root.transform, "Deck", new Vector3(0, h, 0), new Vector3(5.2f, 0.25f, 5.2f), wood, true);
            CreateBoxIn(root.transform, "Roof", new Vector3(0, h + 2.8f, 0), new Vector3(5.6f, 0.25f, 5.6f), metal, true);

            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = "TowerRamp";
            ramp.transform.SetParent(root.transform, false);
            ramp.transform.localPosition = new Vector3(0f, h * 0.5f, -s - 3.6f);
            ramp.transform.localScale = new Vector3(1.8f, 0.22f, 8.6f);
            ramp.transform.localEulerAngles = new Vector3(29f, 0f, 0f);
            ramp.GetComponent<Renderer>().sharedMaterial = wood;

            BuildingFootprints.Add(new Bounds(pos, new Vector3(8f, 8f, 12f)));
            LootPoints.Add(pos + new Vector3(0f, h + 0.35f, 0f));
        }

        private void BuildTree(Vector3 pos, Material trunkMat, Material leafMat, float scale)
        {
            var root = new GameObject("Tree");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(root.transform, false);
            trunk.transform.localPosition = new Vector3(0, 2.0f * scale, 0);
            trunk.transform.localScale = new Vector3(0.55f * scale, 2.0f * scale, 0.55f * scale);
            trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

            var crown1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(crown1.GetComponent<Collider>());
            crown1.transform.SetParent(root.transform, false);
            crown1.transform.localPosition = new Vector3(0, 4.4f * scale, 0);
            crown1.transform.localScale = new Vector3(3.6f * scale, 2.8f * scale, 3.6f * scale);
            crown1.GetComponent<Renderer>().sharedMaterial = leafMat;

            var crown2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(crown2.GetComponent<Collider>());
            crown2.transform.SetParent(root.transform, false);
            crown2.transform.localPosition = new Vector3(0.4f * scale, 5.6f * scale, 0.2f * scale);
            crown2.transform.localScale = new Vector3(2.4f * scale, 2.1f * scale, 2.4f * scale);
            crown2.GetComponent<Renderer>().sharedMaterial = leafMat;
        }

        private void CreateBox(string name, Vector3 pos, Vector3 scale, Material mat, bool collider, float rotY = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (Mathf.Abs(rotY) > 0.01f) go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private void CreateBoxIn(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private Vector3 RandomOpenPoint(System.Random rng, float limit)
        {
            float x = (float)(rng.NextDouble() * 2.0 - 1.0) * limit;
            float z = (float)(rng.NextDouble() * 2.0 - 1.0) * limit;
            return new Vector3(x, 0f, z);
        }

        private bool IsInsideRoadOrBuilding(Vector3 p, float margin)
        {
            if (Mathf.Abs(p.x) < 6.5f + margin || Mathf.Abs(p.z) < 6.5f + margin) return true;
            for (int i = 0; i < BuildingFootprints.Count; i++)
            {
                Bounds b = BuildingFootprints[i];
                b.Expand(margin * 2f);
                if (b.Contains(new Vector3(p.x, b.center.y, p.z))) return true;
            }
            return false;
        }

        public Vector3 GetSafeSpawnPoint(int index)
        {
            if (index == 0)
                return new Vector3(0f, 1.0f, -26f);

            float angle = index * 2.399963f;
            float radius = PlayerProfile.SelectedMatchMode == MatchMode.TrainingIsland
                ? (22f + (index % 5) * 10f)
                : Mathf.Min(MapHalfSize - 22f, 34f + (index % 7) * 18f);

            Vector3 candidate = new Vector3(Mathf.Cos(angle) * radius, 0.5f, Mathf.Sin(angle) * radius);
            if (IsInsideRoadOrBuilding(candidate, 1.5f))
                candidate += new Vector3(8f, 0f, 8f);
            return candidate;
        }
    }
}
