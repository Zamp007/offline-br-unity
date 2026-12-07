using UnityEngine;

namespace OfflineBR
{
    /// <summary>
    /// Full Multi-Touch Battle Royale Controls for iOS/Android:
    /// Left Virtual Joystick (walk + push-far sprint), Right Drag-to-Aim Camera,
    /// Fire, ADS/Scope toggle, Jump, Crouch, Prone, Reload, Medkit, Tactical Cover Wall & Loot Pickup.
    /// </summary>
    public class MobileTouchInput : MonoBehaviour
    {
        public static MobileTouchInput Instance { get; private set; }

        public bool TouchEnabled { get; private set; }

        // Continuous axes
        public float MoveX { get; private set; }
        public float MoveY { get; private set; }
        public bool SprintHeld { get; private set; }
        public float LookDeltaX { get; private set; }
        public float LookDeltaY { get; private set; }
        public bool FireHeld { get; private set; }
        public bool FireJustPressed { get; private set; }
        public bool AimToggleActive { get; private set; }

        // One-frame button pulses
        public bool JumpPressed { get; private set; }
        public bool CrouchPressed { get; private set; }
        public bool PronePressed { get; private set; }
        public bool ReloadPressed { get; private set; }
        public bool HealPressed { get; private set; }
        public bool CoverWallPressed { get; private set; }
        public bool PickupPressed { get; private set; }

        // Touch tracking
        private int _moveFingerId = -1;
        private Vector2 _moveOrigin;
        private Vector2 _moveCurrent;
        private int _lookFingerId = -1;
        private Vector2 _lastLookPos;
        private int _fireFingerId = -1;
        private bool _prevFireHeld;

        private Texture2D _tex;
        private GUIStyle _btnStyle;

        // Cached button rects (screen GUI coordinates: origin top-left)
        private Rect _rFire, _rAds, _rJump, _rCrouch, _rProne, _rReload, _rHeal, _rCover, _rPickup;

        private void Awake()
        {
            Instance = this;
            TouchEnabled = Application.isMobilePlatform;

            _tex = new Texture2D(1, 1);
            _tex.SetPixel(0, 0, Color.white);
            _tex.Apply();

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
            // Allow testing touch HUD on desktop with M key
            if (!Application.isMobilePlatform && Input.GetKeyDown(KeyCode.M))
                TouchEnabled = !TouchEnabled;

            LookDeltaX = 0f;
            LookDeltaY = 0f;

            if (!TouchEnabled)
            {
                MoveX = 0f;
                MoveY = 0f;
                SprintHeld = false;
                FireHeld = false;
                return;
            }

            UpdateButtonRects();
            ProcessMultiTouch();

            FireJustPressed = FireHeld && !_prevFireHeld;
            _prevFireHeld = FireHeld;
        }

        private void UpdateButtonRects()
        {
            float w = Screen.width;
            float h = Screen.height;
            float s = Mathf.Clamp(Mathf.Min(w, h) / 720f, 0.75f, 1.8f);

            float fireSz = 104f * s;
            float smSz = 62f * s;
            float pad = 16f * s;

            // Right cluster (classic mobile BR ergonomic layout)
            _rFire = new Rect(w - fireSz - 36f * s, h - fireSz - 98f * s, fireSz, fireSz);
            _rAds = new Rect(_rFire.x - smSz - 14f * s, _rFire.y - 26f * s, smSz, smSz);
            _rJump = new Rect(w - smSz - pad, _rFire.y - smSz - 16f * s, smSz, smSz);
            _rCrouch = new Rect(_rJump.x - smSz - 12f * s, _rJump.y + 8f * s, smSz, smSz);
            _rProne = new Rect(_rCrouch.x - smSz - 12f * s, _rCrouch.y + 12f * s, smSz, smSz);
            _rReload = new Rect(_rFire.x - smSz - 16f * s, _rFire.y + fireSz - smSz + 6f * s, smSz, smSz);

            // Left utility buttons above joystick
            _rHeal = new Rect(pad, h - 255f * s, smSz + 8f * s, 44f * s);
            _rCover = new Rect(pad + smSz + 18f * s, h - 255f * s, smSz + 8f * s, 44f * s);

            // Center-right pickup button
            _rPickup = new Rect(w * 0.5f - 110f * s, h * 0.58f, 220f * s, 46f * s);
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
                // Convert bottom-left Input.touch to top-left GUI coords
                Vector2 guiPos = new Vector2(t.position.x, h - t.position.y);

                if (t.phase == TouchPhase.Began)
                {
                    if (_rFire.Contains(guiPos))
                    {
                        _fireFingerId = t.fingerId;
                        foundFire = true;
                        continue;
                    }
                    if (_rAds.Contains(guiPos)) { AimToggleActive = !AimToggleActive; continue; }
                    if (_rJump.Contains(guiPos)) { JumpPressed = true; continue; }
                    if (_rCrouch.Contains(guiPos)) { CrouchPressed = true; continue; }
                    if (_rProne.Contains(guiPos)) { PronePressed = true; continue; }
                    if (_rReload.Contains(guiPos)) { ReloadPressed = true; continue; }
                    if (_rHeal.Contains(guiPos)) { HealPressed = true; continue; }
                    if (_rCover.Contains(guiPos)) { CoverWallPressed = true; continue; }

                    var gm = GameManager.Instance;
                    if (gm != null && gm.Player != null && gm.Player.NearbyLoot != null && _rPickup.Contains(guiPos))
                    {
                        PickupPressed = true;
                        continue;
                    }

                    // Left half = Virtual Joystick; Right half = Camera Look
                    if (guiPos.x < w * 0.45f && _moveFingerId < 0)
                    {
                        _moveFingerId = t.fingerId;
                        _moveOrigin = guiPos;
                        _moveCurrent = guiPos;
                        foundMove = true;
                    }
                    else if (guiPos.x >= w * 0.45f && _lookFingerId < 0)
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
                        // Allow drag-aiming while holding the Fire button!
                        LookDeltaX += t.deltaPosition.x * 0.14f;
                        LookDeltaY += t.deltaPosition.y * 0.14f;
                    }
                    else if (t.fingerId == _moveFingerId)
                    {
                        foundMove = true;
                        _moveCurrent = guiPos;
                        Vector2 delta = _moveCurrent - _moveOrigin;
                        float dist = delta.magnitude;
                        if (dist > maxJoyRadius) delta = delta.normalized * maxJoyRadius;
                        MoveX = delta.x / maxJoyRadius;
                        MoveY = -delta.y / maxJoyRadius; // GUI Y is inverted
                        SprintHeld = (MoveY > 0.80f);
                    }
                    else if (t.fingerId == _lookFingerId)
                    {
                        foundLook = true;
                        Vector2 d = guiPos - _lastLookPos;
                        _lastLookPos = guiPos;
                        LookDeltaX += d.x * 0.22f;
                        LookDeltaY += -d.y * 0.22f;
                    }
                }
            }

