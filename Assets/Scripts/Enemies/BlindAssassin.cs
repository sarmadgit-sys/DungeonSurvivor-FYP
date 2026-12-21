using UnityEngine;
using UnityEngine.AI;

namespace DungeonSurvivor.Enemies
{
    public class BlindAssassin : Enemy
    {
        private const float NavMeshSearchRadius = 4f;

        [SerializeField] private BlindAssassinConfig config;

        private float attackCooldownTimer;
        private float leapCooldownTimer;

        private AssassinAttack currentAttack;
        private bool isLeaping;
        private float attackTimer;
        private int nextHitIndex;
        private bool leapHitDone;

        private Vector3 leapDirection;
        private float leapSpeed;
        private GameObject landingWarningInstance;

        protected override EnemyConfig BaseConfig => config;
        public override bool IsAttacking => currentAttack != null || isLeaping;

        protected override void Awake()
        {
            base.Awake();
            leapCooldownTimer = config.leapCooldown * 0.5f;
        }

        protected override void Tick(float deltaTime)
        {
            attackCooldownTimer -= deltaTime;
            leapCooldownTimer -= deltaTime;

            if (isLeaping)
            {
                TickLeap(deltaTime);
                return;
            }

            if (currentAttack != null)
            {
                TickAttack(deltaTime);
                return;
            }

            float distance = FlatVectorToPlayer().magnitude;

            if (IsPlayerWithin(config.attackRange, config.maxHeightDifference))
            {
                agent.ResetPath();
                FacePlayer(config.attackTurnSpeed, deltaTime);
                TryStartAttack();
            }
            else if (leapCooldownTimer <= 0f
                && distance >= config.leapMinRange && distance <= config.leapMaxRange
                && IsPlayerWithin(config.leapMaxRange, config.maxHeightDifference)
                && CanSeePlayer())
            {
                StartLeap();
            }
            else
            {
                Chase();
            }
        }

        private void Chase()
        {
            Vector3 target = playerTransform.position;

            if (NavMesh.SamplePosition(target, out NavMeshHit walkable, NavMeshSearchRadius, NavMesh.AllAreas))
            {
                target = walkable.position;
            }

            if (agent.isOnNavMesh) agent.SetDestination(target);
        }

        private void TryStartAttack()
        {
            if (attackCooldownTimer > 0f || config.attacks.Length == 0)
            {
                return;
            }

            currentAttack = config.attacks[Random.Range(0, config.attacks.Length)];
            attackTimer = 0f;
            nextHitIndex = 0;
            AnnounceAttack(currentAttack.animationState);
        }

        private void TickAttack(float deltaTime)
        {
            float previousTime = attackTimer;
            attackTimer += deltaTime;
            FacePlayer(config.attackTurnSpeed, deltaTime);

            float moveLength = currentAttack.moveEnd - currentAttack.moveStart;
            if (moveLength > 0f)
            {
                float overlap = Mathf.Min(attackTimer, currentAttack.moveEnd) - Mathf.Max(previousTime, currentAttack.moveStart);
                if (overlap > 0f)
                {
                    agent.Move(transform.forward * (currentAttack.moveDistance * overlap / moveLength));
                }
            }

            while (currentAttack != null && nextHitIndex < currentAttack.hitTimes.Length && attackTimer >= currentAttack.hitTimes[nextHitIndex])
            {
                nextHitIndex++;
                TryMeleeHit(config.hitDamage, config.hitRange, config.maxHeightDifference, config.hitAngle);
            }

            if (currentAttack != null && attackTimer >= currentAttack.duration)
            {
                currentAttack = null;
                attackCooldownTimer = config.attackCooldown;
            }
        }

        private void StartLeap()
        {
            agent.ResetPath();

            Vector3 toPlayer = FlatVectorToPlayer();
            float leapDistance = Mathf.Max(0f, toPlayer.magnitude - config.leapStopShort);
            leapDirection = toPlayer.normalized;
            Vector3 landing = transform.position + leapDirection * leapDistance;
            if (NavMesh.SamplePosition(landing, out NavMeshHit hit, 1f, NavMesh.AllAreas))
            {
                landing = hit.position;
            }

            transform.rotation = Quaternion.LookRotation(leapDirection);
            leapSpeed = leapDistance / (config.leapLand - config.leapTakeOff);

            if (config.landingWarning != null)
            {
                landingWarningInstance = Instantiate(config.landingWarning, landing, Quaternion.identity);
                landingWarningInstance.transform.localScale = Vector3.one * config.landingWarningScale;
            }

            isLeaping = true;
            leapHitDone = false;
            attackTimer = 0f;
            AnnounceAttack(config.leapState);
        }

        private void TickLeap(float deltaTime)
        {
            float previousTime = attackTimer;
            attackTimer += deltaTime;

            float overlap = Mathf.Min(attackTimer, config.leapLand) - Mathf.Max(previousTime, config.leapTakeOff);
            if (overlap > 0f)
            {
                agent.Move(leapDirection * leapSpeed * overlap);
            }

            if (!leapHitDone && attackTimer >= config.leapLand)
            {
                leapHitDone = true;
                ClearLandingWarning();

                if (IsPlayerNear(transform.position, config.leapHitRadius, config.maxHeightDifference))
                {
                    DamagePlayer(config.leapDamage);
                }
            }

            if (attackTimer >= config.leapDuration)
            {
                isLeaping = false;
                leapCooldownTimer = config.leapCooldown;
                attackCooldownTimer = config.attackCooldown;
            }
        }

        private void ClearLandingWarning()
        {
            if (landingWarningInstance != null)
            {
                Destroy(landingWarningInstance);
                landingWarningInstance = null;
            }
        }

        private bool CanSeePlayer()
        {
            Vector3 from = transform.position + Vector3.up * config.eyeHeight;
            Vector3 to = playerTransform.position + Vector3.up * config.targetHeight;
            return !EnemyArrow.TryGetFirstHit(from, to, out RaycastHit hit)
                || hit.collider.transform.IsChildOf(playerTransform);
        }

        protected override void HandleDying()
        {
            currentAttack = null;
            isLeaping = false;
            ClearLandingWarning();
        }

        private void OnDestroy()
        {
            ClearLandingWarning();
        }
    }
}
