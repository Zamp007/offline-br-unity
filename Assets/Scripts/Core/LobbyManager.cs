using UnityEngine;

namespace OfflineBR
{
    public enum LobbyTab
    {
        Main = 0,
        Characters = 1,
        Arsenal = 2,
        Settings = 3
    }

    /// <summary>
    /// Interactive 3D Battle Royale Lobby:
    /// - 3D Tactical Stage with lighting, rotating pedestal, and live draggable 3D Character (Kael Male / Lyra Female)
    /// - Live 3D Weapon preview of all 8 original weapons in the character's hand
    /// - Character selector with passive skill cards
    /// - Aim Assist mode selector (Padrao / Mira Precisa / Controle Total) & Sensitivity slider
    /// - Mode selector (Battle Royale 30 / Ilha de Treino) & glowing golden INICIAR button
    /// </summary>
    public class LobbyManager : MonoBehaviour
    {
        public static LobbyManager Instance { get; private set; }

        private GameObject _stageRoot;
        private GameObject _characterHolder;
        private CharacterRig _previewRig;
        private GameObject _previewWeapon;
        private float _charYaw = 165f;
        private float _idleTime;
        private LobbyTab _tab = LobbyTab.Main;

        private Texture2D _tex;
        private GUIStyle _titleStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _btnStyle;
        private GUIStyle _startBtnStyle;

        private void Awake()
        {
            Instance = this;
            PlayerProfile.Load();

            _tex = new Texture2D(1, 1);
            _tex.SetPixel(0, 0, Color.white);
            _tex.Apply();

            if (Application.isMobilePlatform)
            {
                Screen.orientation = ScreenOrientation.LandscapeLeft;
                Application.targetFrameRate = 60;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void OpenLobby()
        {
            ClearSceneExceptCore();
            Build3DStage();
            RebuildPreviewCharacter();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void ClearSceneExceptCore()
        {
            var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                var go = roots[i];
                if (go == gameObject || go.GetComponent<AutoSceneBootstrap>() != null || go.GetComponent<Camera>() != null)
                    continue;
                Destroy(go);
            }
        }

        private void Build3DStage()
        {
            _stageRoot = new GameObject("Lobby3DStage");

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.08f, 0.11f, 0.17f);
            RenderSettings.fogStartDistance = 12f;
            RenderSettings.fogEndDistance = 42f;
            RenderSettings.ambientLight = new Color(0.45f, 0.50f, 0.62f);

            // Key sun light
            var lightGo = new GameObject("LobbyKeyLight");
            lightGo.transform.SetParent(_stageRoot.transform, false);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.94f, 0.84f);
            light.intensity = 1.35f;
            light.transform.rotation = Quaternion.Euler(35f, -32f, 0f);

            // Hangar floor + circular tactical pedestal
            Material floorMat = ProceduralAssets.GetMaterial("lobby_floor", new Color(0.11f, 0.13f, 0.18f), new Color(0.15f, 0.18f, 0.24f));
            Material pedMat = ProceduralAssets.GetMaterial("lobby_pedestal", new Color(0.18f, 0.22f, 0.29f), new Color(0.24f, 0.28f, 0.36f));
            Material ringMat = ProceduralAssets.GetMaterial("lobby_ring", new Color(0.98f, 0.62f, 0.12f), new Color(0.88f, 0.42f, 0.08f));
            Material crateMat = ProceduralAssets.GetMaterial("lobby_crate", new Color(0.22f, 0.25f, 0.30f), new Color(0.16f, 0.19f, 0.24f));

            AddStagePrim("Floor", PrimitiveType.Cube, new Vector3(0, -0.5f, 0), new Vector3(36, 1, 36), floorMat);
            AddStagePrim("Pedestal", PrimitiveType.Cylinder, new Vector3(0, 0.08f, 0), new Vector3(2.4f, 0.16f, 2.4f), pedMat);
            AddStagePrim("PedestalRing", PrimitiveType.Cylinder, new Vector3(0, 0.16f, 0), new Vector3(2.55f, 0.03f, 2.55f), ringMat);
            AddStagePrim("BackWall", PrimitiveType.Cube, new Vector3(0, 4.5f, 8.5f), new Vector3(26, 10, 0.6f), crateMat);
            AddStagePrim("PillarL", PrimitiveType.Cube, new Vector3(-4.6f, 3f, 5.2f), new Vector3(1.2f, 6.5f, 1.2f), pedMat);
            AddStagePrim("PillarR", PrimitiveType.Cube, new Vector3(4.6f, 3f, 5.2f), new Vector3(1.2f, 6.5f, 1.2f), pedMat);
            AddStagePrim("PropCrate1", PrimitiveType.Cube, new Vector3(-3.0f, 0.65f, 3.2f), new Vector3(1.5f, 1.3f, 1.4f), crateMat);
            AddStagePrim("PropCrate2", PrimitiveType.Cube, new Vector3(3.4f, 0.55f, 3.8f), new Vector3(1.8f, 1.1f, 1.2f), crateMat);

            _characterHolder = new GameObject("LobbyCharacterHolder");
            _characterHolder.transform.SetParent(_stageRoot.transform, false);
            _characterHolder.transform.position = new Vector3(0f, 0.18f, 0f);
            _characterHolder.transform.rotation = Quaternion.Euler(0f, _charYaw, 0f);

            // Position Main Camera framing character neatly in center-right
            Camera cam = Camera.main;
            if (cam == null)
            {
                var cGo = new GameObject("Main Camera");
                cGo.tag = "MainCamera";
                cam = cGo.AddComponent<Camera>();
                cGo.AddComponent<AudioListener>();
            }
            var tps = cam.GetComponent<ThirdPersonCamera>();
            if (tps != null) Destroy(tps);
            cam.fieldOfView = 44f;
            cam.transform.position = new Vector3(-0.35f, 1.55f, -3.55f);
            cam.transform.rotation = Quaternion.Euler(7f, 5f, 0f);
        }

