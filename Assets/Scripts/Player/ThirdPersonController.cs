using UnityEngine;

namespace OfflineBR
{
    public enum CharacterStance
    {
        Stand = 0,
        Crouch = 1,
        Prone = 2
    }

    /// <summary>
    /// Third-Person Battle Royale Player Controller supporting Male (Kael) & Female (Lyra) character passives,
    /// HP + EP gradual regeneration, Vest & Helmet protection, Tactical Gel Wall, Medkits & Multi-Touch/PC input.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ThirdPersonController : MonoBehaviour, ICombatant
    {
        public float WalkSpeed = 5.4f;
        public float SprintSpeed = 8.4f;
        public float CrouchSpeed = 3.1f;
        public float ProneSpeed = 1.7f;
        public float JumpHeight = 1.35f;
        public float Gravity = -22f;

        public float MaxHealth = 200f;
        public float MaxEP = 100f;
        public float MaxArmor = 100f;

        public float Health { get; private set; }
        public float EP { get; private set; }
        public float Armor { get; private set; }
        public int HelmetLevel { get; private set; }
        public int Medkits { get; private set; }
        public int CoverWalls { get; private set; }

        public CharacterSpec CharacterInfo { get; private set; }
        public CharacterStance Stance { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsHealing { get; private set; }
        public float HealProgress { get; private set; }
        public LootPickup NearbyLoot { get; private set; }

        public WeaponSystem Weapons { get; private set; }
        public ThirdPersonCamera TpsCamera { get; private set; }
        public CharacterRig Rig { get; private set; }

        public string DisplayName { get { return CharacterInfo != null ? CharacterInfo.Name : "Você"; } }
        public bool IsPlayer { get { return true; } }
        public bool IsAlive { get { return Health > 0f; } }
        public Vector3 Position { get { return transform.position; } }
        public Vector3 AimTargetPosition { get { return transform.position + Vector3.up * (Stance == CharacterStance.Prone ? 0.35f : (Stance == CharacterStance.Crouch ? 0.9f : 1.25f)); } }

        private CharacterController _cc;
        private AudioSource _audio;
        private Vector3 _velocity;
        private float _animCycle;
        private float _footstepTimer;
        private float _healTimer;
        private float _epTickTimer;

        private void Awake()
        {
            PlayerProfile.Load();
            CharacterInfo = PlayerProfile.GetCharacter(PlayerProfile.SelectedCharacter);

            _cc = GetComponent<CharacterController>();
            _cc.height = 1.80f;
            _cc.radius = 0.36f;
            _cc.center = new Vector3(0f, 0.90f, 0f);
            _cc.stepOffset = 0.45f;

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.spatialBlend = 0f;

            Health = MaxHealth;
            EP = 60f;
            Armor = CharacterInfo.Id == CharacterId.KaelMale ? 65f : 50f;
            HelmetLevel = 1;
            Medkits = 2;
            CoverWalls = 3;
            Stance = CharacterStance.Stand;

            Rig = ProceduralAssets.CreateCharacterRig(transform, CharacterInfo, true);

            Weapons = gameObject.AddComponent<WeaponSystem>();
            Weapons.Initialize(this, Rig.WeaponMount, CharacterInfo.ReloadMultiplier);

            // Equip player's lobby favorite weapon + Desert-Eagle X sidearm!
            Weapons.EquipOrPickupWeapon(PlayerProfile.LobbyWeapon);
            if (PlayerProfile.LobbyWeapon != WeaponArchetype.DesertEagleX)
                Weapons.EquipOrPickupWeapon(WeaponArchetype.DesertEagleX);
            Weapons.SelectSlot(0);
        }

        public void SetCamera(ThirdPersonCamera cam)
        {
            TpsCamera = cam;
        }

        private void Update()
        {
            if (!IsAlive) return;
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

            HandleStanceInput();
            HandleMovement();
            HandleUtilityActions();
            UpdateEpRegen();
            UpdateLootPrompt();
            UpdateProceduralAnimation();

            if (Rig != null)
            {
                if (Rig.VestVisual != null) Rig.VestVisual.SetActive(Armor > 0f);
                if (Rig.HelmetVisual != null) Rig.HelmetVisual.SetActive(HelmetLevel > 0);
            }
        }

        private void LateUpdate()
        {
            var touch = MobileTouchInput.Instance;
            if (touch != null) touch.ConsumeOneFrameButtons();
        }

        private void UpdateEpRegen()
        {
            if (EP > 0f && Health < MaxHealth)
            {
                _epTickTimer += Time.deltaTime;
                if (_epTickTimer >= 1f)
                {
                    _epTickTimer = 0f;
                    float transfer = Mathf.Min(2f, Mathf.Min(EP, MaxHealth - Health));
                    EP -= transfer;
                    Health += transfer;
                }
            }
        }

        private void HandleStanceInput()
        {
            var touch = MobileTouchInput.Instance;
            bool crouchBtn = Input.GetKeyDown(KeyCode.C) || (touch != null && touch.CrouchPressed);
            bool proneBtn = Input.GetKeyDown(KeyCode.Z) || (touch != null && touch.PronePressed);

            if (crouchBtn)
            {
                Stance = (Stance == CharacterStance.Crouch) ? CharacterStance.Stand : CharacterStance.Crouch;
                ApplyStanceCollider();
            }
            else if (proneBtn)
            {
                Stance = (Stance == CharacterStance.Prone) ? CharacterStance.Stand : CharacterStance.Prone;
                ApplyStanceCollider();
            }
        }

        private void ApplyStanceCollider()
        {
            if (Stance == CharacterStance.Stand)
            {
                _cc.height = 1.80f;
                _cc.center = new Vector3(0f, 0.90f, 0f);
            }
            else if (Stance == CharacterStance.Crouch)
            {
                _cc.height = 1.25f;
                _cc.center = new Vector3(0f, 0.625f, 0f);
            }
            else
            {
                _cc.height = 0.65f;
                _cc.center = new Vector3(0f, 0.325f, 0f);
            }
        }

        private void HandleMovement()
        {
            var touch = MobileTouchInput.Instance;
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            if (touch != null && touch.TouchEnabled && (Mathf.Abs(touch.MoveX) > 0.05f || Mathf.Abs(touch.MoveY) > 0.05f))
            {
                h = touch.MoveX;
                v = touch.MoveY;
            }
            Vector3 inputDir = new Vector3(h, 0f, v);
            if (inputDir.sqrMagnitude > 1f) inputDir.Normalize();

            float camYaw = TpsCamera != null ? TpsCamera.Yaw : transform.eulerAngles.y;
            Quaternion yawRot = Quaternion.Euler(0f, camYaw, 0f);
            Vector3 moveDir = yawRot * inputDir;

            bool sprintInput = Input.GetKey(KeyCode.LeftShift) || (touch != null && touch.SprintHeld);
            bool wantsSprint = sprintInput && v > 0.1f && !IsHealing && (TpsCamera == null || !TpsCamera.IsAiming);
            if (wantsSprint && Stance != CharacterStance.Stand)
            {
                Stance = CharacterStance.Stand;
                ApplyStanceCollider();
            }
            IsSprinting = wantsSprint && moveDir.sqrMagnitude > 0.01f;

            float speed = WalkSpeed;
            if (IsSprinting) speed = SprintSpeed * CharacterInfo.SpeedMultiplier;
            else if (Stance == CharacterStance.Crouch) speed = CrouchSpeed;
            else if (Stance == CharacterStance.Prone) speed = ProneSpeed;
            if (TpsCamera != null && TpsCamera.IsAiming) speed *= 0.68f;
            if (IsHealing) speed *= 0.45f;

            bool firingNow = Input.GetMouseButton(0) || (touch != null && touch.FireHeld);
            if (moveDir.sqrMagnitude > 0.01f || (TpsCamera != null && TpsCamera.IsAiming) || firingNow)
            {
                Quaternion targetRot = Quaternion.Euler(0f, camYaw, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 15f);
            }

            if (_cc.isGrounded)
            {
                if (_velocity.y < 0f) _velocity.y = -2f;
                bool jumpBtn = Input.GetKeyDown(KeyCode.Space) || (touch != null && touch.JumpPressed);
                if (jumpBtn && Stance != CharacterStance.Prone)
                {
                    if (Stance == CharacterStance.Crouch) { Stance = CharacterStance.Stand; ApplyStanceCollider(); }
                    _velocity.y = Mathf.Sqrt(JumpHeight * -2f * Gravity);
                    CancelHeal();
                }
            }

            _velocity.y += Gravity * Time.deltaTime;
            Vector3 finalMove = moveDir * speed + Vector3.up * _velocity.y;
            _cc.Move(finalMove * Time.deltaTime);

            if (GameManager.Instance != null && GameManager.Instance.Map != null)
            {
                float lim = GameManager.Instance.Map.MapHalfSize + 10f;
                Vector3 p = transform.position;
                p.x = Mathf.Clamp(p.x, -lim, lim);
                p.z = Mathf.Clamp(p.z, -lim, lim);
                transform.position = p;
            }

            if (_cc.isGrounded && moveDir.sqrMagnitude > 0.1f)
            {
                _footstepTimer -= Time.deltaTime;
                if (_footstepTimer <= 0f)
                {
                    _footstepTimer = IsSprinting ? 0.27f : 0.43f;
                    PlaySfx("footstep", 0.32f);
                }
            }
        }

        private void HandleUtilityActions()
        {
            var touch = MobileTouchInput.Instance;
            bool healBtn = Input.GetKeyDown(KeyCode.H) || Input.GetKeyDown(KeyCode.Alpha4) || (touch != null && touch.HealPressed);
            float healDur = 3.0f * CharacterInfo.HealMultiplier;

            if (healBtn && !IsHealing && Medkits > 0 && Health < MaxHealth)
            {
                IsHealing = true;
                _healTimer = healDur;
                HealProgress = 0f;
                PlaySfx("heal", 0.6f);
            }

            if (IsHealing)
            {
                bool firing = Input.GetMouseButton(0) || (touch != null && touch.FireHeld);
                if (firing || IsSprinting)
                {
                    CancelHeal();
                }
                else
                {
                    _healTimer -= Time.deltaTime;
                    HealProgress = 1f - Mathf.Clamp01(_healTimer / Mathf.Max(0.2f, healDur));
                    if (_healTimer <= 0f)
                    {
                        Medkits--;
                        Health = Mathf.Min(MaxHealth, Health + 75f);
                        EP = Mathf.Min(MaxEP, EP + 20f);
                        IsHealing = false;
                        HealProgress = 0f;
                    }
                }
            }

            if ((Input.GetKeyDown(KeyCode.G) || (touch != null && touch.CoverWallPressed)) && CoverWalls > 0)
            {
                DeployTacticalCoverWall();
            }

            if ((Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F) || (touch != null && touch.PickupPressed)) && NearbyLoot != null)
            {
                PickupLoot(NearbyLoot);
            }
        }

        private void CancelHeal()
        {
            IsHealing = false;
            HealProgress = 0f;
        }

        private void DeployTacticalCoverWall()
        {
            CoverWalls--;
            Vector3 forward = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
            Vector3 spawnPos = transform.position + forward * 3.0f + Vector3.up * 1.15f;

            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "TacticalCoverWall";
            wall.transform.position = spawnPos;
            wall.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            wall.transform.localScale = new Vector3(3.6f, 2.3f, 0.36f);
            wall.GetComponent<Renderer>().sharedMaterial = ProceduralAssets.GetMaterial(
                "tactical_wall_v2",
                new Color(0.18f, 0.78f, 0.94f),
                new Color(0.28f, 0.88f, 1.0f));

            var destr = wall.AddComponent<DestructibleCover>();
            destr.Health = 380f;
            PlaySfx("reload", 0.75f);
        }

        private void UpdateLootPrompt()
        {
            if (GameManager.Instance == null || GameManager.Instance.Loot == null) return;
            NearbyLoot = GameManager.Instance.Loot.FindNearestPickup(transform.position, 2.9f);
        }

        private void PickupLoot(LootPickup pickup)
        {
            if (pickup.Kind == LootKind.Weapon)
                Weapons.EquipOrPickupWeapon(pickup.WeaponType);
            else if (pickup.Kind == LootKind.Ammo)
                Weapons.AddReserveAmmoToActive(pickup.Amount);
            else if (pickup.Kind == LootKind.Medkit)
                Medkits += pickup.Amount;
            else if (pickup.Kind == LootKind.ArmorVest)
                Armor = Mathf.Min(MaxArmor, Armor + pickup.Amount);
            else if (pickup.Kind == LootKind.Helmet)
                HelmetLevel = Mathf.Min(3, HelmetLevel + pickup.Amount);
            else if (pickup.Kind == LootKind.CoverWall)
                CoverWalls += pickup.Amount;

            GameManager.Instance.Loot.ConsumePickup(pickup);
            NearbyLoot = null;
            PlaySfx("reload", 0.5f);
        }

        private void UpdateProceduralAnimation()
        {
            if (Rig == null || Rig.Root == null) return;

            float horizSpeed = new Vector3(_cc.velocity.x, 0f, _cc.velocity.z).magnitude;
            if (horizSpeed > 0.25f)
                _animCycle += Time.deltaTime * (IsSprinting ? 14f : 9f);
            else
                _animCycle = Mathf.Lerp(_animCycle, 0f, Time.deltaTime * 8f);

            float swing = Mathf.Sin(_animCycle) * (horizSpeed > 0.25f ? 32f : 0f);
            Rig.LeftLeg.localEulerAngles = new Vector3(swing, 0f, 0f);
            Rig.RightLeg.localEulerAngles = new Vector3(-swing, 0f, 0f);

            if (Stance == CharacterStance.Prone)
            {
                Rig.Root.localPosition = new Vector3(0f, 0.28f, 0f);
                Rig.Root.localEulerAngles = new Vector3(80f, 0f, 0f);
            }
            else if (Stance == CharacterStance.Crouch)
            {
                Rig.Root.localPosition = new Vector3(0f, -0.35f, 0f);
                Rig.Root.localEulerAngles = Vector3.zero;
            }
            else
            {
                Rig.Root.localPosition = Vector3.zero;
                Rig.Root.localEulerAngles = Vector3.zero;
            }
        }

        public void ApplyDamage(float amount, bool isHeadshot, ICombatant attacker, Vector3 hitPoint)
        {
            if (!IsAlive) return;

            float finalDmg = amount;
            if (isHeadshot && HelmetLevel > 0)
            {
                finalDmg *= (1f - HelmetLevel * 0.14f);
            }
            else if (Armor > 0f && attacker != null)
            {
                float absorbed = Mathf.Min(Armor, finalDmg * 0.45f);
                Armor -= absorbed;
                finalDmg -= absorbed;
            }

            Health = Mathf.Max(0f, Health - finalDmg);

            if (Health <= 0f)
            {
                if (Rig != null && Rig.Root != null)
                    Rig.Root.localEulerAngles = new Vector3(-90f, 0f, 0f);
                if (GameManager.Instance != null)
                    GameManager.Instance.OnCombatantEliminated(this, attacker, isHeadshot);
            }
        }

        public void PlaySfx(string key, float volume = 0.7f)
        {
            if (_audio == null) return;
            AudioClip clip = ProceduralAssets.GetSfx(key);
            if (clip != null) _audio.PlayOneShot(clip, volume);
        }
    }

    public class DestructibleCover : MonoBehaviour
    {
        public float Health = 380f;
        public void TakeDamage(float dmg)
        {
            Health -= dmg;
            if (Health <= 0f) Destroy(gameObject);
        }
    }
}
