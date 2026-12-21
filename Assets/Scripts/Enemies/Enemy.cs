using System;
using UnityEngine;
using UnityEngine.AI;
using DungeonSurvivor.Combat;
using DungeonSurvivor.Core;
using DungeonSurvivor.Cards;
using DungeonSurvivor.Player;

namespace DungeonSurvivor.Enemies
{
    [RequireComponent(typeof(NavMeshAgent), typeof(Collider))]
    public abstract class Enemy : MonoBehaviour, IDamageable, IHealthInfo
    {
        protected NavMeshAgent agent;
        protected Transform playerTransform;
        private IDamageable playerDamageable;
        private EssenceWallet playerEssenceWallet;
        private PlayerHealth playerHealth;
        private PlayerStatModifiers playerStats;

        private float currentHealth;
        private bool isDead;

        private float healthMultiplier = 1f;
        private float damageMultiplier = 1f;

        protected abstract EnemyConfig BaseConfig { get; }

        public abstract bool IsAttacking { get; }

        public event Action<string> OnAttackStarted;

        public event Action<Enemy> OnDeath;

        public event Action<float> OnDamaged;

        public DungeonSurvivor.Audio.EnemySoundSet Sounds => BaseConfig.sounds;

        public float CurrentHealth => Mathf.Max(0f, currentHealth);
        public float MaxHealth => BaseConfig.health * healthMultiplier;

        public string DisplayName => BaseConfig.displayName;
        public bool IsBoss => BaseConfig.isBoss;
        public bool IsDead => isDead;

        protected virtual void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.speed = BaseConfig.moveSpeed;
            agent.angularSpeed = BaseConfig.turnSpeed;
            currentHealth = BaseConfig.health;

            GameObject playerGo = GameObject.FindWithTag("Player");
            if (playerGo != null)
            {
                playerTransform = playerGo.transform;
                playerDamageable = playerGo.GetComponent<IDamageable>();
                playerEssenceWallet = playerGo.GetComponent<EssenceWallet>();
                playerHealth = playerGo.GetComponent<PlayerHealth>();
                playerStats = playerGo.GetComponent<PlayerStatModifiers>();
            }
        }

        private void Update()
        {
            if (!isDead && playerTransform != null)
            {
                Tick(Time.deltaTime);
            }
        }

        public void ApplyRoomScaling(float health, float damage)
        {
            healthMultiplier = health;
            damageMultiplier = damage;
            currentHealth = MaxHealth;
        }

        protected float ScaledDamage(float damage) => damage * damageMultiplier;

        protected abstract void Tick(float deltaTime);

        protected virtual void HandleDying() { }

        protected void AnnounceAttack(string animationState)
        {
            OnAttackStarted?.Invoke(animationState);
        }

        protected Vector3 FlatVectorToPlayer()
        {
            Vector3 toPlayer = playerTransform.position - transform.position;
            toPlayer.y = 0f;
            return toPlayer;
        }

        protected bool IsPlayerWithin(float range, float maxHeightDifference)
        {
            float heightDifference = Mathf.Abs(playerTransform.position.y - transform.position.y);
            return heightDifference <= maxHeightDifference && FlatVectorToPlayer().magnitude <= range;
        }

        protected void TryMeleeHit(float damage, float range, float maxHeightDifference, float fullAngle)
        {
            bool inFront = Vector3.Angle(transform.forward, FlatVectorToPlayer()) <= fullAngle * 0.5f;
            if (inFront && IsPlayerWithin(range, maxHeightDifference))
            {
                HurtPlayer(ScaledDamage(damage));
            }
        }

        protected bool IsPlayerNear(Vector3 point, float radius, float maxHeightDifference)
        {
            Vector3 offset = playerTransform.position - point;
            float heightDifference = Mathf.Abs(offset.y);
            offset.y = 0f;
            return heightDifference <= maxHeightDifference && offset.magnitude <= radius;
        }

        protected void DamagePlayer(float damage)
        {
            HurtPlayer(ScaledDamage(damage));
        }

        private void HurtPlayer(float damage)
        {
            float before = playerHealth != null ? playerHealth.CurrentHealth : 0f;
            playerDamageable?.TakeDamage(damage);

            if (playerStats != null && playerHealth != null && playerStats.ReflectPercent > 0f)
            {
                float landed = before - playerHealth.CurrentHealth;
                if (landed > 0f)
                {
                    TakeDamage(landed * playerStats.ReflectPercent / 100f);
                }
            }
        }

        protected void FacePlayer(float degreesPerSecond, float deltaTime)
        {
            Vector3 toPlayer = FlatVectorToPlayer();
            if (toPlayer.sqrMagnitude < 0.0001f)
            {
                return;
            }

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                Quaternion.LookRotation(toPlayer),
                degreesPerSecond * deltaTime);
        }

        public void TakeDamage(float amount)
        {
            if (isDead)
            {
                return;
            }

            currentHealth -= amount;
            if (currentHealth <= 0f)
            {
                Die();
            }
            else
            {
                OnDamaged?.Invoke(amount);
            }
        }

        private void Die()
        {
            isDead = true;
            HandleDying();

            playerEssenceWallet?.AddEssence(BaseConfig.essenceReward);

            agent.enabled = false;
            GetComponent<Collider>().enabled = false;

            OnDeath?.Invoke(this);

            Destroy(gameObject, BaseConfig.corpseDuration);
        }
    }
}
