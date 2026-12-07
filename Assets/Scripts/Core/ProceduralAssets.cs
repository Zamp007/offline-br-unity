using System.Collections.Generic;
using UnityEngine;

namespace OfflineBR
{
    /// <summary>
    /// 100% Copyright-Free Procedural Materials, Textures, 8 Stylized Multi-Part Weapons,
    /// Articulated Male (Kael) & Female (Lyra) Character Rigs, VFX, and Synthesized Audio.
    /// Uses Mobile/Diffuse & Legacy Transparent shaders for rapid iOS builds and 60 FPS mobile performance.
    /// </summary>
    public static class ProceduralAssets
    {
        private static readonly Dictionary<string, Material> _matCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, AudioClip> _sfxCache = new Dictionary<string, AudioClip>();
        private static readonly Dictionary<string, Texture2D> _uiTexCache = new Dictionary<string, Texture2D>();

        public static void ClearCache()
        {
            _matCache.Clear();
            _sfxCache.Clear();
        }

        public static Texture2D GetUiIcon(string name)
        {
            Texture2D tex;
            if (_uiTexCache.TryGetValue(name, out tex) && tex != null) return tex;
            tex = Resources.Load<Texture2D>("UI/" + name);
            if (tex != null) _uiTexCache[name] = tex;
            return tex;
        }

        public static Material GetMaterial(string key, Color baseColor, Color noiseColor, float smoothness = 0.15f, float metallic = 0f, bool transparent = false)
        {
            Material mat;
            if (_matCache.TryGetValue(key, out mat) && mat != null)
                return mat;

            Shader shader = transparent
                ? Shader.Find("Legacy Shaders/Transparent/Diffuse")
                : Shader.Find("Mobile/Diffuse");
            if (shader == null) shader = Shader.Find("Unlit/Color");

            mat = new Material(shader);
            mat.color = baseColor;

            if (!transparent)
                mat.mainTexture = CreateNoiseTexture(64, baseColor, noiseColor, key.GetHashCode());

            _matCache[key] = mat;
            return mat;
        }

        private static Texture2D CreateNoiseTexture(int size, Color a, Color b, int seed)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            var rng = new System.Random(seed);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = (float)rng.NextDouble() * 0.60f +
                              Mathf.PerlinNoise((x + seed * 0.01f) * 0.16f, (y + seed * 0.01f) * 0.16f) * 0.40f;
                    pixels[y * size + x] = Color.Lerp(a, b, Mathf.Clamp01(n));
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        public static Color GetWeaponAccentColor(WeaponArchetype type)
        {
            switch (type)
            {
                case WeaponArchetype.AKVortex: return new Color(0.88f, 0.36f, 0.12f);
                case WeaponArchetype.M4Pulse: return new Color(0.18f, 0.62f, 0.94f);
                case WeaponArchetype.SCARNova: return new Color(0.92f, 0.72f, 0.22f);
                case WeaponArchetype.MP40Blitz: return new Color(0.94f, 0.24f, 0.42f);
                case WeaponArchetype.UMPStrike: return new Color(0.28f, 0.78f, 0.68f);
                case WeaponArchetype.M1887Twin: return new Color(0.76f, 0.22f, 0.16f);
                case WeaponArchetype.AWMApex: return new Color(0.24f, 0.66f, 0.34f);
                default: return new Color(0.82f, 0.78f, 0.62f);
            }
        }

