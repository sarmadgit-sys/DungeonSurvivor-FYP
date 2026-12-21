using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using DungeonSurvivor.Cards;
using DungeonSurvivor.Core;
using DungeonSurvivor.Player;

namespace DungeonSurvivor.Testing
{
    public class DevTools : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private const int EssencePerPress = 100;

        private PlayerHealth health;
        private PlayerStatModifiers stats;
        private EssenceWallet wallet;
        private AltarManager altar;

        private UIDocument document;
        private VisualElement pickerRoot;
        private ScrollView cardList;
        private bool pickerOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateDevTools()
        {
            GameObject go = new GameObject("DevTools (testing)");
            go.AddComponent<DevTools>();
            DontDestroyOnLoad(go);
        }

        private void Update()
        {
            FindSceneObjects();

            if (pickerOpen && (altar == null || !altar.IsOpen))
            {
                ClosePicker();
            }

            if (Keyboard.current == null || !Keyboard.current.nKey.wasPressedThisFrame)
            {
                return;
            }

            if (pickerOpen)
            {
                ClosePicker();
            }
            else if (altar != null && altar.IsOpen)
            {
                OpenPicker();
            }
            else if (health != null)
            {
                health.Heal(health.MaxHealth);
                wallet?.AddEssence(EssencePerPress);
                Debug.Log("[DevTools] Health refilled, +" + EssencePerPress + " Essence (N)", this);
            }
        }

        private void FindSceneObjects()
        {
            if (health == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null)
                {
                    health = player.GetComponent<PlayerHealth>();
                    stats = player.GetComponent<PlayerStatModifiers>();
                    wallet = player.GetComponent<EssenceWallet>();
                }
            }

            if (altar == null)
            {
                altar = FindFirstObjectByType<AltarManager>();
            }
        }

        private void OpenPicker()
        {
            if (document == null && !BuildPicker())
            {
                return;
            }

            RefreshList();
            pickerRoot.style.display = DisplayStyle.Flex;
            pickerOpen = true;
        }

        private void ClosePicker()
        {
            if (pickerRoot != null)
            {
                pickerRoot.style.display = DisplayStyle.None;
            }
            pickerOpen = false;
        }

        private bool BuildPicker()
        {
            UIDocument any = FindFirstObjectByType<UIDocument>();
            if (any == null || any.panelSettings == null)
            {
                return false;
            }

            PanelSettings panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = any.panelSettings.themeStyleSheet;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.sortingOrder = 100;

            document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = panel;

            pickerRoot = new VisualElement();
            pickerRoot.style.position = Position.Absolute;
            pickerRoot.style.left = 0;
            pickerRoot.style.top = 0;
            pickerRoot.style.right = 0;
            pickerRoot.style.bottom = 0;
            pickerRoot.style.alignItems = Align.Center;
            pickerRoot.style.justifyContent = Justify.Center;
            pickerRoot.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
            pickerRoot.pickingMode = PickingMode.Position;

            VisualElement box = new VisualElement();
            box.style.width = 640;
            box.style.height = 820;
            box.style.backgroundColor = new Color(0.1f, 0.1f, 0.12f, 0.97f);
            box.style.paddingLeft = 16;
            box.style.paddingRight = 16;
            box.style.paddingTop = 12;
            box.style.paddingBottom = 12;

            Label title = new Label("TEST: click a card to get it free (N closes)");
            title.style.fontSize = 22;
            title.style.color = Color.white;
            title.style.marginBottom = 10;
            box.Add(title);

            cardList = new ScrollView(ScrollViewMode.Vertical);
            cardList.style.flexGrow = 1;
            box.Add(cardList);

            pickerRoot.Add(box);
            document.rootVisualElement.Add(pickerRoot);
            return true;
        }

        private void RefreshList()
        {
            cardList.Clear();
            foreach (CardDefinition card in altar.CardPool)
            {
                if (card == null || !card.isImplemented)
                {
                    continue;
                }

                int owned = stats.GetStackCount(card);
                string text = card.displayName + "  (" + card.rarity + ", " + card.category + ")  " + owned + "/" + card.StackLimit;
                if (card.IsMaxed(owned))
                {
                    text += "  - maxed";
                }

                CardDefinition chosen = card;
                Button button = new Button(() => Give(chosen)) { text = text };
                button.style.fontSize = 18;
                button.style.height = 36;
                button.style.unityTextAlign = TextAnchor.MiddleLeft;
                button.SetEnabled(!card.IsMaxed(owned));
                cardList.Add(button);
            }
        }

        private void Give(CardDefinition card)
        {
            stats.ApplyCard(card);
            if (card.statType == StatType.HealNow)
            {
                health.Heal(health.MaxHealth * card.firstStackValue / 100f);
            }

            Debug.Log("[DevTools] Gave card " + card.displayName, this);
            RefreshList();
        }
#endif
    }
}
