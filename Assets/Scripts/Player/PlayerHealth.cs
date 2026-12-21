using System;
using UnityEngine;
using DungeonSurvivor.Combat;
using DungeonSurvivor.Cards;

namespace DungeonSurvivor.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private PlayerHealthConfig config;

        private PlayerStatModifiers statModifiers;
        private PlayerController playerController;
        private float currentHealth;
        private bool isDead;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => config.maxHealth * (statModifiers != null ? statModifiers.MaxHealthMultiplier : 1f);
        public bool IsDead => isDead;

        public event Action OnDied;

        public event Action<float> OnDamaged;

        private void Awake()
        {
            playerController = GetComponent<PlayerController>();
            statModifiers = GetComponent<PlayerStatModifiers>();
            currentHealth = config.maxHealth;
            lastMaxHealth = MaxHealth;
        }

        private float lastMaxHealth;
        private bool lastStandUsed;
        private float lastStandSafeUntil;

        private void OnEnable()
        {
            if (statModifiers != null)
            {
                statModifiers.OnStatsChanged += HandleStatsChanged;
            }
        }

        private void OnDisable()
        {
            if (statModifiers != null)
            {
                statModifiers.OnStatsChanged -= HandleStatsChanged;
            }
        }

        private void HandleStatsChanged()
        {
            float gained = MaxHealth - lastMaxHealth;
            lastMaxHealth = MaxHealth;
            if (gained > 0f && !isDead)
            {
                currentHealth += gained;
            }
        }

        public void Heal(float amount)
        {
            if (isDead || amount <= 0f)
            {
                return;
            }

            currentHealth = Mathf.Min(MaxHealth, currentHealth + amount);
        }

        public void TakeDamage(float amount)
        {
            if (isDead || playerController.IsInvincible || Time.time < lastStandSafeUntil)
            {
                return;
            }

            if (playerController.IsSecondWindActive && statModifiers != null && statModifiers.Economy != null)
            {
                amount *= statModifiers.Economy.secondWindDamageTaken;
            }

            if (amount >= currentHealth && !lastStandUsed && statModifiers != null && statModifiers.HasLastStand)
            {
                lastStandUsed = true;
                currentHealth = 1f;
                lastStandSafeUntil = Time.time + statModifiers.Economy.lastStandInvulnerability;
                Debug.Log("[PlayerHealth] Last Stand saved the player", this);
                return;
            }

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            Debug.Log($"Player took {amount} damage, health now {currentHealth}/{MaxHealth}", this);
            OnDamaged?.Invoke(amount);

            if (currentHealth <= 0f)
            {
                isDead = true;
                OnDied?.Invoke();
            }
        }
    }
}
