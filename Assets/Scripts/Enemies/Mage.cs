using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace DungeonSurvivor.Enemies
{
    public class Mage : Boss
    {
        [SerializeField] private MageConfig config;

        protected override EnemyConfig BaseConfig => config;
        protected override BossConfig Config => config;

        private const string LightRayAction = "LightRay";
        private const string BarrageRayAction = "BarrageRay";
        private const string RayUpAction = "RayUp";
        private const string MarkRainAction = "MarkRain";
        private const string RainFallAction = "RainFall";
        private const string VanishAction = "Vanish";
        private const string AppearAction = "Appear";

        private Vector3 aimPoint;

        private DSBeam lightRay;
        private float lightRayTimeLeft;
        private float lightRayTickTimer;

        private readonly List<Vector3> rainSpots = new List<Vector3>();

        private float closeTimer;
        private float teleportCooldownTimer;
        private bool appearPending;

        private bool halfHealthReached;
        private bool halfHealthRoarPending;

        private Renderer[] modelRenderers;

        protected override void Awake()
        {
            base.Awake();
            modelRenderers = GetComponentsInChildren<Renderer>();
        }

        protected override void TickBoss(float deltaTime)
        {
            TickAim(deltaTime);
            TickLightRay(deltaTime);

            if (appearPending && !IsInAttack)
            {
                appearPending = false;
                StartAttack(config.teleportIn);
                return;
            }

            if (!halfHealthReached && HealthFraction <= config.halfHealthFraction)
            {
                halfHealthReached = true;
                halfHealthRoarPending = true;
            }

            if (halfHealthRoarPending && !IsInAttack)
            {
                halfHealthRoarPending = false;
                StartAttack(config.halfHealthRoar);
                return;
            }

            TickTeleportCheck(deltaTime);

            if (!IsInAttack)
            {
                FacePlayer(config.turnSpeed, deltaTime);
            }
        }

        protected override void OnAction(string action, BossHit hit)
        {
            switch (action)
            {
                case LightRayAction: StartLightRay(hit.lastsFor); break;
                case BarrageRayAction: FireBarrageRay(hit); break;
                case RayUpAction: FireRayUp(); break;
                case MarkRainAction: MarkRain(); break;
                case RainFallAction: DropRain(); break;
                case VanishAction: Vanish(); break;
                case AppearAction: SetVisible(true); break;
            }
        }

        protected override Vector3 WalkTarget()
        {
            Vector3 toPlayer = FlatVectorToPlayer();
            float distance = toPlayer.magnitude;

            if (distance < config.keepAwayMin && distance > 0.01f)
            {
                Vector3 away = -toPlayer / distance;
                return transform.position + away * (config.keepAwayMin - distance + 2f);
            }

            if (distance > config.keepAwayMax)
            {
                return playerTransform.position;
            }

            return transform.position;
        }

        protected override float AttackCooldown =>
            halfHealthReached ? config.attackCooldown * config.halfHealthCooldownMultiplier : config.attackCooldown;

        protected override void HandleDying()
        {
            base.HandleDying();

            if (lightRay != null)
            {
                Destroy(lightRay.gameObject);
            }
            rainSpots.Clear();
            SetVisible(true);
        }

        private Vector3 PlayerChest => playerTransform.position + Vector3.up * config.aimHeight;

        private void TickAim(float deltaTime)
        {
            if (!IsInAttack)
            {
                aimPoint = PlayerChest;
                return;
            }

            float speed = lightRay != null ? config.lightRayTrackSpeed : config.barrageTrackSpeed;
            aimPoint = Vector3.MoveTowards(aimPoint, PlayerChest, speed * deltaTime);
        }

        private Vector3 RayEnd(Vector3 origin)
        {
            Vector3 direction = aimPoint - origin;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = transform.forward;
            }
            Vector3 end = origin + direction.normalized * config.rayLength;

            if (EnemyArrow.TryGetFirstHit(origin, end, out RaycastHit hit) && !IsPlayer(hit.collider))
            {
                end = hit.point;
            }
            return end;
        }

        private bool IsPlayer(Collider c)
        {
            return c.transform.IsChildOf(playerTransform) || playerTransform.IsChildOf(c.transform);
        }

        private bool RayTouchesPlayer(Vector3 a, Vector3 b, float radius)
        {
            Vector3 line = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(PlayerChest - a, line) / Mathf.Max(line.sqrMagnitude, 0.0001f));
            Vector3 closest = a + line * t;
            return Vector3.Distance(closest, PlayerChest) <= radius;
        }

        private DSBeam SpawnBeam(Vector3 from, Vector3 to, float width, float life)
        {
            if (config.beamPrefab == null)
            {
                return null;
            }

            GameObject g = Instantiate(config.beamPrefab, from, Quaternion.identity);
            DSBeam beam = g.GetComponent<DSBeam>();
            if (beam != null)
            {
                beam.fromP = from;
                beam.toP = to;
                beam.width = width;
                beam.life = life;
            }
            return beam;
        }

        private void StartLightRay(float duration)
        {
            Transform staff = Bone(config.staffBone);
            Vector3 origin = staff != null ? staff.position : transform.position + Vector3.up * 2f;

            lightRay = SpawnBeam(origin, RayEnd(origin), config.lightRayWidth, duration);
            if (lightRay != null)
            {
                lightRay.fromT = staff;
            }
            lightRayTimeLeft = duration;
            lightRayTickTimer = 0f;
        }

        private void TickLightRay(float deltaTime)
        {
            if (lightRay == null)
            {
                return;
            }

            lightRayTimeLeft -= deltaTime;
            if (lightRayTimeLeft <= 0f)
            {
                lightRay = null;
                return;
            }

            Vector3 origin = lightRay.fromT != null ? lightRay.fromT.position : lightRay.fromP;
            lightRay.toP = RayEnd(origin);

            lightRayTickTimer -= deltaTime;
            if (lightRayTickTimer <= 0f)
            {
                lightRayTickTimer += LingerTickSeconds;
                if (RayTouchesPlayer(origin, lightRay.toP, config.lightRayHitRadius))
                {
                    DamagePlayer(config.lightRayDamagePerSecond * LingerTickSeconds);
                }
            }
        }

        private void FireBarrageRay(BossHit hit)
        {
            Transform ring = hit.effects.Length > 0 ? Bone(hit.effects[0].bone) : null;
            Vector3 origin = ring != null ? ring.position : transform.position + Vector3.up * 2.5f;
            Vector3 end = RayEnd(origin);

            SpawnBeam(origin, end, config.barrageRayWidth, config.barrageRayLife);

            if (RayTouchesPlayer(origin, end, config.barrageRayHitRadius))
            {
                DamagePlayer(config.barrageRayDamage);
            }
        }

        private void FireRayUp()
        {
            Transform halo = Bone(config.haloBone);
            Vector3 origin = halo != null ? halo.position : transform.position + Vector3.up * 2.5f;
            SpawnBeam(origin, origin + Vector3.up * 30f, 1.1f, 0.8f);
        }

        private void MarkRain()
        {
            rainSpots.Clear();
            int count = halfHealthReached ? config.rainPillarsHalfHealth : config.rainPillars;

            for (int i = 0; i < count; i++)
            {
                Vector3 spot = playerTransform.position;
                if (i > 0)
                {
                    Vector2 offset = Random.insideUnitCircle * config.rainSpread;
                    spot += new Vector3(offset.x, 0f, offset.y);
                }

                if (NavMesh.SamplePosition(spot, out NavMeshHit floor, 3f, NavMesh.AllAreas))
                {
                    spot = floor.position;
                }

                rainSpots.Add(spot);
                if (config.rainWarningPrefab != null)
                {
                    Spawn(config.rainWarningPrefab, spot, Quaternion.identity, config.rainWarningScale);
                }
            }
        }

        private void DropRain()
        {
            bool playerHit = false;

            foreach (Vector3 spot in rainSpots)
            {
                SpawnBeam(spot + Vector3.up * 40f, spot, config.rainBeamWidth, 0.95f);
                if (config.rainImpactPrefab != null)
                {
                    Spawn(config.rainImpactPrefab, spot, Quaternion.identity, config.rainImpactScale);
                }

                if (!playerHit && IsPlayerNear(spot, config.rainRadius, config.maxHeightDifference))
                {
                    playerHit = true;
                    DamagePlayer(config.rainDamage);
                }
            }

            rainSpots.Clear();
        }

        private void TickTeleportCheck(float deltaTime)
        {
            teleportCooldownTimer -= deltaTime;

            if (IsPlayerWithin(config.teleportTriggerRange, config.maxHeightDifference))
            {
                closeTimer += deltaTime;
            }
            else
            {
                closeTimer = 0f;
            }

            if (!IsInAttack && closeTimer >= config.teleportDelay && teleportCooldownTimer <= 0f)
            {
                closeTimer = 0f;
                teleportCooldownTimer = config.teleportCooldown;
                StartAttack(config.teleportOut);
            }
        }

        private void Vanish()
        {
            SetVisible(false);
            appearPending = true;

            if (TryFindTeleportSpot(out Vector3 spot))
            {
                agent.Warp(spot);

                Vector3 toPlayer = FlatVectorToPlayer();
                if (toPlayer.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.LookRotation(toPlayer);
                }
            }
        }

        private bool TryFindTeleportSpot(out Vector3 spot)
        {
            NavMeshPath path = new NavMeshPath();

            for (int i = 0; i < 20; i++)
            {
                Vector2 direction = Random.insideUnitCircle.normalized;
                float distance = Random.Range(config.teleportMinDistance, config.teleportMaxDistance);
                Vector3 candidate = playerTransform.position + new Vector3(direction.x, 0f, direction.y) * distance;

                if (!NavMesh.SamplePosition(candidate, out NavMeshHit floor, 2f, NavMesh.AllAreas))
                {
                    continue;
                }

                if (NavMesh.CalculatePath(transform.position, floor.position, NavMesh.AllAreas, path)
                    && path.status == NavMeshPathStatus.PathComplete)
                {
                    spot = floor.position;
                    return true;
                }
            }

            spot = transform.position;
            return false;
        }

        private void SetVisible(bool visible)
        {
            foreach (Renderer r in modelRenderers)
            {
                if (r != null)
                {
                    r.enabled = visible;
                }
            }
        }
    }
}
