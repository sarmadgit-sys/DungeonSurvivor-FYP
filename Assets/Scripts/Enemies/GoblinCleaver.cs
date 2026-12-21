using UnityEngine;
using UnityEngine.AI;

namespace DungeonSurvivor.Enemies
{
    public class GoblinCleaver : Enemy
    {
        private const float NavMeshSearchRadius = 4f;

        [SerializeField] private GoblinCleaverConfig config;

        private float attackCooldownTimer;

        private GoblinAttack currentAttack;
        private float attackTimer;
        private int nextHitIndex;

        private bool isJumping;
        private bool jumpHitDone;
        private Vector3 jumpDirection;
        private float jumpSpeed;
        private float jumpCooldownTimer;
        private float jumpRollTimer;
        private GameObject landingWarningInstance;

        private static int goblinsJumping;
        private static float nextSharedJumpTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSharedJumpState()
        {
            goblinsJumping = 0;
            nextSharedJumpTime = 0f;
        }

        protected override EnemyConfig BaseConfig => config;
        public override bool IsAttacking => currentAttack != null || isJumping;

        protected override void Tick(float deltaTime)
        {
            TickAttackCooldown(deltaTime);
            jumpCooldownTimer -= deltaTime;

            if (isJumping)
            {
                TickJump(deltaTime);
                return;
            }

            if (currentAttack != null)
            {
                TickAttack(deltaTime);
                return;
            }

            if (ShouldJump(deltaTime))
            {
                StartJump();
                return;
            }

            if (IsPlayerWithin(config.attackRange, config.maxHeightDifference))
            {
                agent.ResetPath();
                FacePlayer(config.attackTurnSpeed, deltaTime);
                TryAttack();
            }
            else
            {
                ChaseAndEncircle();
            }
        }

        private void TickAttackCooldown(float deltaTime)
        {
            if (attackCooldownTimer > 0f)
            {
                attackCooldownTimer -= deltaTime;
            }
        }

        private void ChaseAndEncircle()
        {
            Vector3 awayFromPlayer = transform.position - playerTransform.position;
            awayFromPlayer.y = 0f;

            Vector3 approachDirection = awayFromPlayer.sqrMagnitude > 0.01f
                ? awayFromPlayer.normalized
                : transform.forward;

            float approachDistance = Mathf.Max(0.1f, config.attackRange - config.approachBuffer);
            Vector3 targetPoint = playerTransform.position + approachDirection * approachDistance;

            if (NavMesh.SamplePosition(targetPoint, out NavMeshHit walkable, NavMeshSearchRadius, NavMesh.AllAreas))
            {
                targetPoint = walkable.position;
            }

            if (agent.isOnNavMesh) agent.SetDestination(targetPoint);
        }

        private void TryAttack()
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
            attackTimer += deltaTime;
            FacePlayer(config.attackTurnSpeed, deltaTime);

            while (currentAttack != null && nextHitIndex < currentAttack.hitTimes.Length && attackTimer >= currentAttack.hitTimes[nextHitIndex])
            {
                nextHitIndex++;
                TryMeleeHit(config.contactDamage, config.hitRange, config.maxHeightDifference, config.hitAngle);
            }

            if (currentAttack != null && attackTimer >= currentAttack.duration)
            {
                currentAttack = null;
                attackCooldownTimer = config.attackCooldown;
            }
        }

        private bool ShouldJump(float deltaTime)
        {
            float distance = FlatVectorToPlayer().magnitude;
            if (distance < config.jumpMinRange || distance > config.jumpMaxRange) return false;

            jumpRollTimer -= deltaTime;
            if (jumpRollTimer > 0f) return false;
            jumpRollTimer = config.jumpRollInterval;

            if (jumpCooldownTimer > 0f) return false;
            if (goblinsJumping >= config.maxGoblinsJumpingAtOnce) return false;
            if (Time.time < nextSharedJumpTime) return false;
            if (Random.value >= config.jumpChance) return false;
            return IsPlayerWithin(config.jumpMaxRange, config.maxHeightDifference) && CanSeePlayer();
        }

        private void StartJump()
        {
            agent.ResetPath();

            Vector3 toPlayer = FlatVectorToPlayer();
            float jumpDistance = Mathf.Max(0f, toPlayer.magnitude - config.jumpStopShort);
            jumpDirection = toPlayer.normalized;
            Vector3 landing = transform.position + jumpDirection * jumpDistance;
            if (NavMesh.SamplePosition(landing, out NavMeshHit hit, 1f, NavMesh.AllAreas))
            {
                landing = hit.position;
            }

            transform.rotation = Quaternion.LookRotation(jumpDirection);
            jumpSpeed = jumpDistance / (config.jumpLand - config.jumpTakeOff);

            if (config.landingWarning != null)
            {
                landingWarningInstance = Instantiate(config.landingWarning, landing, Quaternion.identity);
                landingWarningInstance.transform.localScale = Vector3.one * config.landingWarningScale;
            }

            isJumping = true;
            jumpHitDone = false;
            attackTimer = 0f;
            goblinsJumping++;
            nextSharedJumpTime = Time.time + config.sharedJumpCooldown;
            AnnounceAttack(config.jumpState);
        }

        private void TickJump(float deltaTime)
        {
            float previousTime = attackTimer;
            attackTimer += deltaTime;

            float overlap = Mathf.Min(attackTimer, config.jumpLand) - Mathf.Max(previousTime, config.jumpTakeOff);
            if (overlap > 0f)
            {
                agent.Move(jumpDirection * jumpSpeed * overlap);
            }

            if (!jumpHitDone && attackTimer >= config.jumpLand)
            {
                jumpHitDone = true;
                ClearLandingWarning();
                if (IsPlayerNear(transform.position, config.jumpHitRadius, config.maxHeightDifference))
                {
                    DamagePlayer(config.jumpDamage);
                }
            }

            if (attackTimer >= config.jumpDuration)
            {
                EndJump();
                attackCooldownTimer = config.attackCooldown;
            }
        }

        private void EndJump()
        {
            if (!isJumping) return;
            isJumping = false;
            goblinsJumping = Mathf.Max(0, goblinsJumping - 1);
            jumpCooldownTimer = config.jumpCooldown;
            ClearLandingWarning();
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
            EndJump();
        }

        private void OnDestroy()
        {
            EndJump();
        }
    }
}
