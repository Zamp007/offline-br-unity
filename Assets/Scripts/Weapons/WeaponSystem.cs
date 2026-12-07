using UnityEngine;

namespace OfflineBR
{
    /// <summary>
    /// 3-Slot Weapon Inventory supporting all 8 stylized legal weapons, Lyra reload speed bonus,
    /// muzzle flash VFX, explosive barrel detonation, headshot 2.5x-3.0x, and mobile+PC controls.
    /// </summary>
    public class WeaponSystem : MonoBehaviour
    {
        public readonly WeaponInstance[] Slots = new WeaponInstance[3];
        public int ActiveSlot { get; private set; }
        public bool IsReloading { get; private set; }
        public float ReloadProgress { get; private set; }
        public float CurrentSpreadDegrees { get; private set; }

        public WeaponInstance ActiveWeapon { get { return Slots[ActiveSlot]; } }

        private ThirdPersonController _owner;
        private Transform _weaponMount;
        private GameObject _currentModel;
        private Transform _muzzlePoint;
        private float _reloadMult = 1f;
        private float _nextFireTime;
        private float _reloadTimer;

        public void Initialize(ThirdPersonController owner, Transform mount, float reloadMultiplier)
        {
            _owner = owner;
            _weaponMount = mount;
            _reloadMult = Mathf.Clamp(reloadMultiplier, 0.5f, 1.5f);
        }

        public void EquipOrPickupWeapon(WeaponArchetype archetype)
        {
            var spec = WeaponDatabase.Create(archetype);

            for (int i = 0; i < Slots.Length; i++)
            {
                if (Slots[i] != null && Slots[i].Spec.Archetype == archetype)
                {
                    Slots[i].ReserveAmmo += spec.MagazineSize * 2;
                    return;
                }
            }

            int targetSlot = (archetype == WeaponArchetype.DesertEagleX) ? 2 : -1;
            if (targetSlot < 0)
            {
                if (Slots[0] == null) targetSlot = 0;
                else if (Slots[1] == null) targetSlot = 1;
                else targetSlot = (ActiveSlot < 2) ? ActiveSlot : 0;
            }

            Slots[targetSlot] = new WeaponInstance(spec);
            SelectSlot(targetSlot);
        }

        public void AddReserveAmmoToActive(int amount)
        {
            if (ActiveWeapon != null)
                ActiveWeapon.ReserveAmmo += amount;
        }

        public void SelectSlot(int index)
        {
            if (index < 0 || index >= Slots.Length || Slots[index] == null) return;
            if (index == ActiveSlot && _currentModel != null)
            {
                // Tapping already-active weapon reloads if mag not full
                if (!IsReloading && Slots[index].AmmoInMag < Slots[index].Spec.MagazineSize && Slots[index].ReserveAmmo > 0)
                    StartReload();
                return;
            }
            ActiveSlot = index;
            IsReloading = false;
            ReloadProgress = 0f;
            RebuildWeaponVisual();
        }

        private void RebuildWeaponVisual()
        {
            if (_currentModel != null) Destroy(_currentModel);
            _muzzlePoint = null;
            if (ActiveWeapon == null || _weaponMount == null) return;

            _currentModel = ProceduralAssets.CreateProceduralWeaponModel(ActiveWeapon.Spec.Archetype, _weaponMount);
            _muzzlePoint = _currentModel.transform.Find("MuzzlePoint");
        }

        private void Update()
        {
            if (_owner == null || !_owner.IsAlive) return;
            if (GameManager.Instance != null && (GameManager.Instance.MatchEnded || GameManager.Instance.IsPaused)) return;

            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectSlot(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectSlot(1);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) SelectSlot(2);

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.05f)
            {
                int dir = scroll > 0f ? 1 : -1;
                for (int step = 1; step <= 3; step++)
                {
                    int candidate = (ActiveSlot + dir * step + 3) % 3;
                    if (Slots[candidate] != null) { SelectSlot(candidate); break; }
                }
            }

            var w = ActiveWeapon;
            if (w == null) return;

            bool ads = _owner.TpsCamera != null && _owner.TpsCamera.IsAiming;
            float baseSpread = ads ? w.Spec.AdsSpreadDegrees : w.Spec.HipSpreadDegrees;
            if (_owner.Stance == CharacterStance.Crouch) baseSpread *= 0.8f;
            else if (_owner.Stance == CharacterStance.Prone) baseSpread *= 0.6f;
            CurrentSpreadDegrees = Mathf.Lerp(CurrentSpreadDegrees, baseSpread, Time.deltaTime * 10f);

            float actualReloadTime = Mathf.Max(0.2f, w.Spec.ReloadTime * _reloadMult);
            if (IsReloading)
            {
                _reloadTimer -= Time.deltaTime;
                ReloadProgress = 1f - Mathf.Clamp01(_reloadTimer / actualReloadTime);
                if (_reloadTimer <= 0f)
                {
                    int needed = w.Spec.MagazineSize - w.AmmoInMag;
                    int take = Mathf.Min(needed, w.ReserveAmmo);
                    w.AmmoInMag += take;
                    w.ReserveAmmo -= take;
                    IsReloading = false;
                    ReloadProgress = 0f;
                }
                return;
            }

