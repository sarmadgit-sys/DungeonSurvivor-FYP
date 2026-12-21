using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using DungeonSurvivor.Audio;
using DungeonSurvivor.Cards;
using DungeonSurvivor.Core;
using DungeonSurvivor.Waves;

namespace DungeonSurvivor.UI
{
    [RequireComponent(typeof(UIDocument))]
    public class AltarUI : MonoBehaviour
    {
        private const string OpenClass = "alt-root--open";
        private const string SelectedClass = "alt-card--selected";
        private const string LockedClass = "alt-card--locked";
        private const string DeniedClass = "alt-card--denied";

        [SerializeField] private AltarManager altarManager;
        [SerializeField] private WaveManager waveManager;

        [SerializeField] private float purchaseDelaySeconds = 0.6f;
        private float openedAtTime;

        private VisualElement root;
        private UIDocument document;
        private VisualElement altarRoot;
        private Label timerLabel;
        private Label pendingLabel;
        private Label hintLabel;
        private CardSlot[] cardSlots;

        private CardDefinition[] offeredCards;
        private EssenceWallet essenceWallet;
        private PlayerStatModifiers statModifiers;

        private int selectedIndex = -1;
        private bool isShowing;

        private struct CardSlot
        {
            public VisualElement card;
            public Label title;
            public Label description;
            public Label owned;
            public Label cost;
        }

        private void Awake()
        {
            document = GetComponent<UIDocument>();
            BindUi();

            GameObject playerGo = GameObject.FindWithTag("Player");
            if (playerGo != null)
            {
                essenceWallet = playerGo.GetComponent<EssenceWallet>();
                statModifiers = playerGo.GetComponent<PlayerStatModifiers>();
            }

            Hide();
        }

        private void BindUi()
        {
            root = document.rootVisualElement;
            selectedIndex = -1;
            altarRoot = root.Q("AltarRoot");
            timerLabel = root.Q<Label>("TimerLabel");
            pendingLabel = root.Q<Label>("PendingLabel");
            hintLabel = root.Q<Label>("HintLabel");

            cardSlots = new CardSlot[3];
            for (int i = 0; i < cardSlots.Length; i++)
            {
                VisualElement card = root.Q("Card" + i);
                cardSlots[i] = new CardSlot
                {
                    card = card,
                    title = card.Q<Label>("TitleLabel"),
                    description = card.Q<Label>("DescriptionLabel"),
                    owned = card.Q<Label>("OwnedLabel"),
                    cost = card.Q<Label>("CostLabel"),
                };

                int index = i;
                card.RegisterCallback<PointerEnterEvent>(evt => SelectWithSound(index));
                card.RegisterCallback<ClickEvent>(evt =>
                {
                    if (evt.clickCount >= 2)
                    {
                        TryBuy(index);
                    }
                    else
                    {
                        Select(index);
                    }
                });
            }
        }

        private void HandleTreeRebuilt()
        {
            BindUi();

            if (isShowing && offeredCards != null)
            {
                HandleCardsOffered(offeredCards);
            }
            else
            {
                root.style.display = DisplayStyle.None;
            }
        }

        private void OnEnable()
        {
            altarManager.OnCardsOffered += HandleCardsOffered;
            altarManager.OnCardsClosed += HandleCardsClosed;
            altarManager.OnPurchaseFailed += FlashDenied;
            altarManager.OnPendingCountChanged += RefreshPendingLabel;
        }

        private void OnDisable()
        {
            altarManager.OnCardsOffered -= HandleCardsOffered;
            altarManager.OnCardsClosed -= HandleCardsClosed;
            altarManager.OnPurchaseFailed -= FlashDenied;
            altarManager.OnPendingCountChanged -= RefreshPendingLabel;
        }

