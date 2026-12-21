using UnityEngine;
using UnityEngine.UIElements;

namespace DungeonSurvivor.UI
{
    [RequireComponent(typeof(UIDocument))]
    public class InteractPrompt : MonoBehaviour
    {
        private static InteractPrompt instance;

        private UIDocument document;
        private VisualElement root;
        private VisualElement box;
        private Label keyLabel;
        private VisualElement keyCap;
        private Label actionLabel;

        private object currentOwner;

        private void Awake()
        {
            instance = this;
            document = GetComponent<UIDocument>();
            BindUi();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private void BindUi()
        {
            root = document.rootVisualElement;
            box = root.Q("PromptBox");
            keyCap = root.Q("PromptKey");
            keyLabel = root.Q<Label>("PromptKeyLabel");
            actionLabel = root.Q<Label>("PromptText");
            box.style.display = currentOwner != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void Update()
        {
            if (document.rootVisualElement != null && document.rootVisualElement != root)
            {
                BindUi();
            }
        }

        public static void Show(object owner, string key, string action)
        {
            if (instance == null)
            {
                return;
            }

            instance.currentOwner = owner;
            bool hasKey = !string.IsNullOrEmpty(key);
            instance.keyCap.style.display = hasKey ? DisplayStyle.Flex : DisplayStyle.None;
            instance.keyLabel.text = hasKey ? key : "";
            instance.actionLabel.text = action;
            instance.box.style.display = DisplayStyle.Flex;
        }

        public static void Hide(object owner)
        {
            if (instance == null || instance.currentOwner != owner)
            {
                return;
            }

            instance.currentOwner = null;
            instance.box.style.display = DisplayStyle.None;
        }
    }
}
