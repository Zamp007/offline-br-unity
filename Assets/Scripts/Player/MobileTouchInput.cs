using UnityEngine;

namespace OfflineBR
{
    /// <summary>
    /// Authentic Mobile Battle Royale Multi-Touch HUD:
    /// Uses crisp procedural PNG circular buttons (Fire Right + Left Secondary Fire, Scope/ADS,
    /// Jump, Crouch, Prone, Reload, Tactical Gel Wall, Medkit, Auto-Sprint lock, Pickup & Joystick),
    /// plus upward drag-to-headshot tracking ("Puxar Capa") while holding Fire.
    /// </summary>
    public class MobileTouchInput : MonoBehaviour
    {
        public static MobileTouchInput Instance { get; private set; }

        public bool TouchEnabled { get; private set; }

        public float MoveX { get; private set; }
        public float MoveY { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool AutoRunLocked { get; private set; }
        public float LookDeltaX { get; private set; }
        public float LookDeltaY { get; private set; }
        public float FireDragUp { get; private set; }
        public bool FireHeld { get; private set; }
        public bool FireJustPressed { get; private set; }
        public bool AimToggleActive { get; private set; }

        public bool JumpPressed { get; private set; }
        public bool CrouchPressed { get; private set; }
        public bool PronePressed { get; private set; }
        public bool ReloadPressed { get; private set; }
        public bool HealPressed { get; private set; }
        public bool CoverWallPressed { get; private set; }
        public bool PickupPressed { get; private set; }

        private int _moveFingerId = -1;
        private Vector2 _moveOrigin;
        private Vector2 _moveCurrent;
        private int _lookFingerId = -1;
        private Vector2 _lastLookPos;
        private int _fireFingerId = -1;
        private bool _prevFireHeld;

        private Texture2D _whiteTex;
        private GUIStyle _badgeStyle;
        private GUIStyle _pickupStyle;

        private Rect _rFireRight, _rFireLeft, _rAds, _rJump, _rCrouch, _rProne, _rReload, _rHeal, _rCover, _rSprint, _rPickup;

        private void Awake()
        {
            Instance = this;
            TouchEnabled = Application.isMobilePlatform;

            _whiteTex = new Texture2D(1, 1);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();

            if (Application.isMobilePlatform)
            {
                Screen.orientation = ScreenOrientation.LandscapeLeft;
                Application.targetFrameRate = 60;
            }
        }

        public void ConsumeOneFrameButtons()
        {
            JumpPressed = false;
            CrouchPressed = false;
            PronePressed = false;
            ReloadPressed = false;
            HealPressed = false;
            CoverWallPressed = false;
            PickupPressed = false;
            FireJustPressed = false;
        }

        private void Update()
        {
            if (!Application.isMobilePlatform && Input.GetKeyDown(KeyCode.M))
                TouchEnabled = !TouchEnabled;

            LookDeltaX = 0f;
            LookDeltaY = 0f;
            FireDragUp = 0f;

            if (!TouchEnabled || (GameManager.Instance != null && GameManager.Instance.IsPaused))
            {
                MoveX = 0f;
                MoveY = 0f;
                SprintHeld = false;
                FireHeld = false;
                return;
            }

            UpdateButtonRects();
            ProcessMultiTouch();

            if (AutoRunLocked && _moveFingerId < 0)
            {
                MoveX = 0f;
                MoveY = 1f;
                SprintHeld = true;
            }

            FireJustPressed = FireHeld && !_prevFireHeld;
            _prevFireHeld = FireHeld;
        }

        private void UpdateButtonRects()
        {
            float w = Screen.width;
            float h = Screen.height;
            float s = Mathf.Clamp(Mathf.Min(w, h) / 720f, 0.72f, 1.85f);

            float fireSz = 112f * s;
            float btnSz = 64f * s;
            float pad = 16f * s;

            // Classic mobile BR right-hand ergonomic arc around the Fire button
            _rFireRight = new Rect(w - fireSz - 34f * s, h - fireSz - 96f * s, fireSz, fireSz);
            _rAds = new Rect(w - btnSz - pad, _rFireRight.y - btnSz - 14f * s, btnSz, btnSz);
            _rJump = new Rect(_rAds.x - btnSz - 12f * s, _rAds.y + 4f * s, btnSz, btnSz);
            _rCrouch = new Rect(_rFireRight.x - btnSz - 16f * s, _rFireRight.y + 4f * s, btnSz, btnSz);
            _rProne = new Rect(_rCrouch.x - btnSz - 10f * s, _rCrouch.y + 22f * s, btnSz, btnSz);
            _rReload = new Rect(_rFireRight.x - btnSz - 14f * s, _rFireRight.y + fireSz - btnSz + 10f * s, btnSz, btnSz);

            // Left-hand utility arc (Auto-Sprint, Left Fire, Medkit, Tactical Gel Wall)
            _rSprint = new Rect(pad + 6f * s, h - 320f * s, btnSz * 0.88f, btnSz * 0.88f);
            _rFireLeft = new Rect(pad + 8f * s, h - 248f * s, btnSz * 1.05f, btnSz * 1.05f);
            _rHeal = new Rect(pad + 86f * s, h - 246f * s, btnSz * 0.92f, btnSz * 0.92f);
            _rCover = new Rect(pad + 154f * s, h - 246f * s, btnSz * 0.92f, btnSz * 0.92f);

            _rPickup = new Rect(w * 0.5f - 125f * s, h * 0.58f, 250f * s, 44f * s);
        }

        private void ProcessMultiTouch()
        {
            float w = Screen.width;
            float h = Screen.height;
            float maxJoyRadius = Mathf.Clamp(h * 0.14f, 65f, 150f);

            bool foundMove = false;
            bool foundLook = false;
            bool foundFire = false;

            int tc = Input.touchCount;
            for (int i = 0; i < tc; i++)
            {
                Touch t = Input.GetTouch(i);
                Vector2 guiPos = new Vector2(t.position.x, h - t.position.y);

                if (t.phase == TouchPhase.Began)
                {
                    if (_rFireRight.Contains(guiPos) || _rFireLeft.Contains(guiPos))
                    {
                        _fireFingerId = t.fingerId;
                        foundFire = true;
                        continue;
                    }
                    if (_rAds.Contains(guiPos)) { AimToggleActive = !AimToggleActive; continue; }
                    if (_rJump.Contains(guiPos)) { JumpPressed = true; continue; }
                    if (_rCrouch.Contains(guiPos)) { CrouchPressed = true; AutoRunLocked = false; continue; }
                    if (_rProne.Contains(guiPos)) { PronePressed = true; AutoRunLocked = false; continue; }
                    if (_rReload.Contains(guiPos)) { ReloadPressed = true; continue; }
                    if (_rHeal.Contains(guiPos)) { HealPressed = true; AutoRunLocked = false; continue; }
                    if (_rCover.Contains(guiPos)) { CoverWallPressed = true; continue; }
                    if (_rSprint.Contains(guiPos)) { AutoRunLocked = !AutoRunLocked; continue; }

                    var gm = GameManager.Instance;
                    if (gm != null && gm.Player != null && gm.Player.NearbyLoot != null && _rPickup.Contains(guiPos))
                    {
                        PickupPressed = true;
                        continue;
                    }

                    // Left half = Virtual Joystick; Right half = Camera Aim
                    if (guiPos.x < w * 0.44f && guiPos.y > h * 0.25f && _moveFingerId < 0)
                    {
                        _moveFingerId = t.fingerId;
                        _moveOrigin = guiPos;
                        _moveCurrent = guiPos;
                        AutoRunLocked = false;
                        foundMove = true;
                    }
                    else if (guiPos.x >= w * 0.44f && guiPos.y > h * 0.12f && _lookFingerId < 0)
                    {
                        _lookFingerId = t.fingerId;
                        _lastLookPos = guiPos;
                        foundLook = true;
                    }
                }
                else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                {
                    if (t.fingerId == _fireFingerId)
                    {
                        foundFire = true;
                        // Smooth drag-aiming & upward drag-headshot ("Puxar Capa") while holding Fire!
                        LookDeltaX += t.deltaPosition.x * 0.18f;
                        LookDeltaY += t.deltaPosition.y * 0.22f;
                        if (t.deltaPosition.y > 0.5f)
                            FireDragUp += t.deltaPosition.y;
                    }
                    else if (t.fingerId == _moveFingerId)
                    {
                        foundMove = true;
                        _moveCurrent = guiPos;
                        Vector2 delta = _moveCurrent - _moveOrigin;
                        float dist = delta.magnitude;
                        if (dist > maxJoyRadius) delta = delta.normalized * maxJoyRadius;
                        MoveX = delta.x / maxJoyRadius;
                        MoveY = -delta.y / maxJoyRadius;
                        SprintHeld = (MoveY > 0.78f);
                    }
                    else if (t.fingerId == _lookFingerId)
                    {
                        foundLook = true;
                        Vector2 d = guiPos - _lastLookPos;
                        _lastLookPos = guiPos;
                        LookDeltaX += d.x * 0.24f;
                        LookDeltaY += -d.y * 0.24f;
                    }
                }
            }

            if (!foundMove) { _moveFingerId = -1; if (!AutoRunLocked) { MoveX = 0f; MoveY = 0f; SprintHeld = false; } }
            if (!foundLook) { _lookFingerId = -1; }
            if (!foundFire) { _fireFingerId = -1; FireHeld = false; } else { FireHeld = true; }
        }

        private void OnGUI()
        {
            if (!TouchEnabled) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.Player == null || !gm.Player.IsAlive || gm.MatchEnded || gm.IsPaused) return;

            if (_badgeStyle == null)
            {
                _badgeStyle = new GUIStyle(GUI.skin.label);
                _badgeStyle.alignment = TextAnchor.LowerRight;
                _badgeStyle.fontStyle = FontStyle.Bold;
                _badgeStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.height * 0.020f, 11f, 19f));
                _badgeStyle.normal.textColor = Color.white;

