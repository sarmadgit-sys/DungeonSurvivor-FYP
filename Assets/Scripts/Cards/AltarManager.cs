using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using DungeonSurvivor.Audio;
using DungeonSurvivor.Core;
using DungeonSurvivor.Player;
using DungeonSurvivor.Waves;

namespace DungeonSurvivor.Cards
{
    public class AltarManager : MonoBehaviour
    {
        [SerializeField] private AltarConfig config;
        [SerializeField] private WaveManager waveManager;

        private EssenceWallet playerEssenceWallet;
        private PlayerStatModifiers playerStatModifiers;
        private PlayerHealth playerHealth;

        public event Action<CardDefinition[]> OnCardsOffered;
        public event Action<int> OnPurchaseFailed;
        public event Action<CardDefinition> OnCardPurchased;
        public event Action OnCardsClosed;
        public event Action<int> OnPendingCountChanged;

        private readonly List<Offer> pendingOffers = new List<Offer>();

        private class Offer
        {
            public CardDefinition[] cards;
            public bool bossPrep;
            public bool rerolled;
        }

        public event Action<bool> OnRerollAvailableChanged;
        public bool CanReroll => isOpen && pendingOffers.Count > 0 && !pendingOffers[0].rerolled;
        private int affordLimit;
        private bool isOpen;

        private bool isBossPrepRoll;
        private int offersRolled;
        private bool guaranteedSeen;

        private static readonly CardRarity[] AllRarities = (CardRarity[])Enum.GetValues(typeof(CardRarity));

        public int PendingOfferCount => pendingOffers.Count;
        public bool IsOpen => isOpen;

        private void Awake()
        {
            GameObject playerGo = GameObject.FindWithTag("Player");
            if (playerGo != null)
            {
                playerEssenceWallet = playerGo.GetComponent<EssenceWallet>();
                playerStatModifiers = playerGo.GetComponent<PlayerStatModifiers>();
                playerHealth = playerGo.GetComponent<PlayerHealth>();
            }
        }

        private void OnEnable()
        {
            if (waveManager != null)
            {
                waveManager.OnWaveCleared += HandleWaveCleared;
            }
        }

        private void OnDisable()
        {
            if (waveManager != null)
            {
                waveManager.OnWaveCleared -= HandleWaveCleared;
            }
        }

        private void Update()
        {
            bool playerDead = playerHealth != null && playerHealth.IsDead;
            if (Keyboard.current == null || Time.timeScale == 0f || playerDead)
            {
                return;
            }

            if (isOpen && Keyboard.current.rKey.wasPressedThisFrame)
            {
                RerollCurrentOffer();
            }

            if (Keyboard.current.gKey.wasPressedThisFrame)
            {
                if (isOpen)
                {
                    Close();
                }
                else
                {
                    Open();
                }
            }
        }

        private void HandleWaveCleared(int waveNumber)
        {
            bool bossPrep = waveManager != null && waveManager.NextBoss != null;
            pendingOffers.Add(new Offer { cards = RollOffer(bossPrep), bossPrep = bossPrep });
            OnPendingCountChanged?.Invoke(pendingOffers.Count);

            if (!isOpen)
            {
                Open();
            }
        }

        private CardDefinition[] RollOffer(bool bossPrep)
        {
            CardEconomyConfig economy = config.economy;
            isBossPrepRoll = bossPrep;
            RarityOdds odds = isBossPrepRoll ? economy.bossPrepOdds : economy.normalOdds;
            SetAffordLimit();

            List<CardDefinition> offer = new List<CardDefinition>();
            for (int i = 0; i < config.drawCount; i++)
            {
                CardDefinition card = DrawCardAffordable(odds, offer);
                if (card == null)
                {
                    break;
                }
                offer.Add(card);
            }

            offersRolled++;
            ApplyGuarantee(offer);
            if (isBossPrepRoll)
            {
                AddBossPrepCards(offer);
            }
            return offer.ToArray();
        }

