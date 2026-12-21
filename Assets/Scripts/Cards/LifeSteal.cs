using UnityEngine;
using DungeonSurvivor.Combat;
using DungeonSurvivor.Player;

namespace DungeonSurvivor.Cards
{
    [RequireComponent(typeof(SwordController), typeof(PlayerHealth), typeof(PlayerStatModifiers))]
    public class LifeSteal : MonoBehaviour
    {
        private SwordController sword;
        private PlayerHealth health;
        private PlayerStatModifiers stats;

        private void Awake()
        {
            sword = GetComponent<SwordController>();
            health = GetComponent<PlayerHealth>();
            stats = GetComponent<PlayerStatModifiers>();
        }

        private void OnEnable()
        {
            sword.OnSwordDamageDealt += HandleSwordDamage;
            sword.OnSwordKill += HandleSwordKill;
        }

        private void OnDisable()
        {
            sword.OnSwordDamageDealt -= HandleSwordDamage;
            sword.OnSwordKill -= HandleSwordKill;
        }

        private void HandleSwordKill()
        {
            health.Heal(stats.SwordKillHeal);
        }

        private void HandleSwordDamage(float damage)
        {
            float percent = stats.LifeStealPercent;
            if (percent <= 0f)
            {
                return;
            }

            float heal = damage * percent / 100f;
            float maxHeal = health.MaxHealth * stats.LifeStealMaxHealPercent / 100f;
            health.Heal(Mathf.Min(heal, maxHeal));
        }
    }
}
