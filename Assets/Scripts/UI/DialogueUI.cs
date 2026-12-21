using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using DungeonSurvivor.Core;

namespace DungeonSurvivor.UI
{
    [RequireComponent(typeof(UIDocument))]
    public class DialogueUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        private static int closedOnFrame = -1;

        public static bool BlocksEscape => IsOpen || closedOnFrame == Time.frameCount;

        private enum Mode { Menu, Lines }

        private UIDocument document;
        private VisualElement root;
        private Label speakerLabel;
        private Label textLabel;
        private Label hintLabel;
        private VisualElement topicList;
        private MenuNavigator navigator;

        private DialogueData data;
        private Mode mode;
        private int topicIndex;
        private int lineIndex;

        private int ignoreInputUntilFrame = -1;

        private void Awake()
        {
            IsOpen = false;
            closedOnFrame = -1;
            document = GetComponent<UIDocument>();
            BindUi();
        }

        private void BindUi()
        {
            root = document.rootVisualElement;
            speakerLabel = root.Q<Label>("DialogueSpeaker");
            textLabel = root.Q<Label>("DialogueText");
            hintLabel = root.Q<Label>("DialogueHint");
            topicList = root.Q("DialogueTopics");

            root.RegisterCallback<ClickEvent>(evt => OnScreenClicked());

            if (IsOpen && data != null)
            {
                Render();
            }
            else
            {
                root.style.display = DisplayStyle.None;
            }
        }

        public void Open(DialogueData dialogue)
        {
            if (IsOpen || dialogue == null)
            {
                return;
            }

            data = dialogue;
            IsOpen = true;

            GameplayInputLock.Lock();
            UiCursor.RequestVisible();

            root.style.display = DisplayStyle.Flex;
            ShowMenu();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            closedOnFrame = Time.frameCount;
            root.style.display = DisplayStyle.None;
            GameplayInputLock.Unlock();
            UiCursor.ReleaseVisible();
        }

        private void ShowMenu()
        {
            mode = Mode.Menu;
            ignoreInputUntilFrame = Time.frameCount;
            Render();
        }

        private void ShowTopic(int index)
        {
            if (data.topics[index].lines.Count == 0)
            {
                return;
            }

            mode = Mode.Lines;
            topicIndex = index;
            lineIndex = 0;
            ignoreInputUntilFrame = Time.frameCount;
            Render();
        }

        private void NextLine()
        {
            lineIndex++;
            if (lineIndex >= data.topics[topicIndex].lines.Count)
            {
                ShowMenu();
                return;
            }

            Render();
        }

        private void Render()
        {
            speakerLabel.text = data.speakerName;

            if (mode == Mode.Lines)
            {
                var lines = data.topics[topicIndex].lines;
                textLabel.text = lines[lineIndex];
                topicList.style.display = DisplayStyle.None;
                hintLabel.text = (lineIndex + 1) + " / " + lines.Count + "      E or Click - next      Esc - back";
                return;
            }

            textLabel.text = data.greeting;
            topicList.style.display = DisplayStyle.Flex;
            hintLabel.text = "Choose a topic      Esc - leave";
            BuildTopicButtons();
        }

        private void BuildTopicButtons()
        {
            topicList.Clear();

            navigator = new MenuNavigator();

            for (int i = 0; i < data.topics.Count; i++)
            {
                int topic = i;
                navigator.AddRow(MakeTopicButton(data.topics[i].title), () => ShowTopic(topic));
            }

            navigator.AddRow(MakeTopicButton(data.farewellLabel), Close);
            navigator.Activate();
        }

        private VisualElement MakeTopicButton(string title)
        {
            var row = new VisualElement();
            row.AddToClassList("ds-row");
            row.AddToClassList("ds-dlg-topic");

            var label = new Label(title);
            label.AddToClassList("ds-row-label");
            label.pickingMode = PickingMode.Ignore;
            row.Add(label);

            var rule = new VisualElement();
            rule.AddToClassList("ds-row-rule");
            rule.pickingMode = PickingMode.Ignore;
            var glow = new VisualElement();
            glow.AddToClassList("ds-row-rule-glow");
            glow.pickingMode = PickingMode.Ignore;
            var line = new VisualElement();
            line.AddToClassList("ds-row-rule-line");
            line.pickingMode = PickingMode.Ignore;
            rule.Add(glow);
            rule.Add(line);
            row.Add(rule);

            topicList.Add(row);
            return row;
        }

        private void OnScreenClicked()
        {
            if (IsOpen && mode == Mode.Lines && Time.frameCount > ignoreInputUntilFrame)
            {
                NextLine();
            }
        }

        private void Update()
        {
            if (document.rootVisualElement != null && document.rootVisualElement != root)
            {
                BindUi();
            }

            Keyboard keyboard = Keyboard.current;
            if (!IsOpen || keyboard == null || Time.frameCount <= ignoreInputUntilFrame)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (mode == Mode.Lines)
                {
                    ShowMenu();
                }
                else
                {
                    Close();
                }

                return;
            }

            if (mode == Mode.Lines)
            {
                if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                {
                    NextLine();
                }
            }
            else
            {
                navigator.HandleKeyboard();
            }
        }

        private void OnDestroy()
        {
            if (IsOpen)
            {
                Close();
            }
        }
    }
}