        private bool IsOfferable(CardDefinition card, List<CardDefinition> alreadyInOffer)
        {
            return card != null
                && card.isImplemented
                && !alreadyInOffer.Contains(card)
                && !card.bossPrepOnly
                && !card.IsMaxed(playerStatModifiers.GetStackCount(card))
                && CostOf(card) <= affordLimit;
        }

        private void SetAffordLimit()
        {
            int essence = playerEssenceWallet != null ? playerEssenceWallet.CurrentEssence : 0;
            affordLimit = essence + config.economy.affordabilitySlack;
        }

        private CardDefinition DrawCardAffordable(RarityOdds odds, List<CardDefinition> exclude)
        {
            CardDefinition card = DrawCard(odds, exclude);
            if (card == null)
            {
                int saved = affordLimit;
                affordLimit = int.MaxValue;
                card = DrawCard(odds, exclude);
                affordLimit = saved;
            }
            return card;
        }

        public void RerollCurrentOffer()
        {
            if (!CanReroll)
            {
                return;
            }

            if (AudioManager.Library != null) AudioManager.Play(AudioManager.Library.cardReroll);

            Offer current = pendingOffers[0];
            List<CardDefinition> kept = new List<CardDefinition>();
            List<CardDefinition> old = new List<CardDefinition>();
            foreach (CardDefinition card in current.cards)
            {
                bool locked = card.bossPrepOnly || card == config.economy.guaranteedCard;
                (locked ? kept : old).Add(card);
            }

            isBossPrepRoll = current.bossPrep;
            RarityOdds odds = current.bossPrep ? config.economy.bossPrepOdds : config.economy.normalOdds;
            SetAffordLimit();

            List<CardDefinition> result = new List<CardDefinition>(kept);
            while (result.Count < config.drawCount)
            {
                List<CardDefinition> exclude = new List<CardDefinition>(result);
                exclude.AddRange(old);
                CardDefinition card = DrawCardAffordable(odds, exclude) ?? DrawCardAffordable(odds, result);
                if (card == null)
                {
                    break;
                }
                result.Add(card);
            }

            current.cards = result.ToArray();
            current.rerolled = true;
            OnCardsOffered?.Invoke(current.cards);
            OnRerollAvailableChanged?.Invoke(false);
        }

        private CardDefinition DrawCard(RarityOdds odds, List<CardDefinition> alreadyInOffer)
        {
            float totalOdds = 0f;
            foreach (CardRarity rarity in AllRarities)
            {
                if (HasOfferable(rarity, alreadyInOffer))
                {
                    totalOdds += odds.For(rarity);
                }
            }

            if (totalOdds <= 0f)
            {
                return null;
            }

            float roll = UnityEngine.Random.Range(0f, totalOdds);
            CardRarity chosen = CardRarity.Common;
            foreach (CardRarity rarity in AllRarities)
            {
                if (!HasOfferable(rarity, alreadyInOffer))
                {
                    continue;
                }

                chosen = rarity;
                roll -= odds.For(rarity);
                if (roll < 0f)
                {
                    break;
                }
            }

            float totalWeight = 0f;
            foreach (CardDefinition card in config.cardPool)
            {
                if (card != null && card.rarity == chosen && IsOfferable(card, alreadyInOffer))
                {
                    totalWeight += CardWeight(card);
                }
            }

            roll = UnityEngine.Random.Range(0f, totalWeight);
            CardDefinition picked = null;
            foreach (CardDefinition card in config.cardPool)
            {
                if (card == null || card.rarity != chosen || !IsOfferable(card, alreadyInOffer))
                {
                    continue;
                }

                picked = card;
                roll -= CardWeight(card);
                if (roll < 0f)
                {
                    break;
                }
            }

            return picked;
        }

        private float CardWeight(CardDefinition card)
        {
            int owned = playerStatModifiers.GetStackCount(card);
            return Mathf.Pow(config.economy.ownedStackWeight, owned);
        }