                _pickupStyle = new GUIStyle(_badgeStyle);
                _pickupStyle.alignment = TextAnchor.MiddleCenter;
            }

            UpdateButtonRects();

            // Draw Virtual Joystick with crisp PNG rings
            float h = Screen.height;
            float baseR = Mathf.Clamp(h * 0.11f, 54f, 115f);
            Vector2 joyCenter = _moveFingerId >= 0 ? _moveOrigin : new Vector2(baseR + 36f, h - baseR - 54f);
            Vector2 joyKnob = _moveFingerId >= 0 ? _moveCurrent : joyCenter;
            Vector2 diff = joyKnob - joyCenter;
            if (diff.magnitude > baseR) joyKnob = joyCenter + diff.normalized * baseR;

            Texture2D joyBase = ProceduralAssets.GetUiIcon("joy_base");
            Texture2D joyKnobTex = ProceduralAssets.GetUiIcon("joy_knob");
            DrawIconOrRect(new Rect(joyCenter.x - baseR, joyCenter.y - baseR, baseR * 2f, baseR * 2f), joyBase, new Color(1f, 1f, 1f, 0.72f));
            float knobR = baseR * 0.40f;
            DrawIconOrRect(new Rect(joyKnob.x - knobR, joyKnob.y - knobR, knobR * 2f, knobR * 2f), joyKnobTex, new Color(1f, 1f, 1f, 0.90f));

