using System.Collections.Generic;
using UnityEngine;

namespace OfflineBR
{
    public class MapZoneInfo
    {
        public string Name;
        public Vector3 Center;
    }

    /// <summary>
    /// Generates a complete 400m x 400m Battle Royale island with buildings, watchtowers,
    /// roads, cover barricades, shipping containers, trees, and rocks using 100% copyright-free primitives.
    /// </summary>
    public class ProceduralIslandMap : MonoBehaviour
    {
        public float MapHalfSize = 180f;
        public readonly List<Vector3> LootPoints = new List<Vector3>();
        public readonly List<Vector3> CoverPoints = new List<Vector3>();
        public readonly List<MapZoneInfo> NamedZones = new List<MapZoneInfo>();
        public readonly List<Bounds> BuildingFootprints = new List<Bounds>();

        public void BuildIsland(int seed)
        {
            var rng = new System.Random(seed);
            LootPoints.Clear();
            CoverPoints.Clear();
            NamedZones.Clear();
            BuildingFootprints.Clear();

            Material grassMat = ProceduralAssets.GetMaterial("map_grass", new Color(0.28f, 0.48f, 0.22f), new Color(0.22f, 0.40f, 0.17f), 0.08f);
            Material sandMat = ProceduralAssets.GetMaterial("map_sand", new Color(0.76f, 0.69f, 0.50f), new Color(0.68f, 0.61f, 0.43f), 0.10f);
            Material waterMat = ProceduralAssets.GetMaterial("map_water", new Color(0.10f, 0.42f, 0.65f, 0.88f), new Color(0.14f, 0.48f, 0.72f, 0.88f), 0.65f, 0.1f, true);
            Material roadMat = ProceduralAssets.GetMaterial("map_road", new Color(0.24f, 0.25f, 0.27f), new Color(0.19f, 0.20f, 0.22f), 0.12f);

            // 1. Ground Island Base
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "IslandGround";
            ground.transform.SetParent(transform, false);
            ground.transform.position = new Vector3(0f, -1f, 0f);
            ground.transform.localScale = new Vector3(MapHalfSize * 2f, 2f, MapHalfSize * 2f);
            ground.GetComponent<Renderer>().sharedMaterial = grassMat;

            // Beach ring & Ocean
            var beach = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beach.name = "BeachBorder";
            beach.transform.SetParent(transform, false);
            beach.transform.position = new Vector3(0f, -1.25f, 0f);
            beach.transform.localScale = new Vector3(MapHalfSize * 2.18f, 2f, MapHalfSize * 2.18f);
            beach.GetComponent<Renderer>().sharedMaterial = sandMat;

            var ocean = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ocean.name = "OceanPlane";
            Destroy(ocean.GetComponent<Collider>());
            ocean.transform.SetParent(transform, false);
            ocean.transform.position = new Vector3(0f, -0.45f, 0f);
            ocean.transform.localScale = new Vector3(95f, 1f, 95f);
            ocean.GetComponent<Renderer>().sharedMaterial = waterMat;

            // 2. Cross-island Asphalt Roads
            CreateBox("Road_NS", new Vector3(0f, 0.02f, 0f), new Vector3(9f, 0.06f, MapHalfSize * 1.92f), roadMat, false);
            CreateBox("Road_EW", new Vector3(0f, 0.025f, 0f), new Vector3(MapHalfSize * 1.92f, 0.06f, 9f), roadMat, false);

            // 3. Four Named Tactical Zones
            NamedZones.Add(new MapZoneInfo { Name = "BASE CENTRAL", Center = new Vector3(0f, 0f, 0f) });
            NamedZones.Add(new MapZoneInfo { Name = "VILA NORTE", Center = new Vector3(-75f, 0f, 80f) });
            NamedZones.Add(new MapZoneInfo { Name = "PORTO SUL", Center = new Vector3(78f, 0f, -82f) });
            NamedZones.Add(new MapZoneInfo { Name = "TORRE LESTE", Center = new Vector3(88f, 0f, 72f) });
            NamedZones.Add(new MapZoneInfo { Name = "ACAMPAMENTO OESTE", Center = new Vector3(-86f, 0f, -70f) });

            // Build compounds in each zone
            BuildCompound(new Vector3(0f, 0f, 0f), 4, rng);
            BuildCompound(new Vector3(-75f, 0f, 80f), 5, rng);
            BuildCompound(new Vector3(78f, 0f, -82f), 4, rng);
            BuildCompound(new Vector3(88f, 0f, 72f), 3, rng);
            BuildCompound(new Vector3(-86f, 0f, -70f), 4, rng);

            // 4. Shipping Containers (Porto Sul + Central)
            BuildContainerYard(new Vector3(68f, 0f, -66f), rng);
            BuildContainerYard(new Vector3(-24f, 0f, 26f), rng);

            // 5. Watchtowers
            BuildWatchtower(new Vector3(90f, 0f, 74f));
            BuildWatchtower(new Vector3(-92f, 0f, -68f));
            BuildWatchtower(new Vector3(22f, 0f, -22f));

            // 6. Scatter Procedural Trees, Rocks & Tactical Barricades across open terrain
            Material trunkMat = ProceduralAssets.GetMaterial("tree_trunk", new Color(0.36f, 0.24f, 0.14f), new Color(0.28f, 0.18f, 0.10f), 0.08f);
            Material leafMat = ProceduralAssets.GetMaterial("tree_leaf", new Color(0.16f, 0.38f, 0.14f), new Color(0.22f, 0.46f, 0.18f), 0.10f);
            Material rockMat = ProceduralAssets.GetMaterial("map_rock", new Color(0.45f, 0.46f, 0.48f), new Color(0.35f, 0.36f, 0.38f), 0.15f);
            Material crateMat = ProceduralAssets.GetMaterial("map_crate", new Color(0.56f, 0.40f, 0.22f), new Color(0.46f, 0.32f, 0.16f), 0.15f);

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
                LootPoints.Add(new Vector3(p.x + 1.8f, 0.25f, p.z));
            }
        }

