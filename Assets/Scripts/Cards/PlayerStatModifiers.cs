using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSurvivor.Cards
{
    public class PlayerStatModifiers : MonoBehaviour
    {
        [SerializeField] private CardEconomyConfig economy;

        public event Action OnStatsChanged;

        private readonly Dictionary<CardDefinition, int> stackCounts = new Dictionary<CardDefinition, int>();

        public IReadOnlyDictionary<CardDefinition, int> OwnedCards => stackCounts;

        public int GetStackCount(CardDefinition card)
        {
            return stackCounts.TryGetValue(card, out int count) ? count : 0;
        }

        public void ApplyCard(CardDefinition card)
        {
            stackCounts[card] = GetStackCount(card) + 1;
            OnStatsChanged?.Invoke();
        }

        public float Total(StatType stat)
        {
            float total = 0f;

            foreach (KeyValuePair<CardDefinition, int> pair in stackCounts)
            {
                if (pair.Key.statType == stat)
                {
                    total += pair.Key.TotalAfter(pair.Value);
                }
            }

            return total;
        }

        public bool Has(StatType stat)
        {
            foreach (CardDefinition card in stackCounts.Keys)
            {
                if (card.statType == stat)
                {
                    return true;
                }
            }

            return false;
        }

        private float Multiplier(StatType stat) => 1f + Total(stat) / 100f;

        public float MeleeDamageMultiplier => Multiplier(StatType.MeleeDamage);
        public float AttackSpeedMultiplier => Multiplier(StatType.AttackSpeed);
        public float ChargeGainMultiplier => Multiplier(StatType.ChargeGain);
        public float SwordArcMultiplier => Multiplier(StatType.SwordArc);
        public float GunDamageMultiplier => Multiplier(StatType.GunDamage);
        public float FireRateMultiplier => Multiplier(StatType.FireRate);
        public float DashDistanceMultiplier => Multiplier(StatType.DashDistance);
        public float DashSpeedMultiplier => Multiplier(StatType.DashSpeed);
        public float MaxHealthMultiplier => Multiplier(StatType.MaxHealth);

        public int ExtraMeterSlots => Mathf.RoundToInt(Total(StatType.ExtraMeterSlot));

        public bool HasRefund => Has(StatType.Refund);

        public float LifeStealPercent
        {
            get
            {
                float cap = economy != null ? economy.lifeStealCapPercent : 10f;
                return Mathf.Min(Total(StatType.LifeSteal), cap);
            }
        }

        public float SwordKillHeal
        {
            get
            {
                float total = 0f;
                foreach (CardDefinition card in stackCounts.Keys)
                {
                    total += card.killHeal;
                }
                return total;
            }
        }

        public bool HasFreeShot => Has(StatType.FreeShot);
        public bool HasLastStand => Has(StatType.LastStand);
        public float SecondWindSeconds => Total(StatType.SecondWind);
        public float ReflectPercent => Total(StatType.Reflect);

        public CardEconomyConfig Economy => economy;

        public float LifeStealMaxHealPercent => economy != null ? economy.lifeStealMaxHealPercent : 10f;

        public float DashCooldown(float baseCooldown)
        {
            float floor = economy != null ? economy.dashCooldownFloor : 1.2f;
            float reduced = baseCooldown * (1f - Total(StatType.DashCooldown) / 100f);
            return Mathf.Max(reduced, Mathf.Min(floor, baseCooldown));
        }
    }
}
