using System;
using UnityEngine;

namespace DungeonSurvivor.Cards
{
    [Serializable]
    public class RarityOdds
    {
        public float common = 60f;
        public float rare = 30f;
        public float legendary = 10f;

        public float For(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Rare: return rare;
                case CardRarity.Legendary: return legendary;
                default: return common;
            }
        }
    }

    [CreateAssetMenu(fileName = "CardEconomyConfig", menuName = "Dungeon Survivor/Card Economy Config")]
    public class CardEconomyConfig : ScriptableObject
    {
        [Header("Default prices (Essence) - a card's own cost overrides these")]
        public int commonCost = 30;
        public int rareCost = 70;
        public int legendaryCost = 150;

        [Header("Draw odds")]
        public RarityOdds normalOdds = new RarityOdds();

        public RarityOdds bossPrepOdds = new RarityOdds { common = 35f, rare = 45f, legendary = 20f };

        [Range(0f, 1f)] public float ownedStackWeight = 0.6f;

        public int affordabilitySlack = 40;

        [Header("Guaranteed card")]
        public CardDefinition guaranteedCard;
        public int guaranteeByOffer = 2;

        [Header("Limits on strong stats")]
        public float lifeStealCapPercent = 10f;
        public float lifeStealMaxHealPercent = 10f;
        public float dashCooldownFloor = 1.2f;

        [Header("Effects of the ability cards")]
        public float secondWindSpeedBonus = 0.2f;
        public float secondWindDamageTaken = 0.7f;
        public float lastStandInvulnerability = 1f;
        public int freeShotEvery = 3;

        public int CostOf(CardDefinition card, int owned)
        {
            int basePrice;
            if (card.cost > 0)
            {
                basePrice = card.cost;
            }
            else
            {
                switch (card.rarity)
                {
                    case CardRarity.Rare: basePrice = rareCost; break;
                    case CardRarity.Legendary: basePrice = legendaryCost; break;
                    default: basePrice = commonCost; break;
                }
            }

            return Mathf.RoundToInt(basePrice * Mathf.Pow(card.costGrowth, owned));
        }
    }
}
