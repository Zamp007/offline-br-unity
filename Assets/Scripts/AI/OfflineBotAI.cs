using UnityEngine;

namespace OfflineBR
{
    /// <summary>
    /// Offline Battle Royale AI Bot with Male/Female stylized rigs, all 8 weapons,
    /// Safe Zone rotation, cover strafing, rival bot combat, and loot-box drop on elimination.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class OfflineBotAI : MonoBehaviour, ICombatant
    {
        public string DisplayName { get; private set; }
        public bool IsPlayer { get { return false; } }
        public bool IsAlive { get { return _health > 0f; } }
        public Vector3 Position { get { return transform.position; } }
        public Vector3 AimTargetPosition { get { return transform.position + Vector3.up * 1.18f; } }
        public Vector3 HeadTargetPosition { get { return transform.position + Vector3.up * 1.62f; } }

        private CharacterController _cc;
        private CharacterRig _rig;
        private WeaponSpec _weapon;
        private float _health = 160f;
        private float _moveSpeed = 4.5f;
        private float _verticalVel;

        private Vector3 _moveGoal;
        private float _goalTimer;
        private ICombatant _currentTarget;
        private float _scanTimer;
        private float _fireCooldown;
        private float _strafeDir = 1f;
        private float _animCycle;

        public void Initialize(string botName, int seed)
        {
            DisplayName = botName;
            _cc = GetComponent<CharacterController>();
            _cc.height = 1.80f;
            _cc.radius = 0.36f;
            _cc.center = new Vector3(0f, 0.90f, 0f);
            _cc.stepOffset = 0.45f;

            var rng = new System.Random(seed * 97 + 13);
            Color[] shirts =
            {
                new Color(0.76f, 0.20f, 0.18f),
                new Color(0.22f, 0.56f, 0.28f),
                new Color(0.74f, 0.48f, 0.14f),
                new Color(0.46f, 0.24f, 0.64f),
                new Color(0.28f, 0.34f, 0.42f)
            };
            Color[] accents =
            {
                new Color(0.96f, 0.72f, 0.18f),
                new Color(0.18f, 0.80f, 0.94f),
                new Color(0.95f, 0.32f, 0.24f)
            };

            var botSpec = new CharacterSpec
            {
                Name = botName,
                PrimaryColor = shirts[rng.Next(shirts.Length)],
                SecondaryColor = new Color(0.18f, 0.20f, 0.24f),
                AccentColor = accents[rng.Next(accents.Length)],
                HairColor = new Color(0.14f, 0.10f, 0.08f),
                IsFemale = (seed % 2 == 1)
            };

            _rig = ProceduralAssets.CreateCharacterRig(transform, botSpec, false);

            WeaponArchetype wt = WeaponDatabase.AllWeapons[rng.Next(WeaponDatabase.AllWeapons.Length)];
            _weapon = WeaponDatabase.Create(wt);
            ProceduralAssets.CreateProceduralWeaponModel(_weapon.Archetype, _rig.WeaponMount);

            _moveSpeed = 4.1f + (float)rng.NextDouble() * 1.2f;
            PickNewMoveGoal();
        }

        private void Update()
        {
            if (!IsAlive || GameManager.Instance == null || GameManager.Instance.MatchEnded) return;

            _scanTimer -= Time.deltaTime;
            if (_scanTimer <= 0f)
            {
                _scanTimer = 0.45f;
                AcquireTarget();
            }

            if (_currentTarget != null && !_currentTarget.IsAlive)
                _currentTarget = null;

            Vector3 desiredMove = Vector3.zero;
            bool outsideZone = GameManager.Instance.SafeZone != null && !GameManager.Instance.SafeZone.IsInsideSafeZone(transform.position);

            if (outsideZone)
            {
                Vector3 toSafe = GameManager.Instance.SafeZone.NextCenter - transform.position;
                toSafe.y = 0f;
                desiredMove = toSafe.normalized * (_moveSpeed * 1.2f);
            }
            else if (_currentTarget != null)
            {
                Vector3 toTarget = _currentTarget.Position - transform.position;
                toTarget.y = 0f;
                float dist = toTarget.magnitude;

                if (dist > 0.1f)
                {
                    Quaternion look = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 10f);
                }

                Vector3 right = Vector3.Cross(Vector3.up, toTarget.normalized);
                if (dist > 28f)
                    desiredMove = (toTarget.normalized * 0.8f + right * _strafeDir * 0.4f).normalized * _moveSpeed;
                else
                    desiredMove = right * (_strafeDir * _moveSpeed * 0.65f);

                _fireCooldown -= Time.deltaTime;
                if (_fireCooldown <= 0f && dist <= Mathf.Min(72f, _weapon.Range))
                {
                    TryShootAtTarget(_currentTarget, dist);
                }
            }
            else
            {
                _goalTimer -= Time.deltaTime;
                Vector3 toGoal = _moveGoal - transform.position;
                toGoal.y = 0f;
                if (toGoal.magnitude < 3.5f || _goalTimer <= 0f)
                {
                    PickNewMoveGoal();
                    toGoal = _moveGoal - transform.position;
                    toGoal.y = 0f;
                }
                if (toGoal.sqrMagnitude > 0.2f)
                {
                    desiredMove = toGoal.normalized * _moveSpeed;
                    Quaternion look = Quaternion.LookRotation(toGoal.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 6f);
                }
            }

            if (_cc.isGrounded && _verticalVel < 0f) _verticalVel = -2f;
            _verticalVel -= 20f * Time.deltaTime;
            _cc.Move((desiredMove + Vector3.up * _verticalVel) * Time.deltaTime);

            float spd = new Vector3(desiredMove.x, 0f, desiredMove.z).magnitude;
            if (spd > 0.3f)
            {
                _animCycle += Time.deltaTime * 9.5f;
                float swing = Mathf.Sin(_animCycle) * 28f;
                _rig.LeftLeg.localEulerAngles = new Vector3(swing, 0f, 0f);
                _rig.RightLeg.localEulerAngles = new Vector3(-swing, 0f, 0f);
            }
        }