        private void AddStagePrim(string name, PrimitiveType prim, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(prim);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_stageRoot.transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private void RebuildPreviewCharacter()
        {
            if (_characterHolder == null) return;
            for (int i = _characterHolder.transform.childCount - 1; i >= 0; i--)
                Destroy(_characterHolder.transform.GetChild(i).gameObject);

            CharacterSpec spec = PlayerProfile.GetCharacter(PlayerProfile.SelectedCharacter);
            _previewRig = ProceduralAssets.CreateCharacterRig(_characterHolder.transform, spec, true);
            if (_previewRig.VestVisual != null) _previewRig.VestVisual.SetActive(false);

            _previewWeapon = ProceduralAssets.CreateProceduralWeaponModel(PlayerProfile.LobbyWeapon, _previewRig.WeaponMount);
        }

        private void Update()
        {
            if (_characterHolder == null) return;

            // Gentle breathing animation
            _idleTime += Time.deltaTime;
            if (_previewRig != null && _previewRig.Root != null)
            {
                _previewRig.Root.localPosition = new Vector3(0f, Mathf.Sin(_idleTime * 2.2f) * 0.025f, 0f);
            }

            // Allow rotating character in 3D by dragging in the center of the screen!
            bool dragged = false;
            if (Input.touchCount == 1)
            {
                Touch t = Input.GetTouch(0);
                if (t.position.x > Screen.width * 0.28f && t.position.x < Screen.width * 0.72f && t.phase == TouchPhase.Moved)
                {
                    _charYaw -= t.deltaPosition.x * 0.45f;
                    dragged = true;
                }
            }
            else if (Input.GetMouseButton(0))
            {
                if (Input.mousePosition.x > Screen.width * 0.28f && Input.mousePosition.x < Screen.width * 0.72f)
                {
                    _charYaw -= Input.GetAxis("Mouse X") * 5.0f;
                    dragged = true;
                }
            }

            if (!dragged) _charYaw += Time.deltaTime * 9f;
            _characterHolder.transform.rotation = Quaternion.Euler(0f, _charYaw, 0f);
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null) return;
            float sc = Mathf.Clamp(Screen.height / 720f, 0.75f, 1.6f);

            _titleStyle = new GUIStyle(GUI.skin.label);
            _titleStyle.fontStyle = FontStyle.Bold;
            _titleStyle.fontSize = Mathf.RoundToInt(26 * sc);
            _titleStyle.normal.textColor = new Color(1f, 0.78f, 0.18f);

            _headerStyle = new GUIStyle(GUI.skin.label);
            _headerStyle.fontStyle = FontStyle.Bold;
            _headerStyle.fontSize = Mathf.RoundToInt(17 * sc);
            _headerStyle.normal.textColor = Color.white;

            _labelStyle = new GUIStyle(GUI.skin.label);
            _labelStyle.fontSize = Mathf.RoundToInt(14 * sc);
            _labelStyle.wordWrap = true;
            _labelStyle.normal.textColor = new Color(0.92f, 0.94f, 0.98f);

            _smallStyle = new GUIStyle(GUI.skin.label);
            _smallStyle.fontSize = Mathf.RoundToInt(12 * sc);
            _smallStyle.wordWrap = true;
            _smallStyle.normal.textColor = new Color(0.75f, 0.80f, 0.88f);

            _btnStyle = new GUIStyle(GUI.skin.button);
            _btnStyle.fontStyle = FontStyle.Bold;
            _btnStyle.fontSize = Mathf.RoundToInt(14 * sc);
            _btnStyle.normal.textColor = Color.white;

            _startBtnStyle = new GUIStyle(_btnStyle);
            _startBtnStyle.fontSize = Mathf.RoundToInt(22 * sc);
            _startBtnStyle.normal.textColor = new Color(0.10f, 0.08f, 0.04f);
        }