        private bool HasOfferable(CardRarity rarity, List<CardDefinition> alreadyInOffer)
        {
            foreach (CardDefinition card in config.cardPool)
            {
                if (card != null && card.rarity == rarity && IsOfferable(card, alreadyInOffer))
                {
                    return true;
                }
            }

            return false;
        }

        private void ApplyGuarantee(List<CardDefinition> offer)
        {
            CardDefinition guaranteed = config.economy.guaranteedCard;
            if (guaranteed == null)
            {
                return;
            }

            if (offer.Contains(guaranteed))
            {
                guaranteedSeen = true;
                return;
            }

            bool due = !guaranteedSeen && offersRolled >= config.economy.guaranteeByOffer;
            if (due && IsOfferable(guaranteed, offer))
            {
                if (offer.Count < config.drawCount)
                {
                    offer.Add(guaranteed);
                }
                else
                {
                    offer[UnityEngine.Random.Range(0, offer.Count)] = guaranteed;
                }
                guaranteedSeen = true;
            }
        }

        private void AddBossPrepCards(List<CardDefinition> offer)
        {
            foreach (CardDefinition card in config.cardPool)
            {
                if (card == null || !card.bossPrepOnly || !card.isImplemented
                    || offer.Contains(card) || IsMaxed(card))
                {
                    continue;
                }

                if (offer.Count < config.drawCount)
                {
                    offer.Add(card);
                    continue;
                }

                List<int> replaceable = new List<int>();
                for (int i = 0; i < offer.Count; i++)
                {
                    if (offer[i] != config.economy.guaranteedCard && !offer[i].bossPrepOnly)
                    {
                        replaceable.Add(i);
                    }
                }

                if (replaceable.Count > 0)
                {
                    offer[replaceable[UnityEngine.Random.Range(0, replaceable.Count)]] = card;
                }
            }
        }

        public IReadOnlyList<CardDefinition> CardPool => config.cardPool;

        public int CostOf(CardDefinition card) => config.economy.CostOf(card, playerStatModifiers.GetStackCount(card));

        public bool IsMaxed(CardDefinition card) => card.IsMaxed(playerStatModifiers.GetStackCount(card));

        private void Open()
        {
            if (isOpen || pendingOffers.Count == 0)
            {
                return;
            }

            isOpen = true;
            if (AudioManager.Library != null) AudioManager.Play(AudioManager.Library.altarOpen);

            GameplayInputLock.Lock();

            OnCardsOffered?.Invoke(pendingOffers[0].cards);
            OnRerollAvailableChanged?.Invoke(CanReroll);
        }

        private void Close()
        {
            if (!isOpen)
            {
                return;
            }

            isOpen = false;
            GameplayInputLock.Unlock();
            OnCardsClosed?.Invoke();
        }

        public void PurchaseCard(int index)
        {
            if (!isOpen || pendingOffers.Count == 0)
            {
                return;
            }

            CardDefinition[] offer = pendingOffers[0].cards;
            if (index < 0 || index >= offer.Length)
            {
                return;
            }

            CardDefinition card = offer[index];
            if (IsMaxed(card) || !playerEssenceWallet.TrySpend(CostOf(card)))
            {
                if (AudioManager.Library != null) AudioManager.Play(AudioManager.Library.cardDenied);
                OnPurchaseFailed?.Invoke(index);
                return;
            }

            playerStatModifiers.ApplyCard(card);

            if (card.statType == StatType.HealNow && playerHealth != null)
            {
                playerHealth.Heal(playerHealth.MaxHealth * card.firstStackValue / 100f);
            }
            if (AudioManager.Library != null) AudioManager.Play(AudioManager.Library.cardBought);
            OnCardPurchased?.Invoke(card);

            pendingOffers.RemoveAt(0);
            OnPendingCountChanged?.Invoke(pendingOffers.Count);

            if (pendingOffers.Count > 0)
            {
                OnCardsOffered?.Invoke(pendingOffers[0].cards);
                OnRerollAvailableChanged?.Invoke(CanReroll);
            }
            else
            {
                Close();
            }
        }
    }
}