            if (!foundMove) { _moveFingerId = -1; MoveX = 0f; MoveY = 0f; SprintHeld = false; }
            if (!foundLook) { _lookFingerId = -1; }
            if (!foundFire) { _fireFingerId = -1; FireHeld = false; } else { FireHeld = true; }
        }

        private void OnGUI()
        {
            if (!TouchEnabled) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.Player == null || !gm.Player.IsAlive || gm.MatchEnded) return;

            if (_btnStyle == null)
            {
                _btnStyle = new GUIStyle(GUI.skin.label);
                _btnStyle.alignment = TextAnchor.MiddleCenter;
                _btnStyle.fontStyle = FontStyle.Bold;
                _btnStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.height * 0.022f, 12f, 22f));
                _btnStyle.normal.textColor = Color.white;
            }

            UpdateButtonRects();

            // Draw Virtual Joystick visual
            float h = Screen.height;
            float baseR = Mathf.Clamp(h * 0.11f, 52f, 110f);
            Vector2 joyCenter = _moveFingerId >= 0 ? _moveOrigin : new Vector2(baseR + 34f, h - baseR - 58f);
            Vector2 joyKnob = _moveFingerId >= 0 ? _moveCurrent : joyCenter;
            Vector2 diff = joyKnob - joyCenter;
            if (diff.magnitude > baseR) joyKnob = joyCenter + diff.normalized * baseR;

            DrawRect(new Rect(joyCenter.x - baseR, joyCenter.y - baseR, baseR * 2f, baseR * 2f), new Color(1f, 1f, 1f, 0.14f));
            float knobR = baseR * 0.42f;
            DrawRect(new Rect(joyKnob.x - knobR, joyKnob.y - knobR, knobR * 2f, knobR * 2f), new Color(1f, 1f, 1f, 0.42f));

            // Draw Action Buttons
            DrawTouchButton(_rFire, "ATIRAR", FireHeld ? new Color(0.95f, 0.22f, 0.16f, 0.85f) : new Color(0.85f, 0.35f, 0.12f, 0.65f));
            DrawTouchButton(_rAds, AimToggleActive ? "MIRA ON" : "MIRA", AimToggleActive ? new Color(0.20f, 0.72f, 0.98f, 0.82f) : new Color(0.10f, 0.14f, 0.20f, 0.62f));
            DrawTouchButton(_rJump, "PULAR", new Color(0.10f, 0.14f, 0.20f, 0.60f));
            DrawTouchButton(_rCrouch, "AGACHAR", new Color(0.10f, 0.14f, 0.20f, 0.60f));
            DrawTouchButton(_rProne, "DEITAR", new Color(0.10f, 0.14f, 0.20f, 0.60f));
            DrawTouchButton(_rReload, "RECAR.", new Color(0.12f, 0.16f, 0.22f, 0.65f));
            DrawTouchButton(_rHeal, "KIT (" + gm.Player.Medkits + ")", new Color(0.12f, 0.48f, 0.22f, 0.75f));
            DrawTouchButton(_rCover, "GEL (" + gm.Player.CoverWalls + ")", new Color(0.12f, 0.48f, 0.60f, 0.75f));

            if (gm.Player.NearbyLoot != null)
            {
                DrawTouchButton(_rPickup, "PEGAR " + gm.Player.NearbyLoot.Label, new Color(0.88f, 0.62f, 0.12f, 0.88f));
            }
        }

        private void DrawTouchButton(Rect r, string label, Color bg)
        {
            DrawRect(r, bg);
            GUI.Label(r, label, _btnStyle);
        }

        private void DrawRect(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _tex);
            GUI.color = prev;
        }
    }
}
