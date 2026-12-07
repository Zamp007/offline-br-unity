using UnityEngine;

namespace OfflineBR
{
    /// <summary>
    /// Over-the-right-shoulder Third Person Battle Royale camera with wall collision pull-in,
    /// smooth ADS / Sniper Scope FOV zoom, and recoil kick recovery.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        public float Sensitivity = 2.2f;
        public float MinPitch = -48f;
        public float MaxPitch = 68f;
        public float NormalFov = 65f;
        public Vector3 ShoulderOffset = new Vector3(0.58f, 1.62f, 0f);
        public float CameraDistance = 3.4f;
        public float AdsDistance = 1.45f;

        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public bool IsAiming { get; private set; }

        private ThirdPersonController _target;
        private Camera _cam;
        private float _recoilPitchOffset;
        private float _recoilYawOffset;
        private float _currentDist;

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

            if (_target.IsAlive)
            {
                float sensScale = IsAiming ? 0.55f : 1.0f;
                var touch = MobileTouchInput.Instance;
                if (touch != null && touch.TouchEnabled)
                {
                    Yaw += touch.LookDeltaX * sensScale;
                    Pitch -= touch.LookDeltaY * sensScale;
                    Pitch = Mathf.Clamp(Pitch, MinPitch, MaxPitch);
                }
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Yaw += Input.GetAxis("Mouse X") * Sensitivity * sensScale;
                    Pitch -= Input.GetAxis("Mouse Y") * Sensitivity * sensScale;
                    Pitch = Mathf.Clamp(Pitch, MinPitch, MaxPitch);
                }
            }

            // Smooth recoil kickback and recovery
            Pitch = Mathf.Clamp(Pitch - _recoilPitchOffset * Time.deltaTime * 14f, MinPitch, MaxPitch);
            Yaw += _recoilYawOffset * Time.deltaTime * 10f;
            _recoilPitchOffset = Mathf.Lerp(_recoilPitchOffset, 0f, Time.deltaTime * 12f);
            _recoilYawOffset = Mathf.Lerp(_recoilYawOffset, 0f, Time.deltaTime * 12f);

            var touchIn = MobileTouchInput.Instance;
            bool touchAim = (touchIn != null && touchIn.TouchEnabled && touchIn.AimToggleActive);
            IsAiming = _target.IsAlive && (Input.GetMouseButton(1) || touchAim) && !_target.IsSprinting;

            WeaponInstance active = _target.Weapons != null ? _target.Weapons.ActiveWeapon : null;
            float targetFov = (IsAiming && active != null) ? active.Spec.AdsFov : NormalFov;
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 12f);

            float crouchDrop = _target.Stance == CharacterStance.Prone ? -0.95f : (_target.Stance == CharacterStance.Crouch ? -0.45f : 0f);
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 pivot = _target.transform.position + new Vector3(0f, ShoulderOffset.y + crouchDrop, 0f) + rot * new Vector3(ShoulderOffset.x, 0f, 0f);

            float desiredDist = IsAiming ? AdsDistance : CameraDistance;
            if (IsAiming && active != null && active.Spec.Archetype == WeaponArchetype.SniperRifle)
                desiredDist = 0.25f;

            // Pull camera forward if obstacle sits between pivot and camera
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

        public Ray GetCenterAimRay()
        {
            if (_cam == null) return new Ray(transform.position, transform.forward);
            return _cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        }
    }
}