        /// <summary>
        /// Builds detailed stylized 3D models for all 8 original legal weapons with rails, sights, grips & skins.
        /// </summary>
        public static GameObject CreateProceduralWeaponModel(WeaponArchetype type, Transform parent)
        {
            var root = new GameObject("WeaponModel_" + type);
            root.transform.SetParent(parent, false);

            Material metal = GetMaterial("gun_metal_v2", new Color(0.15f, 0.16f, 0.19f), new Color(0.23f, 0.25f, 0.29f));
            Material chrome = GetMaterial("gun_chrome_v2", new Color(0.66f, 0.69f, 0.74f), new Color(0.55f, 0.58f, 0.64f));
            Material accent = GetMaterial("gun_skin_" + type, GetWeaponAccentColor(type), GetWeaponAccentColor(type) * 0.72f);
            Material wood = GetMaterial("gun_wood_v2", new Color(0.42f, 0.25f, 0.12f), new Color(0.32f, 0.18f, 0.08f));
            Material opticGlass = GetMaterial("gun_optic", new Color(0.14f, 0.85f, 0.98f), new Color(0.08f, 0.52f, 0.72f));

            float muzzleZ = 0.64f;

            if (type == WeaponArchetype.AKVortex)
            {
                AddPart(root, "Receiver", new Vector3(0, 0, 0.04f), new Vector3(0.072f, 0.10f, 0.42f), metal);
                AddPart(root, "AccentStripe", new Vector3(0, 0.02f, 0.06f), new Vector3(0.078f, 0.032f, 0.36f), accent);
                AddPart(root, "Handguard", new Vector3(0, 0.0f, 0.34f), new Vector3(0.068f, 0.085f, 0.22f), wood);
                AddPart(root, "Barrel", new Vector3(0, 0.02f, 0.50f), new Vector3(0.03f, 0.03f, 0.34f), metal);
                AddPart(root, "MuzzleBrake", new Vector3(0, 0.02f, 0.68f), new Vector3(0.044f, 0.044f, 0.07f), accent);
                AddPart(root, "CurvedMag", new Vector3(0, -0.12f, 0.14f), new Vector3(0.046f, 0.22f, 0.085f), accent, new Vector3(18f, 0, 0));
                AddPart(root, "Stock", new Vector3(0, -0.02f, -0.27f), new Vector3(0.056f, 0.11f, 0.26f), wood, new Vector3(6f, 0, 0));
                AddPart(root, "Grip", new Vector3(0, -0.09f, -0.09f), new Vector3(0.045f, 0.12f, 0.06f), metal, new Vector3(-18f, 0, 0));
                AddPart(root, "RedDot", new Vector3(0, 0.078f, 0.02f), new Vector3(0.042f, 0.048f, 0.09f), metal);
                AddPart(root, "Lens", new Vector3(0, 0.078f, 0.068f), new Vector3(0.032f, 0.032f, 0.01f), opticGlass);
                muzzleZ = 0.72f;
            }
            else if (type == WeaponArchetype.M4Pulse || type == WeaponArchetype.SCARNova)
            {
                AddPart(root, "Receiver", new Vector3(0, 0, 0.05f), new Vector3(0.074f, 0.105f, 0.44f), accent);
                AddPart(root, "TopRail", new Vector3(0, 0.06f, 0.18f), new Vector3(0.045f, 0.02f, 0.48f), metal);
                AddPart(root, "Handguard", new Vector3(0, 0.005f, 0.34f), new Vector3(0.07f, 0.085f, 0.26f), metal);
                AddPart(root, "Barrel", new Vector3(0, 0.015f, 0.54f), new Vector3(0.032f, 0.032f, 0.28f), chrome);
                AddPart(root, "Foregrip", new Vector3(0, -0.075f, 0.32f), new Vector3(0.038f, 0.10f, 0.048f), metal, new Vector3(12f, 0, 0));
                AddPart(root, "Magazine", new Vector3(0, -0.11f, 0.11f), new Vector3(0.046f, 0.19f, 0.078f), metal, new Vector3(8f, 0, 0));
                AddPart(root, "TacticalStock", new Vector3(0, -0.01f, -0.26f), new Vector3(0.058f, 0.115f, 0.24f), accent);
                AddPart(root, "HoloSight", new Vector3(0, 0.09f, 0.03f), new Vector3(0.048f, 0.055f, 0.10f), metal);
                AddPart(root, "Lens", new Vector3(0, 0.09f, 0.082f), new Vector3(0.034f, 0.034f, 0.01f), opticGlass);
                muzzleZ = 0.70f;
            }
            else if (type == WeaponArchetype.MP40Blitz || type == WeaponArchetype.UMPStrike)
            {
                AddPart(root, "Body", new Vector3(0, 0, 0.04f), new Vector3(0.066f, 0.095f, 0.34f), metal);
                AddPart(root, "SkinPanel", new Vector3(0, 0.01f, 0.08f), new Vector3(0.072f, 0.045f, 0.26f), accent);
                AddPart(root, "Barrel", new Vector3(0, 0.015f, 0.32f), new Vector3(0.034f, 0.034f, 0.24f), chrome);
                AddPart(root, "StickMag", new Vector3(0, -0.14f, 0.13f), new Vector3(0.038f, 0.24f, 0.052f), metal, new Vector3(6f, 0, 0));
                AddPart(root, "FoldingStock", new Vector3(0, 0.0f, -0.20f), new Vector3(0.042f, 0.06f, 0.20f), metal);
                AddPart(root, "Grip", new Vector3(0, -0.085f, -0.06f), new Vector3(0.044f, 0.11f, 0.054f), accent, new Vector3(-16f, 0, 0));
                muzzleZ = 0.48f;
            }
            else if (type == WeaponArchetype.M1887Twin)
            {
                AddPart(root, "Receiver", new Vector3(0, 0, 0.04f), new Vector3(0.082f, 0.095f, 0.32f), accent);
                AddPart(root, "BarrelLeft", new Vector3(-0.022f, 0.022f, 0.42f), new Vector3(0.034f, 0.034f, 0.52f), metal);
                AddPart(root, "BarrelRight", new Vector3(0.022f, 0.022f, 0.42f), new Vector3(0.034f, 0.034f, 0.52f), metal);
                AddPart(root, "ForendWood", new Vector3(0, -0.018f, 0.30f), new Vector3(0.078f, 0.056f, 0.26f), wood);
                AddPart(root, "LeverLoop", new Vector3(0, -0.07f, -0.04f), new Vector3(0.036f, 0.08f, 0.12f), chrome);
                AddPart(root, "WoodStock", new Vector3(0, -0.03f, -0.24f), new Vector3(0.062f, 0.11f, 0.28f), wood, new Vector3(10f, 0, 0));
                muzzleZ = 0.70f;
            }
            else if (type == WeaponArchetype.AWMApex)
            {
                AddPart(root, "Chassis", new Vector3(0, -0.005f, 0.08f), new Vector3(0.075f, 0.10f, 0.50f), accent);
                AddPart(root, "HeavyBarrel", new Vector3(0, 0.025f, 0.62f), new Vector3(0.034f, 0.034f, 0.64f), metal);
                AddPart(root, "Suppressor", new Vector3(0, 0.025f, 0.96f), new Vector3(0.050f, 0.050f, 0.14f), metal);
                AddPart(root, "ScopeTube", new Vector3(0, 0.105f, 0.10f), new Vector3(0.056f, 0.056f, 0.34f), metal);
                AddPart(root, "ScopeLens", new Vector3(0, 0.105f, 0.275f), new Vector3(0.046f, 0.046f, 0.015f), opticGlass);
                AddPart(root, "SniperStock", new Vector3(0, -0.02f, -0.30f), new Vector3(0.058f, 0.13f, 0.32f), accent);
                AddPart(root, "Mag", new Vector3(0, -0.09f, 0.11f), new Vector3(0.048f, 0.12f, 0.095f), metal);
                muzzleZ = 1.04f;
            }
            else // DesertEagleX
            {
                AddPart(root, "HeavySlide", new Vector3(0, 0.028f, 0.07f), new Vector3(0.052f, 0.068f, 0.27f), chrome);
                AddPart(root, "Frame", new Vector3(0, -0.01f, 0.05f), new Vector3(0.048f, 0.045f, 0.24f), metal);
                AddPart(root, "Trim", new Vector3(0, 0.028f, 0.12f), new Vector3(0.056f, 0.020f, 0.16f), accent);
                AddPart(root, "Grip", new Vector3(0, -0.075f, -0.035f), new Vector3(0.044f, 0.12f, 0.060f), metal, new Vector3(-16f, 0, 0));
                muzzleZ = 0.24f;
            }

            var muzzle = new GameObject("MuzzlePoint");
            muzzle.transform.SetParent(root.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.022f, muzzleZ);

            return root;
        }

