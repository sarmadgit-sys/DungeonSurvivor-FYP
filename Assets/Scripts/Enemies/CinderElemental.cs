using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace DungeonSurvivor.Enemies
{
    public class CinderElemental : Boss
    {
        [SerializeField] private CinderElementalConfig config;

        protected override EnemyConfig BaseConfig => config;
        protected override BossConfig Config => config;

        private class FireZone
        {
            public GameObject effect;
            public Vector3 position;
            public float timeLeft;
            public float tickTimer;
        }

        private readonly List<FireZone> tornadoes = new List<FireZone>();
        private readonly List<FireZone> trailPatches = new List<FireZone>();

        private bool trailActive;
        private bool halfHealthRoarPending;
        private Vector3 lastTrailPoint;

        private const string SpawnTornadoAction = "SpawnTornado";

        protected override void TickBoss(float deltaTime)
        {
            if (!trailActive && HealthFraction <= config.trailHealthFraction)
            {
                trailActive = true;
                halfHealthRoarPending = true;
                lastTrailPoint = transform.position;
            }

            if (halfHealthRoarPending && !IsInAttack)
            {
                halfHealthRoarPending = false;
                StartAttack(config.halfHealthRoar);
            }

            TickTornadoes(deltaTime);
            TickTrail(deltaTime);
        }

        protected override void OnAction(string action, BossHit hit)
        {
            if (action == SpawnTornadoAction)
            {
                SpawnTornado();
            }
        }

        protected override bool CanUse(BossAttack attack)
        {
            if (tornadoes.Count >= config.maxTornadoes && HasAction(attack, SpawnTornadoAction))
            {
                return false;
            }
            return true;
        }

        protected override void HandleDying()
        {
            base.HandleDying();

            ClearZones(tornadoes);
            ClearZones(trailPatches);

            SpawnEffect(config.deathWarningEffect);

            StartCoroutine(ExplodeAfterDelay());
        }

        private void SpawnTornado()
        {
            Vector3 start = transform.position + transform.forward * config.tornadoSpawnForward;
            start = OnFloor(start);

            tornadoes.Add(new FireZone
            {
                effect = Spawn(config.tornadoPrefab, start, Quaternion.identity, config.tornadoScale),
                position = start,
                timeLeft = config.tornadoLifetime,
                tickTimer = 0f,
            });
        }

        private void TickTornadoes(float deltaTime)
        {
            for (int i = tornadoes.Count - 1; i >= 0; i--)
            {
                FireZone tornado = tornadoes[i];

                Vector3 goal = playerTransform.position;
                goal.y = tornado.position.y;
                tornado.position = Vector3.MoveTowards(tornado.position, goal, config.tornadoSpeed * deltaTime);
                tornado.position = OnFloor(tornado.position);
                if (tornado.effect != null)
                {
                    tornado.effect.transform.position = tornado.position;
                }

                if (TickZone(tornado, config.tornadoRadius, config.tornadoDamagePerSecond, deltaTime))
                {
                    StopEffect(tornado.effect);
                    tornadoes.RemoveAt(i);
                }
            }
        }

        private void TickTrail(float deltaTime)
        {
            for (int i = trailPatches.Count - 1; i >= 0; i--)
            {
                if (TickZone(trailPatches[i], config.trailRadius, config.trailDamagePerSecond, deltaTime))
                {
                    StopEffect(trailPatches[i].effect);
                    trailPatches.RemoveAt(i);
                }
            }

            if (!trailActive)
            {
                return;
            }

            if (Vector3.Distance(transform.position, lastTrailPoint) < config.trailSpacing)
            {
                return;
            }
            lastTrailPoint = transform.position;

            if (trailPatches.Count >= config.maxTrailPatches)
            {
                StopEffect(trailPatches[0].effect);
                trailPatches.RemoveAt(0);
            }

            trailPatches.Add(new FireZone
            {
                effect = Spawn(config.trailPrefab, transform.position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), config.trailScale),
                position = transform.position,
                timeLeft = config.trailPatchLifetime,
                tickTimer = 0f,
            });
        }

        private IEnumerator ExplodeAfterDelay()
        {
            yield return new WaitForSeconds(config.explosionDelay);

            foreach (BossEffect effect in config.explosionEffects)
            {
                SpawnEffect(effect);
            }

            if (playerTransform != null && IsPlayerNear(transform.position, config.explosionRadius, config.maxHeightDifference))
            {
                DamagePlayer(config.explosionDamage);
            }
        }

        private bool TickZone(FireZone zone, float radius, float damagePerSecond, float deltaTime)
        {
            zone.tickTimer -= deltaTime;
            if (zone.tickTimer <= 0f)
            {
                zone.tickTimer += LingerTickSeconds;
                if (IsPlayerNear(zone.position, radius, config.maxHeightDifference))
                {
                    DamagePlayer(damagePerSecond * LingerTickSeconds);
                }
            }

            zone.timeLeft -= deltaTime;
            return zone.timeLeft <= 0f;
        }

        private static void ClearZones(List<FireZone> zones)
        {
            foreach (FireZone zone in zones)
            {
                StopEffect(zone.effect);
            }
            zones.Clear();
        }

        private static Vector3 OnFloor(Vector3 point)
        {
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                return hit.position;
            }
            return point;
        }

        private static bool HasAction(BossAttack attack, string action)
        {
            foreach (BossHit hit in attack.hits)
            {
                if (hit.action == action)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