        private void OnGUI()
        {
            if (_stageRoot == null) return;
            EnsureStyles();

            float w = Screen.width;
            float h = Screen.height;
            float s = Mathf.Clamp(h / 720f, 0.75f, 1.6f);

            // Top Banner Bar
            DrawRect(new Rect(0, 0, w, 58f * s), new Color(0.06f, 0.08f, 0.12f, 0.88f));
            GUI.Label(new Rect(18f * s, 12f * s, 380f * s, 38f * s), "OFFLINE BR  |  ISLAND OPS", _titleStyle);

            CharacterSpec activeChar = PlayerProfile.GetCharacter(PlayerProfile.SelectedCharacter);
            WeaponSpec activeWeap = WeaponDatabase.Create(PlayerProfile.LobbyWeapon);
            GUI.Label(new Rect(w - 360f * s, 16f * s, 345f * s, 30f * s),
                activeChar.Name + " (" + activeChar.GenderLabel + ")  |  " + activeWeap.Name, _headerStyle);

            // Left Navigation Rail
            float navW = 195f * s;
            float navY = 74f * s;
            DrawNavTab(new Rect(14f * s, navY, navW, 44f * s), "LOBBY PRINCIPAL", LobbyTab.Main);
            DrawNavTab(new Rect(14f * s, navY + 52f * s, navW, 44f * s), "PERSONAGENS (M/F)", LobbyTab.Characters);
            DrawNavTab(new Rect(14f * s, navY + 104f * s, navW, 44f * s), "ARSENAL (8 ARMAS)", LobbyTab.Arsenal);
            DrawNavTab(new Rect(14f * s, navY + 156f * s, navW, 44f * s), "MIRA & CONFIG", LobbyTab.Settings);

            // Active Side Panel
            if (_tab == LobbyTab.Characters)
                DrawCharactersPanel(222f * s, navY, 315f * s, h - navY - 24f * s, s);
            else if (_tab == LobbyTab.Arsenal)
                DrawArsenalPanel(222f * s, navY, 325f * s, h - navY - 24f * s, s);
            else if (_tab == LobbyTab.Settings)
                DrawSettingsPanel(222f * s, navY, 340f * s, h - navY - 24f * s, s);
            else
                DrawMainInfoCard(14f * s, navY + 216f * s, navW + 65f * s, 155f * s, s, activeChar);

            // Bottom-Right Mode Selector + Big Golden INICIAR Button
            float rightW = 248f * s;
            float rx = w - rightW - 18f * s;
            float ry = h - 152f * s;

            DrawRect(new Rect(rx, ry, rightW, 62f * s), new Color(0.08f, 0.11f, 0.16f, 0.88f));
            string modeLabel = PlayerProfile.SelectedMatchMode == MatchMode.BattleRoyale
                ? "MODO: BATTLE ROYALE (30)"
                : "MODO: ILHA DE TREINO (8 ARMAS)";
            if (DrawColoredButton(new Rect(rx + 6f * s, ry + 8f * s, rightW - 12f * s, 46f * s), modeLabel, new Color(0.16f, 0.24f, 0.36f, 0.95f), _btnStyle))
            {
                PlayerProfile.SelectedMatchMode = (PlayerProfile.SelectedMatchMode == MatchMode.BattleRoyale)
                    ? MatchMode.TrainingIsland
                    : MatchMode.BattleRoyale;
            }

            if (DrawColoredButton(new Rect(rx, ry + 72f * s, rightW, 62f * s), "INICIAR PARTIDA", new Color(0.98f, 0.68f, 0.12f, 0.98f), _startBtnStyle))
            {
                StartMatchFromLobby();
            }

            // Hint to drag character
            GUI.Label(new Rect(w * 0.5f - 140f * s, h - 32f * s, 280f * s, 26f * s), "Arraste no centro para girar o personagem 3D", _smallStyle);
        }