        private void PickNewMoveGoal()
        {
            _goalTimer = Random.Range(4.5f, 9.5f);
            _strafeDir = Random.value > 0.5f ? 1f : -1f;

            if (GameManager.Instance != null && GameManager.Instance.SafeZone != null)
            {
                var z = GameManager.Instance.SafeZone;
                Vector2 rnd = Random.insideUnitCircle * Mathf.Max(8f, z.NextRadius * 0.85f);
                _moveGoal = new Vector3(z.NextCenter.x + rnd.x, 0f, z.NextCenter.z + rnd.y);
            }
            else
            {
                _moveGoal = transform.position + new Vector3(Random.Range(-25f, 25f), 0f, Random.Range(-25f, 25f));
            }
        }

        private void AcquireTarget()
        {
            ICombatant best = null;
            float bestDist = 68f;
            var all = GameManager.Instance.Combatants;

            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c == null || c == (ICombatant)this || !c.IsAlive) continue;
                float d = Vector3.Distance(transform.position, c.Position);
                if (d < bestDist && HasLineOfSight(c))
                {
                    bestDist = d;
                    best = c;
                }
            }
            _currentTarget = best;
        }

        private bool HasLineOfSight(ICombatant target)
        {
            Vector3 origin = transform.position + Vector3.up * 1.45f;
            Vector3 to = target.AimTargetPosition - origin;
            RaycastHit hit;
            if (Physics.Raycast(origin, to.normalized, out hit, to.magnitude))
            {
                var hitCombatant = hit.collider.GetComponentInParent<ICombatant>();
                return hitCombatant == target;
            }
            return true;
        }

        private void TryShootAtTarget(ICombatant target, float dist)
        {
            _fireCooldown = Mathf.Max(0.30f, _weapon.FireInterval * 2.2f) + Random.Range(0f, 0.20f);

            Vector3 origin = transform.position + Vector3.up * 1.38f;
            Vector3 idealDir = (target.AimTargetPosition - origin).normalized;
            float spread = target.IsPlayer ? 5.2f : 3.4f;
            Vector3 dir = (Quaternion.Euler(Random.Range(-spread, spread), Random.Range(-spread, spread), 0f) * idealDir).normalized;

            if (GameManager.Instance != null)
                GameManager.Instance.RegisterGunfire(transform.position, false);

            Vector3 endPos = origin + dir * Mathf.Min(dist + 8f, _weapon.Range);
            RaycastHit hit;
            if (Physics.Raycast(origin, dir, out hit, _weapon.Range))
            {
                if (!hit.collider.transform.IsChildOf(transform))
                {
                    endPos = hit.point;
                    var cover = hit.collider.GetComponent<DestructibleCover>();
                    if (cover != null)
                    {
                        cover.TakeDamage(_weapon.Damage * 0.6f);
                    }
                    else
                    {
                        var victim = hit.collider.GetComponentInParent<ICombatant>();
                        if (victim != null && victim.IsAlive && victim != (ICombatant)this)
                        {
                            float dmg = _weapon.Damage * (victim.IsPlayer ? 0.36f : 0.72f);
                            victim.ApplyDamage(dmg, false, this, hit.point);
                        }
                    }
                }
            }

            WeaponSystem.SpawnTracer(origin, endPos, new Color(1f, 0.55f, 0.25f));
        }

        public void ApplyDamage(float amount, bool isHeadshot, ICombatant attacker, Vector3 hitPoint)
        {
            if (!IsAlive) return;
            _health = Mathf.Max(0f, _health - amount);
            ProceduralAssets.SpawnImpactSpark(hitPoint, isHeadshot ? Color.red : new Color(1f, 0.85f, 0.2f));

            if (attacker != null && attacker.IsAlive)
                _currentTarget = attacker;

            if (_health <= 0f)
            {
                foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false;
                if (_rig != null && _rig.Root != null)
                    _rig.Root.localEulerAngles = new Vector3(-90f, 0f, 0f);
                if (GameManager.Instance != null)
                    GameManager.Instance.OnCombatantEliminated(this, attacker, isHeadshot);
                Destroy(gameObject, 4f);
            }
        }
    }
}