        private void Update()
        {
            if (document.rootVisualElement != null && document.rootVisualElement != root)
            {
                HandleTreeRebuilt();
            }

            if (!isShowing)
            {
                return;
            }

            if (waveManager != null)
            {
                string upNext = waveManager.NextBoss != null ? waveManager.NextBoss.DisplayName + " approaches in " : "Next wave in ";
                if (waveManager.IsWaitingForNextRoom)
                {
                    timerLabel.text = "The gate to the next room is open";
                }
                else
                {
                    timerLabel.text = waveManager.IsShopTimerActive
                        ? upNext + Mathf.CeilToInt(waveManager.ShopTimeRemaining)
                        : "Wave " + waveManager.CurrentWaveNumber + " has begun!";
                }
            }

            if (Time.timeScale == 0f || Keyboard.current == null)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard.leftArrowKey.wasPressedThisFrame)
            {
                SelectWithSound(Mathf.Max(0, selectedIndex - 1));
            }
            else if (keyboard.rightArrowKey.wasPressedThisFrame)
            {
                SelectWithSound(Mathf.Min(cardSlots.Length - 1, selectedIndex + 1));
            }
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                TryBuy(selectedIndex);
            }
        }

        private void HandleCardsOffered(CardDefinition[] cards)
        {
            offeredCards = cards;
            int essence = essenceWallet != null ? essenceWallet.CurrentEssence : 0;

            for (int i = 0; i < cardSlots.Length; i++)
            {
                CardSlot slot = cardSlots[i];

                slot.card.style.display = i < cards.Length ? DisplayStyle.Flex : DisplayStyle.None;
                if (i >= cards.Length)
                {
                    continue;
                }

                CardDefinition card = cards[i];
                int stacks = statModifiers != null ? statModifiers.GetStackCount(card) : 0;
                int cost = altarManager.CostOf(card);
                bool maxed = altarManager.IsMaxed(card);

                slot.title.text = card.displayName;

                slot.description.text = card.BuildDescription(stacks);
                slot.cost.text = maxed ? "Maxed" : cost + " Essence";
                slot.owned.text = card.maxStacks > 1 ? "Owned " + stacks + "/" + card.maxStacks : "Owned";
                slot.owned.style.display = stacks > 0 ? DisplayStyle.Flex : DisplayStyle.None;

                slot.card.EnableInClassList("alt-cat-player", card.category == CardCategory.Player);
                slot.card.EnableInClassList("alt-cat-sword", card.category == CardCategory.Sword);
                slot.card.EnableInClassList("alt-cat-gun", card.category == CardCategory.Gun);
                slot.card.EnableInClassList("alt-rarity-rare", card.rarity == CardRarity.Rare);
                slot.card.EnableInClassList("alt-rarity-legendary", card.rarity == CardRarity.Legendary);
                slot.card.EnableInClassList(LockedClass, maxed || essence < cost);
            }

            RefreshPendingLabel(altarManager.PendingOfferCount);

            string hint = "\u2190 \u2192  choose     Enter / Double-click  buy     ";
            hintLabel.text = hint + (altarManager.CanReroll ? "R  reroll (once)     " : "") + "G  close";
            Show();
        }

        private void RefreshPendingLabel(int pendingCount)
        {
            int waitingBehind = pendingCount - 1;
            pendingLabel.text = "+" + waitingBehind + (waitingBehind == 1 ? " more upgrade waiting" : " more upgrades waiting");
            pendingLabel.style.display = waitingBehind > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void HandleCardsClosed()
        {
            Hide();
        }

        private void SelectWithSound(int index)
        {
            if (index != selectedIndex && index >= 0 && AudioManager.Library != null)
            {
                AudioManager.Play(AudioManager.Library.cardBrowse);
            }
            Select(index);
        }

        private void Select(int index)
        {
            if (index == selectedIndex || index < 0)
            {
                return;
            }

            if (selectedIndex >= 0)
            {
                cardSlots[selectedIndex].card.RemoveFromClassList(SelectedClass);
            }

            selectedIndex = index;
            cardSlots[selectedIndex].card.AddToClassList(SelectedClass);
        }

        private void TryBuy(int index)
        {
            if (!isShowing || index < 0 || Time.timeScale == 0f)
            {
                return;
            }

            if (Time.unscaledTime - openedAtTime < purchaseDelaySeconds)
            {
                return;
            }

            if (cardSlots[index].card.ClassListContains(LockedClass))
            {
                FlashDenied(index);
                return;
            }

            altarManager.PurchaseCard(index);
        }

        private void FlashDenied(int index)
        {
            VisualElement card = cardSlots[index].card;
            card.AddToClassList(DeniedClass);
            card.schedule.Execute(() => card.RemoveFromClassList(DeniedClass)).StartingIn(250);
        }

        private void Show()
        {
            root.style.display = DisplayStyle.Flex;
            openedAtTime = Time.unscaledTime;

            altarRoot.RemoveFromClassList(OpenClass);

            if (selectedIndex >= 0)
            {
                cardSlots[selectedIndex].card.RemoveFromClassList(SelectedClass);
                selectedIndex = -1;
            }

            Select(1);

            cardSlots[1].card.AddToClassList("alt-card--delay1");
            cardSlots[2].card.AddToClassList("alt-card--delay2");

            altarRoot.schedule.Execute(() => altarRoot.AddToClassList(OpenClass)).StartingIn(30);
            root.schedule.Execute(() =>
            {
                cardSlots[1].card.RemoveFromClassList("alt-card--delay1");
                cardSlots[2].card.RemoveFromClassList("alt-card--delay2");
            }).StartingIn(500);

            if (!isShowing)
            {
                isShowing = true;

                UiCursor.RequestVisible();
            }
        }

        private void Hide()
        {
            altarRoot.RemoveFromClassList(OpenClass);
            root.style.display = DisplayStyle.None;

            if (isShowing)
            {
                isShowing = false;
                UiCursor.ReleaseVisible();
            }
        }
    }
}
