using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace DungeonSurvivor.Enemies
{
    public abstract class Boss : Enemy
    {
        private bool introDone;
        private float introTimer;
        private bool introEffectShown;

        private BossAttack currentAttack;
        private float attackTimer;
        private int nextHitIndex;
        private float cooldownTimer;

        private bool moveStarted;
        private Vector3 moveDirection;
        private float moveSpeed;

        private readonly List<LingeringHit> lingeringHits = new List<LingeringHit>();

        private readonly List<GameObject> attachedEffects = new List<GameObject>();

        private readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();

        protected const float LingerTickSeconds = 0.25f;

        private class LingeringHit
        {
            public BossHit hit;
            public Vector3 center;
            public float startTime;
            public float endTime;
            public float tickTimer;
            public List<GameObject> effects = new List<GameObject>();

            public List<GameObject> aimedEffects = new List<GameObject>();
            public List<Transform> aimedBones = new List<Transform>();
        }

        protected abstract BossConfig Config { get; }

        public override bool IsAttacking => !introDone || currentAttack != null;

        protected bool IsInAttack => currentAttack != null;
        protected float HealthFraction => MaxHealth > 0f ? CurrentHealth / MaxHealth : 0f;

        protected override void Awake()
        {
            base.Awake();

            foreach (Transform t in GetComponentsInChildren<Transform>())
            {
                if (t.name.StartsWith("VFX_") && !bones.ContainsKey(t.name))
                {
                    bones.Add(t.name, t);
                }
            }
        }

        protected sealed override void Tick(float deltaTime)
        {
            if (!introDone)
            {
                TickIntro(deltaTime);
                return;
            }

            TickBoss(deltaTime);

            if (currentAttack != null)
            {
                TickAttack(deltaTime);
                return;
            }

            cooldownTimer -= deltaTime;

            float distance = FlatVectorToPlayer().magnitude;
            if (cooldownTimer <= 0f && TryStartAttack(distance))
            {
                return;
            }

            Chase();
        }

        protected virtual void TickBoss(float deltaTime) { }

        protected virtual void OnAction(string action, BossHit hit) { }

        protected virtual bool CanUse(BossAttack attack) { return true; }

        protected virtual Vector3 WalkTarget() { return playerTransform.position; }

        protected virtual float AttackCooldown => Config.attackCooldown;

        private void TickIntro(float deltaTime)
        {
            if (introTimer == 0f)
            {
                agent.ResetPath();
                AnnounceAttack(Config.introState);
            }

            introTimer += deltaTime;

            if (!introEffectShown && introTimer >= Config.introEffectTime)
            {
                introEffectShown = true;
                SpawnEffect(Config.introEffect);
                DungeonSurvivor.Player.CameraShake.Shake(Config.introShake, Config.introShakeDuration, transform.position);
            }

            if (introTimer >= Config.introDuration)
            {
                introDone = true;
                cooldownTimer = AttackCooldown;
            }
        }

        private void Chase()
        {
            agent.updateRotation = true;
            agent.speed = Config.moveSpeed;

            Vector3 target = WalkTarget();
            if (NavMesh.SamplePosition(target, out NavMeshHit walkable, 4f, NavMesh.AllAreas))
            {
                target = walkable.position;
            }

            if (agent.isOnNavMesh) agent.SetDestination(target);
        }

        private bool TryStartAttack(float distance)
        {
            float totalWeight = 0f;
            foreach (BossAttack attack in Config.attacks)
            {
                if (Fits(attack, distance))
                {
                    totalWeight += attack.weight;
                }
            }

            if (totalWeight <= 0f)
            {
                return false;
            }

            float ticket = Random.Range(0f, totalWeight);
            foreach (BossAttack attack in Config.attacks)
            {
                if (!Fits(attack, distance))
                {
                    continue;
                }

                ticket -= attack.weight;
                if (ticket <= 0f)
                {
                    StartAttack(attack);
                    return true;
                }
            }

            return false;
        }

        private bool Fits(BossAttack attack, float distance)
        {
            bool heightOk = Mathf.Abs(playerTransform.position.y - transform.position.y) <= Config.maxHeightDifference;
            return heightOk && attack.weight > 0f && distance >= attack.minRange && distance <= attack.maxRange && CanUse(attack);
        }

        protected void StartAttack(BossAttack attack)
        {
            agent.ResetPath();
            agent.updateRotation = false;

            currentAttack = attack;
            attackTimer = 0f;
            nextHitIndex = 0;
            moveStarted = false;

            AnnounceAttack(attack.animationState);
        }

        private void TickAttack(float deltaTime)
        {
            attackTimer += deltaTime;

            if (attackTimer < currentAttack.turnUntil)
            {
                FacePlayer(Config.attackTurnSpeed, deltaTime);
            }

            TickMovement(deltaTime);

            while (currentAttack != null && nextHitIndex < currentAttack.hits.Length && attackTimer >= currentAttack.hits[nextHitIndex].time)
            {
                ResolveHit(currentAttack.hits[nextHitIndex]);
                nextHitIndex++;
            }

            TickLingeringHits(deltaTime);

            if (currentAttack != null && attackTimer >= currentAttack.duration)
            {
                EndAttack();
            }
        }

        private void TickMovement(float deltaTime)
        {
            BossAttack attack = currentAttack;
            if (attack.moveEnd <= attack.moveStart || attack.maxMoveDistance <= 0f || attackTimer < attack.moveStart)
            {
                return;
            }

            if (!moveStarted)
            {
                moveStarted = true;

                Vector3 toPlayer = FlatVectorToPlayer();
                moveDirection = toPlayer.sqrMagnitude > 0.01f ? toPlayer.normalized : transform.forward;
                float wanted = toPlayer.magnitude - attack.stopShortOfPlayer;
                float distance = Mathf.Clamp(wanted, 0f, attack.maxMoveDistance);
                moveSpeed = distance / (attack.moveEnd - attack.moveStart);

                transform.rotation = Quaternion.LookRotation(moveDirection);

                if (attack.landingWarning != null)
                {
                    Vector3 landing = transform.position + moveDirection * distance;
                    Spawn(attack.landingWarning, landing, Quaternion.identity, 1f);
                }
            }

            if (attackTimer <= attack.moveEnd)
            {
                agent.Move(moveDirection * moveSpeed * deltaTime);
            }
        }

        private void ResolveHit(BossHit hit)
        {
            bool lingers = hit.lastsFor > 0f;
            List<GameObject> spawned = new List<GameObject>();
            List<GameObject> aimed = new List<GameObject>();
            List<Transform> aimedBones = new List<Transform>();

            foreach (BossEffect effect in hit.effects)
            {
                GameObject g = SpawnEffect(effect);
                if (g == null)
                {
                    continue;
                }

                if (lingers && effect.aimAlongHit)
                {
                    bones.TryGetValue(effect.bone, out Transform bone);
                    aimed.Add(g);
                    aimedBones.Add(bone);
                    spawned.Add(g);
                }
                else if (effect.followBone)
                {
                    spawned.Add(g);
                }
            }

            DungeonSurvivor.Player.CameraShake.Shake(hit.shake, hit.shakeDuration, transform.position);

            if (!string.IsNullOrEmpty(hit.action))
            {
                OnAction(hit.action, hit);
            }

            if (lingers)
            {
                lingeringHits.Add(new LingeringHit
                {
                    hit = hit,
                    center = HitCenter(hit),
                    startTime = attackTimer,
                    endTime = attackTimer + hit.lastsFor,
                    tickTimer = 0f,
                    effects = spawned,
                    aimedEffects = aimed,
                    aimedBones = aimedBones,
                });
                AimEffects(lingeringHits[lingeringHits.Count - 1], transform.forward);
                return;
            }

            attachedEffects.AddRange(spawned);

            if (hit.damage > 0f && IsPlayerInside(hit, HitCenter(hit), transform.forward))
            {
                DamagePlayer(hit.damage);
            }
        }

        private void TickLingeringHits(float deltaTime)
        {
            for (int i = lingeringHits.Count - 1; i >= 0; i--)
            {
                LingeringHit linger = lingeringHits[i];

                float progress = Mathf.InverseLerp(linger.startTime, linger.endTime, attackTimer);
                float sweepAngle = Mathf.Lerp(linger.hit.sweepFrom, linger.hit.sweepTo, progress);
                Vector3 direction = Quaternion.Euler(0f, sweepAngle, 0f) * transform.forward;

                AimEffects(linger, direction);

                linger.tickTimer -= deltaTime;
                if (linger.tickTimer <= 0f)
                {
                    linger.tickTimer += LingerTickSeconds;

                    if (linger.hit.damage > 0f && IsPlayerInside(linger.hit, linger.center, direction))
                    {
                        DamagePlayer(linger.hit.damage * LingerTickSeconds);
                        ShowScreenEffect(linger.hit.screenEffect);
                    }
                }

                if (attackTimer >= linger.endTime)
                {
                    StopEffects(linger.effects);
                    lingeringHits.RemoveAt(i);
                }
            }
        }

        private float nextScreenEffectTime;
        private const float ScreenEffectInterval = 1.6f;
        private const float ScreenEffectDistance = 1.6f;

        private void ShowScreenEffect(GameObject prefab)
        {
            Camera cam = Camera.main;
            if (prefab == null || cam == null || Time.time < nextScreenEffectTime)
            {
                return;
            }

            nextScreenEffectTime = Time.time + ScreenEffectInterval;
            Transform eyes = cam.transform;
            Instantiate(prefab, eyes.position + eyes.forward * ScreenEffectDistance, eyes.rotation, eyes);
        }

        private void AimEffects(LingeringHit linger, Vector3 direction)
        {
            const float ChestHeight = 1f;

            for (int i = 0; i < linger.aimedEffects.Count; i++)
            {
                GameObject g = linger.aimedEffects[i];
                Transform bone = linger.aimedBones[i];
                if (g == null || bone == null)
                {
                    continue;
                }

                float reach = Mathf.Clamp(FlatVectorToPlayer().magnitude, 2f, linger.hit.range);
                Vector3 aimPoint = transform.position + direction * reach;
                aimPoint.y = playerTransform.position.y + ChestHeight;

                g.transform.position = bone.position;
                Vector3 look = aimPoint - bone.position;
                if (look.sqrMagnitude > 0.001f)
                {
                    g.transform.rotation = Quaternion.LookRotation(look);
                }
            }
        }

        private Vector3 HitCenter(BossHit hit)
        {
            return transform.position + transform.forward * hit.forward;
        }

        private bool IsPlayerInside(BossHit hit, Vector3 center, Vector3 direction)
        {
            if (hit.shape == HitShape.Circle)
            {
                return IsPlayerNear(center, hit.range, Config.maxHeightDifference);
            }

            bool inFront = Vector3.Angle(direction, FlatVectorToPlayer()) <= hit.angle * 0.5f;
            return inFront && IsPlayerWithin(hit.range, Config.maxHeightDifference);
        }

        private void EndAttack()
        {
            foreach (LingeringHit linger in lingeringHits)
            {
                StopEffects(linger.effects);
            }
            lingeringHits.Clear();
            StopEffects(attachedEffects);

            currentAttack = null;
            cooldownTimer = AttackCooldown;
        }

        protected override void HandleDying()
        {
            if (currentAttack != null)
            {
                EndAttack();
            }
            introDone = true;
        }

        protected Transform Bone(string boneName)
        {
            if (string.IsNullOrEmpty(boneName))
            {
                return null;
            }
            bones.TryGetValue(boneName, out Transform bone);
            return bone;
        }

        protected GameObject SpawnEffect(BossEffect effect)
        {
            if (effect == null || effect.prefab == null)
            {
                return null;
            }

            Transform bone = null;
            if (!string.IsNullOrEmpty(effect.bone))
            {
                bones.TryGetValue(effect.bone, out bone);
            }

            if (bone != null)
            {
                GameObject g = Spawn(effect.prefab, bone.position, bone.rotation, effect.scale);
                if (effect.followBone)
                {
                    g.transform.SetParent(bone, true);
                }
                return g;
            }

            Vector3 floorPoint = transform.position + transform.forward * effect.forward;
            return Spawn(effect.prefab, floorPoint, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), effect.scale);
        }

        protected static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float scale)
        {
            GameObject g = Instantiate(prefab, position, rotation);
            g.transform.localScale = Vector3.one * scale;
            return g;
        }

        protected static void StopEffect(GameObject g)
        {
            if (g == null)
            {
                return;
            }

            foreach (ParticleSystem ps in g.GetComponentsInChildren<ParticleSystem>())
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            g.transform.SetParent(null, true);
            Destroy(g, 3f);
        }

        protected static void StopEffects(List<GameObject> effects)
        {
            foreach (GameObject g in effects)
            {
                StopEffect(g);
            }
            effects.Clear();
        }
    }
}
