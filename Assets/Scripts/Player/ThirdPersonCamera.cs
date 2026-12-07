using UnityEngine;

namespace OfflineBR
{
    /// <summary>
    /// Over-the-right-shoulder Third Person Battle Royale camera with:
    /// - Wall collision pull-in
    /// - Smooth ADS / 4x Sniper Scope zoom
    /// - Authentic Mobile BR Aim System:
    ///     * Padrao (Default): Magnetic chest snap on ADS/Fire + sticky tracking + upward drag-to-headshot ("Puxar Capa")
    ///     * Mira Precisa: Hip-fire assist only, manual pinpoint ADS
    ///     * Controle Total: 100% manual
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        public float MinPitch = -48f;
        public float MaxPitch = 68f;
        public float NormalFov = 65f;
        public Vector3 ShoulderOffset = new Vector3(0.58f, 1.62f, 0f);
        public float CameraDistance = 3.4f;
        public float AdsDistance = 1.45f;

        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public bool IsAiming { get; private set; }
        public bool HasEnemyInCrosshair { get; private set; }
        public OfflineBotAI LockedTarget { get; private set; }

        private ThirdPersonController _target;
        private Camera _cam;
        private float _recoilPitchOffset;
        private float _recoilYawOffset;
        private float _currentDist;
        private bool _wasAiming;
        private float _dragHeadshotBoost;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _currentDist = CameraDistance;
        }

        public void SetTarget(ThirdPersonController target)
        {
            _target = target;
            if (_target != null)
                Yaw = _target.transform.eulerAngles.y;
            Pitch = 8f;
        }

        public void AddRecoil(float pitchKick, float yawKick)
        {
            _recoilPitchOffset += pitchKick;
            _recoilYawOffset += yawKick;
        }

        private void LateUpdate()
        {
            if (_target == null || _cam == null) return;

            float sens = PlayerProfile.Sensitivity;
            var touch = MobileTouchInput.Instance;
            bool touchAim = (touch != null && touch.TouchEnabled && touch.AimToggleActive);
            IsAiming = _target.IsAlive && (Input.GetMouseButton(1) || touchAim) && !_target.IsSprinting;

            bool firing = _target.IsAlive && (Input.GetMouseButton(0) || (touch != null && touch.TouchEnabled && touch.FireHeld));

            float rawLookX = 0f;
            float rawLookY = 0f;

            if (_target.IsAlive && (GameManager.Instance == null || !GameManager.Instance.IsPaused))
            {
                float sensScale = IsAiming ? 0.55f : 1.0f;
                if (touch != null && touch.TouchEnabled)
                {
                    rawLookX += touch.LookDeltaX * (sens / 2.2f) * sensScale;
                    rawLookY += touch.LookDeltaY * (sens / 2.2f) * sensScale;
                }
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    rawLookX += Input.GetAxis("Mouse X") * sens * sensScale;
                    rawLookY += Input.GetAxis("Mouse Y") * sens * sensScale;
                }
            }

            // Detect target inside aim cone for Red Crosshair + Aim Assist
            OfflineBotAI coneTarget = FindBestTargetInCone(11.5f, 120f);
            HasEnemyInCrosshair = (coneTarget != null);
            LockedTarget = coneTarget;

            // Slowdown sensitivity slightly when hovering over an enemy (sticky aim feel)
            AimAssistMode mode = PlayerProfile.AimMode;
            bool assistAllowed = (mode == AimAssistMode.Padrao) || (mode == AimAssistMode.MiraPrecisa && !IsAiming);
            if (assistAllowed && coneTarget != null)
            {
                rawLookX *= 0.72f;
                // Keep upward drag responsive for "Puxar Capa" (headshots)!
                if (rawLookY < 0f) rawLookY *= 0.72f;
            }

            Yaw += rawLookX;
            Pitch = Mathf.Clamp(Pitch - rawLookY, MinPitch, MaxPitch);

            // Authentic "Padrão" Magnetic Lock + Upward Drag-to-Headshot ("Puxar Capa")
            if (_target.IsAlive && assistAllowed && coneTarget != null)
            {
                bool justOpenedAds = IsAiming && !_wasAiming;
                float upwardDrag = rawLookY + (touch != null ? touch.FireDragUp * 0.25f : 0f);

                if (firing && upwardDrag > 0.45f)
                {
                    // Player dragged UP while firing -> release chest lock and pull smoothly to HeadHitbox!
                    _dragHeadshotBoost = Mathf.Clamp(_dragHeadshotBoost + Time.deltaTime * 5.5f, 0f, 1f);
                }
                else if (!firing)
                {
                    _dragHeadshotBoost = Mathf.Lerp(_dragHeadshotBoost, 0f, Time.deltaTime * 8f);
                }

                if (justOpenedAds || firing || (IsAiming && mode == AimAssistMode.Padrao))
                {
                    Vector3 aimPoint = Vector3.Lerp(coneTarget.AimTargetPosition, coneTarget.HeadTargetPosition, _dragHeadshotBoost);
                    Vector3 toPoint = aimPoint - transform.position;
                    if (toPoint.sqrMagnitude > 0.2f)
                    {
                        Quaternion desired = Quaternion.LookRotation(toPoint.normalized, Vector3.up);
                        Vector3 e = desired.eulerAngles;
                        float targetPitch = e.x > 180f ? e.x - 360f : e.x;
                        targetPitch = Mathf.Clamp(targetPitch, MinPitch, MaxPitch);

                        float snapSpeed = justOpenedAds ? 26f : (firing ? 13.5f : 7.5f);
                        Yaw = Mathf.LerpAngle(Yaw, e.y, Time.deltaTime * snapSpeed);
                        Pitch = Mathf.Lerp(Pitch, targetPitch, Time.deltaTime * snapSpeed);
                    }
                }
            }
            else
            {
                _dragHeadshotBoost = 0f;
            }

            _wasAiming = IsAiming;

            // Smooth recoil kickback and recovery
            Pitch = Mathf.Clamp(Pitch - _recoilPitchOffset * Time.deltaTime * 14f, MinPitch, MaxPitch);
            Yaw += _recoilYawOffset * Time.deltaTime * 10f;
            _recoilPitchOffset = Mathf.Lerp(_recoilPitchOffset, 0f, Time.deltaTime * 12f);
            _recoilYawOffset = Mathf.Lerp(_recoilYawOffset, 0f, Time.deltaTime * 12f);

            WeaponInstance active = _target.Weapons != null ? _target.Weapons.ActiveWeapon : null;
            float targetFov = (IsAiming && active != null) ? active.Spec.AdsFov : NormalFov;
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 12f);

            float crouchDrop = _target.Stance == CharacterStance.Prone ? -0.95f : (_target.Stance == CharacterStance.Crouch ? -0.45f : 0f);
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 pivot = _target.transform.position + new Vector3(0f, ShoulderOffset.y + crouchDrop, 0f) + rot * new Vector3(ShoulderOffset.x, 0f, 0f);

            float desiredDist = IsAiming ? AdsDistance : CameraDistance;
            if (IsAiming && active != null && active.Spec.Archetype == WeaponArchetype.AWMApex)
                desiredDist = 0.25f;

            Vector3 backDir = rot * Vector3.back;
            RaycastHit hit;
            if (Physics.SphereCast(pivot, 0.22f, backDir, out hit, desiredDist))
            {
                if (!hit.collider.transform.IsChildOf(_target.transform))
                    desiredDist = Mathf.Max(0.35f, hit.distance - 0.12f);
            }

            _currentDist = Mathf.Lerp(_currentDist, desiredDist, Time.deltaTime * 16f);
            transform.position = pivot + backDir * _currentDist;
            transform.rotation = rot;
        }

        private OfflineBotAI FindBestTargetInCone(float maxAngleDeg, float maxRange)
        {
            if (GameManager.Instance == null) return null;
            OfflineBotAI best = null;
            float bestAngle = maxAngleDeg;

            Vector3 camPos = transform.position;
            Vector3 camFwd = transform.forward;
            var list = GameManager.Instance.Combatants;

            for (int i = 0; i < list.Count; i++)
            {
                var bot = list[i] as OfflineBotAI;
                if (bot == null || !bot.IsAlive) continue;

                Vector3 toBot = bot.AimTargetPosition - camPos;
                float dist = toBot.magnitude;
                if (dist > maxRange || dist < 1.2f) continue;

                float angle = Vector3.Angle(camFwd, toBot.normalized);
                if (angle < bestAngle)
                {
                    // Verify unobstructed line of sight
                    RaycastHit hit;
                    if (Physics.Raycast(camPos, toBot.normalized, out hit, dist))
                    {
                        var hitBot = hit.collider.GetComponentInParent<OfflineBotAI>();
                        if (hitBot != bot) continue;
                    }
                    bestAngle = angle;
                    best = bot;
                }
            }
            return best;
        }

        public Ray GetCenterAimRay()
        {
            if (_cam == null) return new Ray(transform.position, transform.forward);
            return _cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        }
    }
}
