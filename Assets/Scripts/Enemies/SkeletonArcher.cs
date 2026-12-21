using UnityEngine;
using UnityEngine.AI;

namespace DungeonSurvivor.Enemies
{
    public class SkeletonArcher : Enemy
    {
        private enum Action { None, Shooting, Melee }

        private static readonly float[] RetreatAngles = { 0f, 40f, -40f, 80f, -80f };
        private const float RetreatStep = 3f;
        private const float MinUsefulRetreat = 0.75f;

        [SerializeField] private SkeletonArcherConfig config;

        private CharacterController playerBody;

        private Action action;
        private float actionTimer;
        private bool actionLanded;
        private float cooldownTimer;
        private float meleeCooldownTimer;

        protected override EnemyConfig BaseConfig => config;
        public override bool IsAttacking => action != Action.None;

        protected override void Awake()
        {
            base.Awake();

            if (playerTransform != null)
            {
                playerBody = playerTransform.GetComponent<CharacterController>();
            }

            cooldownTimer = config.firstShotDelay;
        }

        protected override void Tick(float deltaTime)
        {
            if (IsAttacking)
            {
                TickAction(deltaTime);
                return;
            }

            cooldownTimer -= deltaTime;
            meleeCooldownTimer -= deltaTime;

            if (meleeCooldownTimer <= 0f && IsPlayerWithin(config.meleeStartRange, config.maxHeightDifference))
            {
                StartAction(Action.Melee);
                return;
            }

            float distance = Vector3.Distance(transform.position, playerTransform.position);
            if (distance > config.shootRange || !CanSeePlayer())
            {
                MoveCloser();
                return;
            }

            if (cooldownTimer <= 0f)
            {
                StartAction(Action.Shooting);
                return;
            }

            agent.updateRotation = false;
            if (distance >= config.retreatDistance || !TryBackAway())
            {
                agent.ResetPath();
            }

            FacePlayer(config.aimTurnSpeed, deltaTime);
        }

        private void MoveCloser()
        {
            agent.updateRotation = true;
            agent.speed = config.moveSpeed;

            Vector3 target = playerTransform.position;
            if (NavMesh.SamplePosition(target, out NavMeshHit walkable, 4f, NavMesh.AllAreas))
            {
                target = walkable.position;
            }

            if (agent.isOnNavMesh) agent.SetDestination(target);
        }

        private bool TryBackAway()
        {
            Vector3 toPlayer = FlatVectorToPlayer();
            Vector3 bestSpot = transform.position;
            float bestGain = 0f;

            foreach (float angle in RetreatAngles)
            {
                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * -toPlayer.normalized;

                NavMesh.Raycast(transform.position, transform.position + direction * RetreatStep, out NavMeshHit hit, NavMesh.AllAreas);

                Vector3 fromPlayer = hit.position - playerTransform.position;
                fromPlayer.y = 0f;
                float gain = fromPlayer.magnitude - toPlayer.magnitude;
                if (gain > bestGain)
                {
                    bestGain = gain;
                    bestSpot = hit.position;
                }
            }

            if (bestGain < MinUsefulRetreat)
            {
                return false;
            }

            agent.speed = config.retreatSpeed;
            if (agent.isOnNavMesh) agent.SetDestination(bestSpot);
            return true;
        }

        private void StartAction(Action newAction)
        {
            agent.ResetPath();
            agent.updateRotation = false;

            action = newAction;
            actionTimer = 0f;
            actionLanded = false;
            AnnounceAttack(newAction == Action.Melee ? config.meleeState : config.shootState);
        }

        private void TickAction(float deltaTime)
        {
            bool isMelee = action == Action.Melee;
            actionTimer += deltaTime;

            if (!actionLanded)
            {
                FacePlayer(config.aimTurnSpeed, deltaTime);

                if (actionTimer >= (isMelee ? config.meleeHitTime : config.releaseTime))
                {
                    actionLanded = true;
                    if (isMelee)
                    {
                        TryMeleeHit(config.meleeDamage, config.meleeHitRange, config.maxHeightDifference, config.meleeHitAngle);
                    }
                    else
                    {
                        ReleaseArrow();
                    }
                }
            }

            if (actionTimer >= (isMelee ? config.meleeDuration : config.shootDuration))
            {
                action = Action.None;
                cooldownTimer = config.shootCooldown;
                if (isMelee)
                {
                    meleeCooldownTimer = config.meleeCooldown;
                }
            }
        }

        protected override void HandleDying()
        {
            action = Action.None;
        }

        private void ReleaseArrow()
        {
            Vector3 bow = transform.TransformPoint(config.releaseOffset);
            Vector3 target = PlayerAimPoint();

            if (playerBody != null)
            {
                Vector3 playerVelocity = playerBody.velocity;
                playerVelocity.y = 0f;
                float flightTime = Vector3.Distance(bow, target) / config.arrowSpeed;
                target += playerVelocity * (flightTime * config.aimLead);
            }

            EnemyArrow arrow = Instantiate(config.arrowPrefab, bow, Quaternion.LookRotation(target - bow));

            arrow.Launch(config.arrowSpeed, ScaledDamage(config.arrowDamage), ChestPoint());
        }

        private bool CanSeePlayer()
        {
            return !EnemyArrow.TryGetFirstHit(ChestPoint(), PlayerAimPoint(), out RaycastHit hit)
                || hit.collider.transform.IsChildOf(playerTransform);
        }

        private Vector3 ChestPoint()
        {
            return transform.position + Vector3.up * config.releaseOffset.y;
        }

        private Vector3 PlayerAimPoint()
        {
            return playerTransform.position + Vector3.up * config.targetHeight;
        }
    }
}
