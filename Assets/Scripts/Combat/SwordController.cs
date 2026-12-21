using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using DungeonSurvivor.Cards;
using DungeonSurvivor.Core;

namespace DungeonSurvivor.Combat
{
    [RequireComponent(typeof(PlayerStatModifiers))]
    public class SwordController : MonoBehaviour
    {
        private const float ChestHeight = 1.2f;

        [SerializeField] private SwordConfig config;

        private PlayerStatModifiers statModifiers;

        public event Action<Vector3> OnHitLanded;

        public event Action<string, float> OnSwingStarted;

        public event Action<float> OnSwordDamageDealt;

        public event Action OnSwordKill;

        private float SwingSpeed => config.animationSpeed * statModifiers.AttackSpeedMultiplier;

        private int comboIndex = -1;
        private float swingTimer;
        private bool hitDealtThisSwing;
        private bool nextSwingQueued;

        private readonly HashSet<IDamageable> hitTargetsThisSwing = new HashSet<IDamageable>();

        public bool IsSwinging => comboIndex >= 0;

        private void Awake()
        {
            statModifiers = GetComponent<PlayerStatModifiers>();
        }

        private void Update()
        {
            bool inputAllowed = !GameplayInputLock.IsLocked && Mouse.current != null;
            bool held = inputAllowed && Mouse.current.leftButton.isPressed;
            bool pressed = inputAllowed && Mouse.current.leftButton.wasPressedThisFrame;

            if (!IsSwinging)
            {
                if (held)
                {
                    StartSwing(0);
                }

                return;
            }

            if (pressed)
            {
                nextSwingQueued = true;
            }

            TickSwing(Time.deltaTime, held);
        }

        private void TickSwing(float deltaTime, bool held)
        {
            SwordSwing swing = config.comboSwings[comboIndex];
            float duration = swing.clipLength / SwingSpeed;
            swingTimer += deltaTime;

            if (!hitDealtThisSwing && swingTimer >= duration * swing.hitPoint)
            {
                hitDealtThisSwing = true;
                DealSwingDamage();
            }

            if (swingTimer >= duration * config.chainPoint && (held || nextSwingQueued))
            {
                StartSwing((comboIndex + 1) % config.comboSwings.Length);
                return;
            }

            if (swingTimer >= duration)
            {
                comboIndex = -1;
            }
        }

        private void StartSwing(int index)
        {
            comboIndex = index;
            swingTimer = 0f;
            hitDealtThisSwing = false;
            nextSwingQueued = false;
            OnSwingStarted?.Invoke(config.comboSwings[index].animationState, SwingSpeed);
        }

        private void DealSwingDamage()
        {
            hitTargetsThisSwing.Clear();

            Collider[] colliders = Physics.OverlapSphere(transform.position, config.attackRange);

            float halfAngle = Mathf.Min(360f, config.attackAngle * statModifiers.SwordArcMultiplier) * 0.5f;

            foreach (Collider col in colliders)
            {
                IDamageable damageable = col.GetComponentInParent<IDamageable>();
                if (damageable == null || hitTargetsThisSwing.Contains(damageable))
                {
                    continue;
                }

                Vector3 toTarget = col.transform.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude < 0.0001f)
                {
                    continue;
                }

                if (Vector3.Angle(transform.forward, toTarget) > halfAngle)
                {
                    continue;
                }

                Vector3 hitPoint = col.ClosestPoint(transform.position + Vector3.up * ChestHeight);

                IHealthInfo health = damageable as IHealthInfo;
                bool wasAlive = health != null && health.CurrentHealth > 0f;

                float damage = config.lightAttackDamage * statModifiers.MeleeDamageMultiplier;
                damageable.TakeDamage(damage);
                bool killed = wasAlive && health.CurrentHealth <= 0f;
                hitTargetsThisSwing.Add(damageable);
                OnHitLanded?.Invoke(hitPoint);
                OnSwordDamageDealt?.Invoke(damage);
                if (killed)
                {
                    OnSwordKill?.Invoke();
                }
            }
        }
    }
}
