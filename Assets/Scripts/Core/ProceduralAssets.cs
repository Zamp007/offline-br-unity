using System.Collections.Generic;
using UnityEngine;

namespace OfflineBR
{
    /// <summary>
    /// 100% Copyright-Free Procedural Materials, Textures, Weapon Models, and Synthesized Audio.
    /// Zero external or third-party assets required.
    /// </summary>
    public static class ProceduralAssets
    {
        private static readonly Dictionary<string, Material> _matCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, AudioClip> _sfxCache = new Dictionary<string, AudioClip>();

        public static void ClearCache()
        {
            _matCache.Clear();
            _sfxCache.Clear();
        }

        public static Material GetMaterial(string key, Color baseColor, Color noiseColor, float smoothness = 0.15f, float metallic = 0f, bool transparent = false)
        {
            Material mat;
            if (_matCache.TryGetValue(key, out mat) && mat != null)
                return mat;

            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Color");

            mat = new Material(shader);
            mat.color = baseColor;

            if (transparent)
            {
                mat.SetFloat("_Mode", 3f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = 3000;
            }
            else
            {
                mat.mainTexture = CreateNoiseTexture(64, baseColor, noiseColor, key.GetHashCode());
                mat.SetFloat("_Glossiness", smoothness);
                mat.SetFloat("_Metallic", metallic);
            }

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
                    float n = (float)rng.NextDouble() * 0.65f +
                              Mathf.PerlinNoise((x + seed * 0.01f) * 0.15f, (y + seed * 0.01f) * 0.15f) * 0.35f;
                    pixels[y * size + x] = Color.Lerp(a, b, Mathf.Clamp01(n));
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Builds a stylized, original 3D weapon mesh from Unity primitives (100% copyright-free).
        /// </summary>
        public static GameObject CreateProceduralWeaponModel(WeaponArchetype type, Transform parent)
        {
            var root = new GameObject("WeaponModel_" + type);
            root.transform.SetParent(parent, false);

            Material darkMetal = GetMaterial("gun_metal", new Color(0.16f, 0.17f, 0.19f), new Color(0.24f, 0.25f, 0.28f), 0.55f, 0.7f);
            Material accent = GetMaterial("gun_accent_" + type, GetWeaponAccentColor(type), new Color(0.2f, 0.2f, 0.22f), 0.35f, 0.3f);
            Material woodGrip = GetMaterial("gun_wood", new Color(0.36f, 0.22f, 0.12f), new Color(0.45f, 0.29f, 0.16f), 0.2f, 0f);

            if (type == WeaponArchetype.AssaultRifle)
            {
                AddPart(root, "Receiver", new Vector3(0, 0, 0.05f), new Vector3(0.07f, 0.10f, 0.44f), darkMetal);
                AddPart(root, "Barrel", new Vector3(0, 0.02f, 0.42f), new Vector3(0.03f, 0.03f, 0.36f), darkMetal);
                AddPart(root, "Handguard", new Vector3(0, 0.0f, 0.30f), new Vector3(0.065f, 0.08f, 0.22f), accent);
                AddPart(root, "Stock", new Vector3(0, -0.02f, -0.26f), new Vector3(0.055f, 0.11f, 0.24f), woodGrip);
                AddPart(root, "Magazine", new Vector3(0, -0.11f, 0.12f), new Vector3(0.045f, 0.18f, 0.08f), darkMetal, new Vector3(14f, 0, 0));
                AddPart(root, "Grip", new Vector3(0, -0.09f, -0.08f), new Vector3(0.045f, 0.12f, 0.06f), woodGrip, new Vector3(-18f, 0, 0));
            }
            else if (type == WeaponArchetype.SMG)
            {
                AddPart(root, "Receiver", new Vector3(0, 0, 0.04f), new Vector3(0.065f, 0.095f, 0.32f), darkMetal);
                AddPart(root, "Barrel", new Vector3(0, 0.015f, 0.26f), new Vector3(0.032f, 0.032f, 0.16f), accent);
                AddPart(root, "Magazine", new Vector3(0, -0.12f, 0.12f), new Vector3(0.038f, 0.20f, 0.055f), darkMetal);
                AddPart(root, "Grip", new Vector3(0, -0.08f, -0.06f), new Vector3(0.045f, 0.11f, 0.055f), darkMetal, new Vector3(-15f, 0, 0));
            }
            else if (type == WeaponArchetype.Shotgun)
            {
                AddPart(root, "Receiver", new Vector3(0, 0, 0.06f), new Vector3(0.075f, 0.095f, 0.36f), darkMetal);
                AddPart(root, "Barrel", new Vector3(0, 0.025f, 0.44f), new Vector3(0.04f, 0.04f, 0.48f), darkMetal);
                AddPart(root, "Tube", new Vector3(0, -0.015f, 0.40f), new Vector3(0.036f, 0.036f, 0.40f), darkMetal);
                AddPart(root, "Pump", new Vector3(0, -0.015f, 0.36f), new Vector3(0.065f, 0.065f, 0.18f), accent);
                AddPart(root, "Stock", new Vector3(0, -0.03f, -0.24f), new Vector3(0.06f, 0.11f, 0.28f), woodGrip, new Vector3(8f, 0, 0));
            }
            else if (type == WeaponArchetype.SniperRifle)
            {
                AddPart(root, "Receiver", new Vector3(0, 0, 0.08f), new Vector3(0.07f, 0.095f, 0.46f), darkMetal);
                AddPart(root, "LongBarrel", new Vector3(0, 0.02f, 0.56f), new Vector3(0.03f, 0.03f, 0.58f), darkMetal);
                AddPart(root, "Scope", new Vector3(0, 0.095f, 0.08f), new Vector3(0.05f, 0.05f, 0.28f), accent);
                AddPart(root, "Stock", new Vector3(0, -0.02f, -0.28f), new Vector3(0.055f, 0.12f, 0.28f), darkMetal);
                AddPart(root, "Magazine", new Vector3(0, -0.09f, 0.10f), new Vector3(0.045f, 0.12f, 0.09f), darkMetal);
            }
            else // Pistol
            {
                AddPart(root, "Slide", new Vector3(0, 0.02f, 0.05f), new Vector3(0.045f, 0.06f, 0.22f), darkMetal);
                AddPart(root, "Frame", new Vector3(0, -0.01f, 0.04f), new Vector3(0.042f, 0.04f, 0.20f), accent);
                AddPart(root, "Grip", new Vector3(0, -0.07f, -0.03f), new Vector3(0.04f, 0.11f, 0.055f), darkMetal, new Vector3(-16f, 0, 0));
            }

            var muzzle = new GameObject("MuzzlePoint");
            muzzle.transform.SetParent(root.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.02f, type == WeaponArchetype.SniperRifle ? 0.86f : (type == WeaponArchetype.Pistol ? 0.18f : 0.62f));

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

        public static Color GetWeaponAccentColor(WeaponArchetype type)
        {
            switch (type)
            {
                case WeaponArchetype.AssaultRifle: return new Color(0.75f, 0.45f, 0.15f);
                case WeaponArchetype.SMG: return new Color(0.20f, 0.55f, 0.82f);
                case WeaponArchetype.Shotgun: return new Color(0.78f, 0.22f, 0.18f);
                case WeaponArchetype.SniperRifle: return new Color(0.22f, 0.62f, 0.35f);
                default: return new Color(0.50f, 0.54f, 0.60f);
            }
        }

        /// <summary>
        /// Builds an articulated humanoid rig from clean Unity primitives with a dedicated Headshot hitbox.
        /// </summary>
        public static CharacterRig CreateCharacterRig(Transform parent, Color outfitPrimary, Color outfitSecondary, bool isPlayer)
        {
            var rig = new CharacterRig();
            Material skin = GetMaterial("char_skin", new Color(0.86f, 0.70f, 0.56f), new Color(0.82f, 0.66f, 0.52f), 0.15f);
            Material shirt = GetMaterial("char_shirt_" + (isPlayer ? "p" : outfitPrimary.GetHashCode().ToString()), outfitPrimary, outfitPrimary * 0.85f, 0.2f);
            Material pants = GetMaterial("char_pants_" + (isPlayer ? "p" : outfitSecondary.GetHashCode().ToString()), outfitSecondary, outfitSecondary * 0.85f, 0.15f);
            Material vestMat = GetMaterial("char_vest", new Color(0.18f, 0.20f, 0.22f), new Color(0.24f, 0.26f, 0.28f), 0.3f);

            var bodyRoot = new GameObject("VisualRig");
            bodyRoot.transform.SetParent(parent, false);
            rig.Root = bodyRoot.transform;

            // Torso
            var torso = CreateRigPart(bodyRoot.transform, "Torso", PrimitiveType.Cube, new Vector3(0, 1.12f, 0), new Vector3(0.48f, 0.60f, 0.26f), shirt, true);
            rig.Torso = torso.transform;
            rig.TorsoCollider = torso.GetComponent<Collider>();

            // Tactical Vest visual (toggled when armor > 0)
            var vest = CreateRigPart(torso.transform, "TacticalVest", PrimitiveType.Cube, new Vector3(0, 0.02f, 0), new Vector3(1.08f, 0.82f, 1.16f), vestMat, false);
            rig.VestVisual = vest;

            // Head (dedicated headshot sphere collider!)
            var head = CreateRigPart(bodyRoot.transform, "HeadHitbox", PrimitiveType.Sphere, new Vector3(0, 1.62f, 0), new Vector3(0.32f, 0.34f, 0.32f), skin, true);
            rig.Head = head.transform;
            rig.HeadCollider = head.GetComponent<Collider>();

            // Helmet / Cap accent
            var helmet = CreateRigPart(head.transform, "Helmet", PrimitiveType.Sphere, new Vector3(0, 0.16f, 0), new Vector3(1.10f, 0.75f, 1.10f), vestMat, false);
            rig.HelmetVisual = helmet;

            // Legs
            var leftLeg = CreateRigPart(bodyRoot.transform, "LeftLeg", PrimitiveType.Cube, new Vector3(-0.13f, 0.42f, 0), new Vector3(0.18f, 0.80f, 0.20f), pants, false);
            var rightLeg = CreateRigPart(bodyRoot.transform, "RightLeg", PrimitiveType.Cube, new Vector3(0.13f, 0.42f, 0), new Vector3(0.18f, 0.80f, 0.20f), pants, false);
            rig.LeftLeg = leftLeg.transform;
            rig.RightLeg = rightLeg.transform;

            // Arms + Weapon Mount
            var leftArm = CreateRigPart(bodyRoot.transform, "LeftArm", PrimitiveType.Cube, new Vector3(-0.33f, 1.10f, 0.08f), new Vector3(0.15f, 0.56f, 0.16f), shirt, false);
            var rightArm = CreateRigPart(bodyRoot.transform, "RightArm", PrimitiveType.Cube, new Vector3(0.33f, 1.10f, 0.14f), new Vector3(0.15f, 0.56f, 0.16f), shirt, false);
            rig.LeftArm = leftArm.transform;
            rig.RightArm = rightArm.transform;

            var mount = new GameObject("WeaponMount");
            mount.transform.SetParent(bodyRoot.transform, false);
            mount.transform.localPosition = new Vector3(0.30f, 1.24f, 0.34f);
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
            if (name == "shot_sniper" || name == "shot_shotgun") duration = 0.32f;
            else if (name == "reload") duration = 0.25f;
            else if (name == "hit") duration = 0.07f;
            else if (name == "headshot") duration = 0.14f;
            else if (name == "heal") duration = 0.30f;

            int samples = Mathf.Max(256, (int)(rate * duration));
            float[] data = new float[samples];
            var rng = new System.Random(name.GetHashCode());

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                float norm = i / (float)samples;
                float env = Mathf.Pow(1f - norm, 2.2f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);

                if (name.StartsWith("shot_"))
                {
                    float freq = name == "shot_sniper" ? 95f : (name == "shot_shotgun" ? 115f : (name == "shot_smg" ? 240f : 165f));
                    float punch = Mathf.Sin(2f * Mathf.PI * freq * t * (1f - norm * 0.5f));
                    data[i] = (noise * 0.65f + punch * 0.55f) * env * 0.65f;
                }
                else if (name == "hit")
                {
                    data[i] = Mathf.Sin(2f * Mathf.PI * 1100f * t) * (1f - norm) * 0.45f;
                }
                else if (name == "headshot")
                {
                    data[i] = (Mathf.Sin(2f * Mathf.PI * 1650f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 2400f * t)) * env * 0.5f;
                }
                else if (name == "reload")
                {
                    float click = (norm < 0.18f || (norm > 0.55f && norm < 0.72f)) ? 1f : 0f;
                    data[i] = (noise * 0.4f + Mathf.Sin(2f * Mathf.PI * 620f * t) * 0.4f) * click * 0.45f;
                }
                else if (name == "heal")
                {
                    float freq = Mathf.Lerp(420f, 880f, norm);
                    data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Sin(norm * Mathf.PI) * 0.35f;
                }
                else // footstep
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