        private void DrawMainInfoCard(float x, float y, float w, float h, float s, CharacterSpec c)
        {
            DrawRect(new Rect(x, y, w, h), new Color(0.07f, 0.09f, 0.14f, 0.85f));
            GUI.Label(new Rect(x + 10f * s, y + 8f * s, w - 20f * s, 24f * s), c.Name + " — " + c.RoleTitle, _headerStyle);
            GUI.Label(new Rect(x + 10f * s, y + 36f * s, w - 20f * s, 22f * s), "Passiva: " + c.PassiveName, _labelStyle);
            GUI.Label(new Rect(x + 10f * s, y + 58f * s, w - 20f * s, 48f * s), c.PassiveDescription, _smallStyle);
            GUI.Label(new Rect(x + 10f * s, y + 114f * s, w - 20f * s, 24f * s), "Mira: " + PlayerProfile.GetAimModeLabel(PlayerProfile.AimMode), _smallStyle);
        }

        private void DrawCharactersPanel(float x, float y, float w, float h, float s)
        {
            DrawRect(new Rect(x, y, w, h), new Color(0.07f, 0.09f, 0.14f, 0.90f));
            GUI.Label(new Rect(x + 12f * s, y + 10f * s, w - 24f * s, 26f * s), "ESCOLHA SEU PERSONAGEM", _headerStyle);

            CharacterId[] ids = { CharacterId.KaelMale, CharacterId.LyraFemale };
            float cy = y + 48f * s;
            for (int i = 0; i < ids.Length; i++)
            {
                var spec = PlayerProfile.GetCharacter(ids[i]);
                bool sel = (PlayerProfile.SelectedCharacter == ids[i]);
                Color bg = sel ? new Color(0.85f, 0.54f, 0.12f, 0.92f) : new Color(0.14f, 0.18f, 0.25f, 0.90f);
                DrawRect(new Rect(x + 12f * s, cy, w - 24f * s, 118f * s), bg);
                GUI.Label(new Rect(x + 22f * s, cy + 8f * s, w - 44f * s, 24f * s), spec.Name + "  (" + spec.GenderLabel + ")", _headerStyle);
                GUI.Label(new Rect(x + 22f * s, cy + 34f * s, w - 44f * s, 20f * s), spec.RoleTitle + "  |  " + spec.PassiveName, _labelStyle);
                GUI.Label(new Rect(x + 22f * s, cy + 56f * s, w - 44f * s, 54f * s), spec.PassiveDescription, _smallStyle);

                if (GUI.Button(new Rect(x + 12f * s, cy, w - 24f * s, 118f * s), "", GUIStyle.none))
                {
                    PlayerProfile.SelectedCharacter = ids[i];
                    PlayerProfile.Save();
                    RebuildPreviewCharacter();
                }
                cy += 130f * s;
            }
        }

        private void DrawArsenalPanel(float x, float y, float w, float h, float s)
        {
            DrawRect(new Rect(x, y, w, h), new Color(0.07f, 0.09f, 0.14f, 0.90f));
            GUI.Label(new Rect(x + 12f * s, y + 10f * s, w - 24f * s, 26f * s), "ARSENAL — ARMA INICIAL", _headerStyle);

            float wy = y + 42f * s;
            float rowH = Mathf.Min(42f * s, (h - 140f * s) / WeaponDatabase.AllWeapons.Length);
            for (int i = 0; i < WeaponDatabase.AllWeapons.Length; i++)
            {
                var wt = WeaponDatabase.AllWeapons[i];
                var sp = WeaponDatabase.Create(wt);
                bool sel = (PlayerProfile.LobbyWeapon == wt);
                Color bg = sel ? new Color(0.85f, 0.54f, 0.12f, 0.92f) : new Color(0.14f, 0.18f, 0.25f, 0.88f);
                if (DrawColoredButton(new Rect(x + 12f * s, wy, w - 24f * s, rowH - 4f), "[" + sp.Category + "]  " + sp.Name + "   (Dano " + (int)sp.Damage + ")", bg, _btnStyle))
                {
                    PlayerProfile.LobbyWeapon = wt;
                    PlayerProfile.Save();
                    RebuildPreviewCharacter();
                }
                wy += rowH;
            }

            // Stat bars for selected weapon
            var cur = WeaponDatabase.Create(PlayerProfile.LobbyWeapon);
            DrawStatBar(x + 14f * s, y + h - 86f * s, w - 28f * s, s, "Dano", Mathf.Clamp01(cur.Damage / 150f), new Color(0.95f, 0.35f, 0.22f));
            DrawStatBar(x + 14f * s, y + h - 58f * s, w - 28f * s, s, "Cadência", Mathf.Clamp01(cur.FireRateRpm / 950f), new Color(0.95f, 0.72f, 0.18f));
            DrawStatBar(x + 14f * s, y + h - 30f * s, w - 28f * s, s, "Alcance", Mathf.Clamp01(cur.Range / 300f), new Color(0.22f, 0.78f, 0.96f));
        }

