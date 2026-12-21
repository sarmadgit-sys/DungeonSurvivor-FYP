using UnityEngine;
using UnityEngine.Serialization;

namespace DungeonSurvivor.Cards
{
    public enum StatType
    {
        MeleeDamage = 0,
        DashDistance = 1,

        AttackSpeed = 2,
        ChargeGain = 3,
        SwordArc = 4,
        LifeSteal = 5,
        Ignite = 6,
        BlastOnBurningKill = 7,

        GunDamage = 8,
        FireRate = 9,
        ExtraMeterSlot = 10,
        Refund = 11,
        Piercing = 12,
        FreeShot = 13,

        DashSpeed = 14,
        DashCooldown = 15,
        MaxHealth = 16,
        SecondWind = 17,
        Reflect = 18,
        LastStand = 19,

        HealNow = 20,
    }

    public enum CardCategory
    {
        Player,
        Sword,
        Gun,
    }

    public enum CardRarity
    {
        Common,
        Rare,
        Legendary,
    }

    [CreateAssetMenu(fileName = "CardDefinition", menuName = "Dungeon Survivor/Card Definition")]
    public class CardDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string id = "card_id";
        [FormerlySerializedAs("cardName")] public string displayName = "Card";

        [FormerlySerializedAs("description")] [TextArea] public string descriptionTemplate = "";
        public string unit = "%";

        public CardCategory category = CardCategory.Player;
        public CardRarity rarity = CardRarity.Common;

        [FormerlySerializedAs("essenceCost")] public int cost = 0;

        [Header("Effect")]
        public StatType statType;
        [FormerlySerializedAs("percentIncrease")] public float firstStackValue = 5f;
        [Range(0.1f, 1f)] public float decayRate = 1f;

        public int maxStacks = 4;

        public float hardCap = 0f;

        public float killHeal = 0f;

        [Header("Shop rules")]
        public bool bossPrepOnly = false;

        public float costGrowth = 1f;

        public bool showTotal = true;

        public bool isImplemented = true;

        public int StackLimit => maxStacks <= 0 ? 1 : maxStacks;

        public bool IsMaxed(int ownedStacks) => ownedStacks >= StackLimit;

        public float ValueOfStack(int n)
        {
            return firstStackValue * Mathf.Pow(decayRate, n - 1);
        }

        public float TotalAfter(int stacks)
        {
            float total = 0f;
            for (int n = 1; n <= stacks; n++)
            {
                total += ValueOfStack(n);
            }

            return hardCap > 0f ? Mathf.Min(total, hardCap) : total;
        }

        public string BuildDescription(int ownedStacks)
        {
            float added = TotalAfter(ownedStacks + 1) - TotalAfter(ownedStacks);

            string text = descriptionTemplate.Replace("{value}", added.ToString("0.#"));
            if (showTotal && ownedStacks > 0 && maxStacks > 1)
            {
                text += " (total " + TotalAfter(ownedStacks + 1).ToString("0.#") + unit + ")";
            }

            return text;
        }
    }
}