        private static void AddPart(GameObject parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localEulerAngles = rot.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        /// <summary>
        /// Builds a stylized, original Male (Kael) or Female (Lyra) humanoid rig with hair/ponytail,
        /// tactical jacket, scarf/visor, backpack, vest/helmet visuals, and dedicated HeadHitbox.
        /// </summary>
        public static CharacterRig CreateCharacterRig(Transform parent, CharacterSpec spec, bool isPlayer)
        {
            var rig = new CharacterRig();
            string tag = isPlayer ? "pl_" + spec.Id : "bot_" + spec.PrimaryColor.GetHashCode();

            Material skin = GetMaterial("char_skin_v2", new Color(0.88f, 0.72f, 0.58f), new Color(0.84f, 0.67f, 0.53f));
            Material shirt = GetMaterial("char_shirt_" + tag, spec.PrimaryColor, spec.PrimaryColor * 0.85f);
            Material pants = GetMaterial("char_pants_" + tag, spec.SecondaryColor, spec.SecondaryColor * 0.85f);
            Material accent = GetMaterial("char_acc_" + tag, spec.AccentColor, spec.AccentColor * 0.85f);
            Material hair = GetMaterial("char_hair_" + tag, spec.HairColor, spec.HairColor * 0.82f);
            Material boots = GetMaterial("char_boots", new Color(0.12f, 0.12f, 0.14f), new Color(0.18f, 0.18f, 0.20f));
            Material vestMat = GetMaterial("char_vest_v2", new Color(0.20f, 0.23f, 0.27f), new Color(0.26f, 0.29f, 0.34f));

            var bodyRoot = new GameObject("VisualRig");
            bodyRoot.transform.SetParent(parent, false);
            rig.Root = bodyRoot.transform;

            float torsoW = spec.IsFemale ? 0.40f : 0.49f;
            float torsoD = spec.IsFemale ? 0.23f : 0.27f;
            float legW = spec.IsFemale ? 0.155f : 0.185f;
            float armW = spec.IsFemale ? 0.125f : 0.155f;

            // Torso + Jacket Accent Stripe + Backpack
            var torso = CreateRigPart(bodyRoot.transform, "Torso", PrimitiveType.Cube, new Vector3(0, 1.12f, 0), new Vector3(torsoW, 0.60f, torsoD), shirt, true);
            rig.Torso = torso.transform;
            rig.TorsoCollider = torso.GetComponent<Collider>();

            // Accent collar/scarf & tactical belt
            CreateRigPart(torso.transform, "ScarfCollar", PrimitiveType.Cube, new Vector3(0, 0.46f, 0.04f), new Vector3(0.95f, 0.18f, 1.12f), accent, false);
            CreateRigPart(torso.transform, "Belt", PrimitiveType.Cube, new Vector3(0, -0.44f, 0), new Vector3(1.04f, 0.14f, 1.06f), boots, false);
            // Tactical Backpack on back
            CreateRigPart(torso.transform, "Backpack", PrimitiveType.Cube, new Vector3(0, 0.02f, -0.78f), new Vector3(0.72f, 0.72f, 0.56f), vestMat, false);
            CreateRigPart(torso.transform, "BackpackTrim", PrimitiveType.Cube, new Vector3(0, 0.18f, -1.04f), new Vector3(0.56f, 0.16f, 0.12f), accent, false);

            // Tactical Vest visual (toggled when armor > 0)
            var vest = CreateRigPart(torso.transform, "TacticalVest", PrimitiveType.Cube, new Vector3(0, 0.03f, 0.02f), new Vector3(1.08f, 0.80f, 1.16f), vestMat, false);
            rig.VestVisual = vest;

            // Head (dedicated HeadHitbox for 2.5x-3.0x Headshots!)
            var head = CreateRigPart(bodyRoot.transform, "HeadHitbox", PrimitiveType.Sphere, new Vector3(0, 1.62f, 0), new Vector3(0.31f, 0.34f, 0.31f), skin, true);
            rig.Head = head.transform;
            rig.HeadCollider = head.GetComponent<Collider>();

            // Tactical Shades / Visor (gives instant recognizable face front direction!)
            CreateRigPart(head.transform, "Visor", PrimitiveType.Cube, new Vector3(0, 0.06f, 0.44f), new Vector3(0.74f, 0.22f, 0.22f), boots, false);

            // Hair / Ponytail (distinct Male vs Female silhouette!)
            CreateRigPart(head.transform, "HairTop", PrimitiveType.Sphere, new Vector3(0, 0.22f, -0.06f), new Vector3(1.06f, 0.72f, 1.08f), hair, false);
            if (spec.IsFemale)
            {
                var pony = CreateRigPart(head.transform, "Ponytail", PrimitiveType.Capsule, new Vector3(0, -0.10f, -0.58f), new Vector3(0.32f, 0.56f, 0.32f), hair, false);
                pony.transform.localEulerAngles = new Vector3(24f, 0f, 0f);
                // Cyan hair band
                CreateRigPart(head.transform, "HairBand", PrimitiveType.Cylinder, new Vector3(0, 0.10f, -0.48f), new Vector3(0.30f, 0.08f, 0.30f), accent, false);
            }
            else
            {
                // Male tactical bandana/headband
                CreateRigPart(head.transform, "Bandana", PrimitiveType.Cylinder, new Vector3(0, 0.20f, 0), new Vector3(1.04f, 0.14f, 1.04f), accent, false);
            }

            // Helmet visual
            var helmet = CreateRigPart(head.transform, "Helmet", PrimitiveType.Sphere, new Vector3(0, 0.22f, 0), new Vector3(1.16f, 0.76f, 1.16f), vestMat, false);
            rig.HelmetVisual = helmet;
            helmet.SetActive(false);

            // Legs + Boots
            var leftLeg = CreateRigPart(bodyRoot.transform, "LeftLeg", PrimitiveType.Cube, new Vector3(-0.125f, 0.42f, 0), new Vector3(legW, 0.80f, legW + 0.02f), pants, false);
            var rightLeg = CreateRigPart(bodyRoot.transform, "RightLeg", PrimitiveType.Cube, new Vector3(0.125f, 0.42f, 0), new Vector3(legW, 0.80f, legW + 0.02f), pants, false);
            CreateRigPart(leftLeg.transform, "BootL", PrimitiveType.Cube, new Vector3(0, -0.40f, 0.12f), new Vector3(1.08f, 0.24f, 1.25f), boots, false);
            CreateRigPart(rightLeg.transform, "BootR", PrimitiveType.Cube, new Vector3(0, -0.40f, 0.12f), new Vector3(1.08f, 0.24f, 1.25f), boots, false);
            rig.LeftLeg = leftLeg.transform;
            rig.RightLeg = rightLeg.transform;

            // Arms
            float armX = torsoW * 0.5f + armW * 0.55f;
            var leftArm = CreateRigPart(bodyRoot.transform, "LeftArm", PrimitiveType.Cube, new Vector3(-armX, 1.10f, 0.08f), new Vector3(armW, 0.56f, armW), shirt, false);
            var rightArm = CreateRigPart(bodyRoot.transform, "RightArm", PrimitiveType.Cube, new Vector3(armX, 1.10f, 0.14f), new Vector3(armW, 0.56f, armW), shirt, false);
            CreateRigPart(leftArm.transform, "GloveL", PrimitiveType.Cube, new Vector3(0, -0.42f, 0), new Vector3(0.95f, 0.20f, 0.95f), boots, false);
            CreateRigPart(rightArm.transform, "GloveR", PrimitiveType.Cube, new Vector3(0, -0.42f, 0), new Vector3(0.95f, 0.20f, 0.95f), boots, false);
            rig.LeftArm = leftArm.transform;
            rig.RightArm = rightArm.transform;

            var mount = new GameObject("WeaponMount");
            mount.transform.SetParent(bodyRoot.transform, false);
            mount.transform.localPosition = new Vector3(armX - 0.02f, 1.22f, 0.34f);
            rig.WeaponMount = mount.transform;

            return rig;
        }

        private static GameObject CreateRigPart(Transform parent, string name, PrimitiveType prim, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(prim);
            go.name = name;
            if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        public static void SpawnMuzzleFlash(Vector3 pos, Vector3 forward)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "MuzzleFlash";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = pos + forward * 0.08f;
            go.transform.localScale = Vector3.one * Random.Range(0.14f, 0.24f);
            go.GetComponent<Renderer>().sharedMaterial = GetMaterial("vfx_flash", new Color(1f, 0.88f, 0.35f), new Color(1f, 0.65f, 0.15f));
            Object.Destroy(go, 0.045f);
        }

        public static void SpawnImpactSpark(Vector3 pos, Color col)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "HitSpark";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.16f;
            go.GetComponent<Renderer>().sharedMaterial = GetMaterial("vfx_spark_" + col.GetHashCode(), col, col);
            Object.Destroy(go, 0.09f);
        }