        private void BuildCompound(Vector3 center, int houseCount, System.Random rng)
        {
            Material wallMat = ProceduralAssets.GetMaterial("bldg_wall", new Color(0.76f, 0.74f, 0.68f), new Color(0.68f, 0.66f, 0.60f), 0.12f);
            Material roofMat = ProceduralAssets.GetMaterial("bldg_roof", new Color(0.48f, 0.24f, 0.18f), new Color(0.40f, 0.19f, 0.14f), 0.15f);
            Material floorMat = ProceduralAssets.GetMaterial("bldg_floor", new Color(0.42f, 0.42f, 0.44f), new Color(0.36f, 0.36f, 0.38f), 0.15f);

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

                // Floor & Roof
                CreateBoxIn(bRoot.transform, "Floor", new Vector3(0, 0.08f, 0), new Vector3(w, 0.16f, d), floorMat, true);
                CreateBoxIn(bRoot.transform, "Roof", new Vector3(0, h + 0.15f, 0), new Vector3(w + 0.6f, 0.3f, d + 0.6f), roofMat, true);

                // Back wall (solid)
                CreateBoxIn(bRoot.transform, "WallNorth", new Vector3(0, h * 0.5f, d * 0.5f), new Vector3(w, h, 0.35f), wallMat, true);
                // Side walls with window gap
                CreateBoxIn(bRoot.transform, "WallWest", new Vector3(-w * 0.5f, h * 0.5f, 0), new Vector3(0.35f, h, d), wallMat, true);
                CreateBoxIn(bRoot.transform, "WallEast", new Vector3(w * 0.5f, h * 0.5f, 0), new Vector3(0.35f, h, d), wallMat, true);
                // Front wall split for wide doorway
                float doorW = 2.4f;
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
            Color[] colors = { new Color(0.68f, 0.22f, 0.18f), new Color(0.18f, 0.38f, 0.62f), new Color(0.22f, 0.52f, 0.30f), new Color(0.75f, 0.56f, 0.16f) };
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = center + new Vector3((i % 3) * 8.5f - 8.5f, 1.4f, (i / 3) * 7.5f - 3.5f);
                Material mat = ProceduralAssets.GetMaterial("cont_" + (i % colors.Length), colors[i % colors.Length], colors[i % colors.Length] * 0.8f, 0.35f, 0.4f);
                CreateBox("Container_" + i, p, new Vector3(6.2f, 2.8f, 2.6f), mat, true, (i % 2 == 0) ? 0f : 90f);
                BuildingFootprints.Add(new Bounds(new Vector3(p.x, 0f, p.z), new Vector3(7f, 4f, 4f)));
                LootPoints.Add(new Vector3(p.x, 0.3f, p.z + 2.3f));
                CoverPoints.Add(new Vector3(p.x, 0f, p.z - 2.4f));
            }
        }

        private void BuildWatchtower(Vector3 pos)
        {
            Material metal = ProceduralAssets.GetMaterial("tower_metal", new Color(0.34f, 0.36f, 0.39f), new Color(0.28f, 0.30f, 0.32f), 0.4f, 0.5f);
            Material wood = ProceduralAssets.GetMaterial("tower_wood", new Color(0.46f, 0.32f, 0.18f), new Color(0.38f, 0.26f, 0.14f), 0.15f);

            var root = new GameObject("Watchtower");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;

            // 4 legs + upper deck + cover parapet
            float h = 4.2f;
            float s = 2.2f;
            CreateBoxIn(root.transform, "Leg1", new Vector3(-s, h * 0.5f, -s), new Vector3(0.3f, h, 0.3f), metal, true);
            CreateBoxIn(root.transform, "Leg2", new Vector3(s, h * 0.5f, -s), new Vector3(0.3f, h, 0.3f), metal, true);
            CreateBoxIn(root.transform, "Leg3", new Vector3(-s, h * 0.5f, s), new Vector3(0.3f, h, 0.3f), metal, true);
            CreateBoxIn(root.transform, "Leg4", new Vector3(s, h * 0.5f, s), new Vector3(0.3f, h, 0.3f), metal, true);
            CreateBoxIn(root.transform, "Deck", new Vector3(0, h, 0), new Vector3(5.2f, 0.25f, 5.2f), wood, true);
            CreateBoxIn(root.transform, "Roof", new Vector3(0, h + 2.8f, 0), new Vector3(5.6f, 0.25f, 5.6f), metal, true);

            // Walkable ramp up to the watchtower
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

            var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(crown.GetComponent<Collider>());
            crown.transform.SetParent(root.transform, false);
            crown.transform.localPosition = new Vector3(0, 4.6f * scale, 0);
            crown.transform.localScale = new Vector3(3.4f * scale, 3.0f * scale, 3.4f * scale);
            crown.GetComponent<Renderer>().sharedMaterial = leafMat;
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
                return new Vector3(0f, 1.0f, -28f);

            float angle = index * 2.399963f; // Golden angle distribution across island
            float radius = 35f + (index % 7) * 18f;
            radius = Mathf.Min(radius, MapHalfSize - 22f);
            Vector3 candidate = new Vector3(Mathf.Cos(angle) * radius, 0.5f, Mathf.Sin(angle) * radius);
            if (IsInsideRoadOrBuilding(candidate, 1.5f))
                candidate += new Vector3(8f, 0f, 8f);
            return candidate;
        }
    }
}