            // Crisp circular BR buttons
            DrawButtonIcon(_rFireRight, "btn_fire", FireHeld ? Color.white : new Color(1f, 1f, 1f, 0.88f), null);
            DrawButtonIcon(_rFireLeft, "btn_fire", FireHeld ? Color.white : new Color(1f, 1f, 1f, 0.72f), null);
            DrawButtonIcon(_rAds, "btn_scope", AimToggleActive ? new Color(0.35f, 0.88f, 1f, 1f) : new Color(1f, 1f, 1f, 0.84f), null);
            DrawButtonIcon(_rJump, "btn_jump", new Color(1f, 1f, 1f, 0.82f), null);
            DrawButtonIcon(_rCrouch, "btn_crouch", gm.Player.Stance == CharacterStance.Crouch ? new Color(1f, 0.82f, 0.25f) : new Color(1f, 1f, 1f, 0.82f), null);
            DrawButtonIcon(_rProne, "btn_prone", gm.Player.Stance == CharacterStance.Prone ? new Color(1f, 0.82f, 0.25f) : new Color(1f, 1f, 1f, 0.82f), null);
            DrawButtonIcon(_rReload, "btn_reload", new Color(1f, 1f, 1f, 0.84f), null);
            DrawButtonIcon(_rSprint, "btn_sprint", AutoRunLocked ? new Color(1f, 0.78f, 0.18f) : new Color(1f, 1f, 1f, 0.78f), null);
            DrawButtonIcon(_rHeal, "btn_medkit", new Color(1f, 1f, 1f, 0.90f), gm.Player.Medkits.ToString());
            DrawButtonIcon(_rCover, "btn_gel", new Color(1f, 1f, 1f, 0.90f), gm.Player.CoverWalls.ToString());

            if (gm.Player.NearbyLoot != null)
            {
                DrawSolidRect(_rPickup, new Color(0.92f, 0.62f, 0.10f, 0.90f));
                GUI.Label(_rPickup, "PEGAR: " + gm.Player.NearbyLoot.Label, _pickupStyle);
            }
        }

        private void DrawButtonIcon(Rect r, string iconName, Color tint, string countBadge)
        {
            Texture2D tex = ProceduralAssets.GetUiIcon(iconName);
            DrawIconOrRect(r, tex, tint);
            if (!string.IsNullOrEmpty(countBadge))
            {
                GUI.Label(new Rect(r.x, r.y, r.width - 5f, r.height - 3f), countBadge, _badgeStyle);
            }
        }

        private void DrawIconOrRect(Rect r, Texture2D tex, Color tint)
        {
            Color prev = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(r, tex != null ? tex : _whiteTex);
            GUI.color = prev;
        }

        private void DrawSolidRect(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = prev;
        }
    }
}