        public static void SpawnExplosionVfx(Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ExplosionVfx";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 5.2f;
            go.GetComponent<Renderer>().sharedMaterial = GetMaterial("vfx_expl", new Color(1f, 0.42f, 0.08f, 0.78f), new Color(1f, 0.82f, 0.20f, 0.78f), 0f, 0f, true);
            Object.Destroy(go, 0.28f);
        }

        /// <summary>
        /// Synthesizes procedural sound effects in memory (100% copyright-free).
        /// </summary>
        public static AudioClip GetSfx(string name)
        {
            AudioClip clip;
            if (_sfxCache.TryGetValue(name, out clip) && clip != null)
                return clip;

            int rate = 22050;
            float duration = 0.18f;
            if (name == "shot_sniper" || name == "shot_shotgun" || name == "explosion") duration = 0.36f;
            else if (name == "reload") duration = 0.25f;
            else if (name == "hit") duration = 0.07f;
            else if (name == "headshot") duration = 0.15f;
            else if (name == "heal") duration = 0.30f;

            int samples = Mathf.Max(256, (int)(rate * duration));
            float[] data = new float[samples];
            var rng = new System.Random(name.GetHashCode());

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                float norm = i / (float)samples;
                float env = Mathf.Pow(1f - norm, 2.1f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);

                if (name == "explosion")
                {
                    float boom = Mathf.Sin(2f * Mathf.PI * (65f * (1f - norm * 0.6f)) * t);
                    data[i] = (noise * 0.75f + boom * 0.85f) * env * 0.85f;
                }
                else if (name.StartsWith("shot_"))
                {
                    float freq = name == "shot_sniper" ? 88f : (name == "shot_shotgun" ? 110f : (name == "shot_smg" ? 255f : 165f));
                    float punch = Mathf.Sin(2f * Mathf.PI * freq * t * (1f - norm * 0.5f));
                    data[i] = (noise * 0.65f + punch * 0.55f) * env * 0.68f;
                }
                else if (name == "hit")
                {
                    data[i] = Mathf.Sin(2f * Mathf.PI * 1120f * t) * (1f - norm) * 0.45f;
                }
                else if (name == "headshot")
                {
                    data[i] = (Mathf.Sin(2f * Mathf.PI * 1750f * t) + 0.55f * Mathf.Sin(2f * Mathf.PI * 2600f * t)) * env * 0.55f;
                }
                else if (name == "reload")
                {
                    float click = (norm < 0.18f || (norm > 0.55f && norm < 0.72f)) ? 1f : 0f;
                    data[i] = (noise * 0.4f + Mathf.Sin(2f * Mathf.PI * 640f * t) * 0.4f) * click * 0.45f;
                }
                else if (name == "heal")
                {
                    float freq = Mathf.Lerp(420f, 920f, norm);
                    data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Sin(norm * Mathf.PI) * 0.35f;
                }
                else
                {
                    data[i] = noise * Mathf.Pow(1f - norm, 3.5f) * 0.18f;
                }
            }

            clip = AudioClip.Create(name, samples, 1, rate, false);
            clip.SetData(data, 0);
            _sfxCache[name] = clip;
            return clip;
        }
    }

    public class CharacterRig
    {
        public Transform Root;
        public Transform Torso;
        public Transform Head;
        public Transform LeftLeg;
        public Transform RightLeg;
        public Transform LeftArm;
        public Transform RightArm;
        public Transform WeaponMount;
        public Collider TorsoCollider;
        public Collider HeadCollider;
        public GameObject VestVisual;
        public GameObject HelmetVisual;
    }
}
