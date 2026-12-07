using UnityEngine;

namespace OfflineBR
{
    /// <summary>
    /// Multi-stage shrinking Battle Royale Safe Zone with translucent visual barrier and progressive tick damage.
    /// </summary>
    public class SafeZoneController : MonoBehaviour
    {
        public Vector3 CurrentCenter { get; private set; }
        public float CurrentRadius { get; private set; }
        public Vector3 NextCenter { get; private set; }
        public float NextRadius { get; private set; }
        public int Stage { get; private set; }
        public bool IsShrinking { get; private set; }
        public float PhaseTimeRemaining { get; private set; }

        private Transform _wallVisual;
        private float _shrinkStartRadius;
        private Vector3 _shrinkStartCenter;
        private float _phaseDuration;
        private float _damageTickTimer;

        private readonly float[] _stageRadii = { 135f, 85f, 48f, 22f, 5f };
        private readonly float[] _waitDurations = { 28f, 24f, 20f, 16f, 14f };
        private readonly float[] _shrinkDurations = { 26f, 22f, 18f, 15f, 14f };
        private readonly float[] _damagePerSecond = { 3f, 6f, 11f, 18f, 28f };

        public void Initialize(float initialRadius)
        {
            CurrentCenter = Vector3.zero;
            CurrentRadius = initialRadius;
            Stage = 0;
            BuildBarrierVisual();
            PickNextZone();
            StartWaitPhase();
        }

        private void BuildBarrierVisual()
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wall.name = "SafeZoneBarrier";
            Destroy(wall.GetComponent<Collider>());
            wall.transform.SetParent(transform, false);
            var mat = ProceduralAssets.GetMaterial(
                "safezone_wall",
                new Color(0.12f, 0.56f, 0.98f, 0.16f),
                new Color(0.18f, 0.72f, 1.0f, 0.16f),
                0.8f, 0f, true);
            wall.GetComponent<Renderer>().sharedMaterial = mat;
            _wallVisual = wall.transform;
            UpdateVisual();
        }

        private void PickNextZone()
        {
            float targetR = _stageRadii[Mathf.Clamp(Stage, 0, _stageRadii.Length - 1)];
            float maxOffset = Mathf.Max(0f, (CurrentRadius - targetR) * 0.45f);
            Vector2 rnd = Random.insideUnitCircle * maxOffset;
            NextCenter = new Vector3(CurrentCenter.x + rnd.x, 0f, CurrentCenter.z + rnd.y);
            NextRadius = targetR;
        }

        private void StartWaitPhase()
        {
            IsShrinking = false;
            _phaseDuration = _waitDurations[Mathf.Clamp(Stage, 0, _waitDurations.Length - 1)];
            PhaseTimeRemaining = _phaseDuration;
        }

        private void StartShrinkPhase()
        {
            IsShrinking = true;
            _shrinkStartCenter = CurrentCenter;
            _shrinkStartRadius = CurrentRadius;
            _phaseDuration = _shrinkDurations[Mathf.Clamp(Stage, 0, _shrinkDurations.Length - 1)];
            PhaseTimeRemaining = _phaseDuration;
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.MatchEnded) return;

            PhaseTimeRemaining -= Time.deltaTime;

            if (IsShrinking)
            {
                float t = 1f - Mathf.Clamp01(PhaseTimeRemaining / Mathf.Max(0.1f, _phaseDuration));
                CurrentCenter = Vector3.Lerp(_shrinkStartCenter, NextCenter, t);
                CurrentRadius = Mathf.Lerp(_shrinkStartRadius, NextRadius, t);
                UpdateVisual();

                if (PhaseTimeRemaining <= 0f)
                {
                    CurrentCenter = NextCenter;
                    CurrentRadius = NextRadius;
                    if (Stage < _stageRadii.Length - 1)
                    {
                        Stage++;
                        PickNextZone();
                        StartWaitPhase();
                    }
                    else
                    {
                        IsShrinking = false;
                        PhaseTimeRemaining = 0f;
                    }
                }
            }
            else if (PhaseTimeRemaining <= 0f && CurrentRadius > _stageRadii[_stageRadii.Length - 1] + 0.1f)
            {
                StartShrinkPhase();
            }

            // Apply outside-zone damage every 1 second
            _damageTickTimer += Time.deltaTime;
            if (_damageTickTimer >= 1f)
            {
                _damageTickTimer = 0f;
                float dps = _damagePerSecond[Mathf.Clamp(Stage, 0, _damagePerSecond.Length - 1)];
                var list = GameManager.Instance.Combatants;
                for (int i = 0; i < list.Count; i++)
                {
                    var c = list[i];
                    if (c == null || !c.IsAlive) continue;
                    if (!IsInsideSafeZone(c.Position))
                    {
                        c.ApplyDamage(dps, false, null, c.Position);
                    }
                }
            }
        }

        private void UpdateVisual()
        {
            if (_wallVisual == null) return;
            _wallVisual.position = new Vector3(CurrentCenter.x, 38f, CurrentCenter.z);
            _wallVisual.localScale = new Vector3(CurrentRadius * 2f, 40f, CurrentRadius * 2f);
        }

        public bool IsInsideSafeZone(Vector3 pos)
        {
            float dx = pos.x - CurrentCenter.x;
            float dz = pos.z - CurrentCenter.z;
            return (dx * dx + dz * dz) <= (CurrentRadius * CurrentRadius);
        }
    }
}