        private void DrawSettingsPanel(float x, float y, float w, float h, float s)
        {
            DrawRect(new Rect(x, y, w, h), new Color(0.07f, 0.09f, 0.14f, 0.90f));
            GUI.Label(new Rect(x + 12f * s, y + 10f * s, w - 24f * s, 26f * s), "SISTEMA DE MIRA & SENSIBILIDADE", _headerStyle);

            GUI.Label(new Rect(x + 14f * s, y + 46f * s, w - 28f * s, 22f * s), "Precisão de Mira:", _labelStyle);
            AimAssistMode[] modes = { AimAssistMode.Padrao, AimAssistMode.MiraPrecisa, AimAssistMode.ControleTotal };
            float my = y + 74f * s;
            for (int i = 0; i < modes.Length; i++)
            {
                bool sel = (PlayerProfile.AimMode == modes[i]);
                Color bg = sel ? new Color(0.18f, 0.62f, 0.92f, 0.95f) : new Color(0.14f, 0.18f, 0.25f, 0.90f);
                if (DrawColoredButton(new Rect(x + 14f * s, my, w - 28f * s, 40f * s), PlayerProfile.GetAimModeLabel(modes[i]), bg, _btnStyle))
                {
                    PlayerProfile.AimMode = modes[i];
                    PlayerProfile.Save();
                }
                my += 46f * s;
            }

            GUI.Label(new Rect(x + 14f * s, my + 8f * s, w - 28f * s, 46f * s),
                "Dica Padrão: ao abrir mira ou atirar perto do inimigo, a mira gruda no peito. Arraste o dedo PARA CIMA atirando para puxar CAPA (Headshot)!", _smallStyle);

            GUI.Label(new Rect(x + 14f * s, my + 66f * s, w - 28f * s, 24f * s),
                "Sensibilidade Geral: " + Mathf.RoundToInt((PlayerProfile.Sensitivity / 5.5f) * 100f) + "%", _labelStyle);

            float newSens = GUI.HorizontalSlider(new Rect(x + 14f * s, my + 96f * s, w - 28f * s, 26f * s), PlayerProfile.Sensitivity, 0.6f, 5.5f);
            if (Mathf.Abs(newSens - PlayerProfile.Sensitivity) > 0.01f)
            {
                PlayerProfile.Sensitivity = newSens;
                PlayerProfile.Save();
            }
        }

        private void DrawStatBar(float x, float y, float w, float s, string label, float pct, Color col)
        {
            GUI.Label(new Rect(x, y, 80f * s, 22f * s), label, _smallStyle);
            DrawRect(new Rect(x + 84f * s, y + 5f * s, w - 84f * s, 11f * s), new Color(0.18f, 0.20f, 0.26f, 0.9f));
            DrawRect(new Rect(x + 84f * s, y + 5f * s, (w - 84f * s) * pct, 11f * s), col);
        }

        private void DrawNavTab(Rect r, string text, LobbyTab target)
        {
            bool active = (_tab == target);
            Color bg = active ? new Color(0.90f, 0.56f, 0.12f, 0.95f) : new Color(0.09f, 0.12f, 0.18f, 0.86f);
            if (DrawColoredButton(r, text, bg, _btnStyle))
                _tab = target;
        }

        private bool DrawColoredButton(Rect r, string text, Color bg, GUIStyle style)
        {
            DrawRect(r, bg);
            return GUI.Button(r, text, style);
        }

        private void DrawRect(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _tex);
            GUI.color = prev;
        }

        private void StartMatchFromLobby()
        {
            if (_stageRoot != null) Destroy(_stageRoot);
            _stageRoot = null;

            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.InitializeMatch();
            Destroy(gameObject);
        }
    }
}