            var touch = MobileTouchInput.Instance;
            bool reloadBtn = Input.GetKeyDown(KeyCode.R) || (touch != null && touch.ReloadPressed);
            if (reloadBtn && w.AmmoInMag < w.Spec.MagazineSize && w.ReserveAmmo > 0)
            {
                StartReload();
                return;
            }

            bool desktopFire = (Cursor.lockState == CursorLockMode.Locked) && (w.Spec.IsAutomatic ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0));
            bool touchFire = (touch != null && touch.TouchEnabled) && (w.Spec.IsAutomatic ? touch.FireHeld : touch.FireJustPressed);
            if ((desktopFire || touchFire) && Time.time >= _nextFireTime)
            {
                if (w.AmmoInMag > 0)
                    FireWeapon(w);
                else if (w.ReserveAmmo > 0)
                    StartReload();
            }
        }

        private void StartReload()
        {
            if (ActiveWeapon == null) return;
            IsReloading = true;
            _reloadTimer = ActiveWeapon.Spec.ReloadTime * _reloadMult;
            ReloadProgress = 0f;
            _owner.PlaySfx("reload", 0.7f);
        }

        private void FireWeapon(WeaponInstance w)
        {
            _nextFireTime = Time.time + w.Spec.FireInterval;
            w.AmmoInMag--;
            _owner.PlaySfx(w.Spec.SfxKey, 0.75f);

            if (GameManager.Instance != null)
                GameManager.Instance.RegisterGunfire(_owner.Position, true);

            Ray centerRay = _owner.TpsCamera != null
                ? _owner.TpsCamera.GetCenterAimRay()
                : new Ray(_owner.Position + Vector3.up * 1.5f, _owner.transform.forward);

            Vector3 muzzlePos = _muzzlePoint != null ? _muzzlePoint.position : (_owner.Position + Vector3.up * 1.3f);
            ProceduralAssets.SpawnMuzzleFlash(muzzlePos, centerRay.direction);

            for (int pellet = 0; pellet < w.Spec.PelletsPerShot; pellet++)
            {
                Vector3 dir = ApplySpread(centerRay.direction, CurrentSpreadDegrees);
                Vector3 endPos = centerRay.origin + dir * w.Spec.Range;

                RaycastHit[] hits = Physics.RaycastAll(centerRay.origin, dir, w.Spec.Range);
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

                for (int i = 0; i < hits.Length; i++)
                {
                    var hit = hits[i];
                    if (hit.collider.transform.IsChildOf(_owner.transform)) continue;

                    endPos = hit.point;

                    var barrel = hit.collider.GetComponent<ExplosiveBarrel>();
                    if (barrel != null)
                    {
                        barrel.TakeDamage(w.Spec.Damage, _owner);
                        break;
                    }

                    var cover = hit.collider.GetComponent<DestructibleCover>();
                    if (cover != null)
                    {
                        cover.TakeDamage(w.Spec.Damage);
                        ProceduralAssets.SpawnImpactSpark(hit.point, new Color(0.25f, 0.85f, 1f));
                        break;
                    }

                    var targetBot = hit.collider.GetComponentInParent<OfflineBotAI>();
                    if (targetBot != null && targetBot.IsAlive)
                    {
                        bool isHeadshot = hit.collider.name == "HeadHitbox";
                        float dmg = w.Spec.Damage * (isHeadshot ? w.Spec.HeadshotMultiplier : 1f);
                        targetBot.ApplyDamage(dmg, isHeadshot, _owner, hit.point);
                        if (GameManager.Instance != null)
                            GameManager.Instance.RegisterPlayerHit(hit.point, Mathf.RoundToInt(dmg), isHeadshot);
                    }
                    break;
                }

                SpawnTracer(muzzlePos, endPos, new Color(1f, 0.92f, 0.45f));
            }

            CurrentSpreadDegrees = Mathf.Min(10.5f, CurrentSpreadDegrees + w.Spec.RecoilPitch * 0.72f);
            if (_owner.TpsCamera != null)
            {
                float yawKick = Random.Range(-w.Spec.RecoilYaw, w.Spec.RecoilYaw);
                _owner.TpsCamera.AddRecoil(w.Spec.RecoilPitch, yawKick);
            }

            if (w.AmmoInMag == 0 && w.ReserveAmmo > 0)
                StartReload();
        }

        private static Vector3 ApplySpread(Vector3 dir, float spreadDegrees)
        {
            if (spreadDegrees <= 0.01f) return dir.normalized;
            float rx = Random.Range(-spreadDegrees, spreadDegrees);
            float ry = Random.Range(-spreadDegrees, spreadDegrees);
            return (Quaternion.Euler(rx, ry, 0f) * dir).normalized;
        }

        public static void SpawnTracer(Vector3 start, Vector3 end, Color color)
        {
            var go = new GameObject("BulletTracer");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            lr.startWidth = 0.035f;
            lr.endWidth = 0.015f;
            lr.material = ProceduralAssets.GetMaterial("tracer_mat_v2", color, color, 0f, 0f, true);
            lr.startColor = color;
            lr.endColor = new Color(color.r, color.g, color.b, 0.1f);
            Destroy(go, 0.06f);
        }
    }
}
