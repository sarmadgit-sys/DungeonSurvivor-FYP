using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using DungeonSurvivor.Audio;
using DungeonSurvivor.Core;

namespace DungeonSurvivor.UI
{
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuUI : MonoBehaviour
    {
        private const string SelectedClass = "mm-item--selected";
        private const string PressedClass = "mm-item--pressed";

        [SerializeField] private SettingsUI settingsUI;

        [SerializeField] private float pressFlashSeconds = 0.12f;

        private VisualElement root;
        private UIDocument document;

        private Button[] items;
        private Action[] actions;

        private int selectedIndex = -1;
        private bool isActivating;
        private bool isSettingsOpen;
        private int ignoreInputUntilFrame = -1;

        private void Awake()
        {
            document = GetComponent<UIDocument>();
            BindUi();
        }

        private void BindUi()
        {
            root = document.rootVisualElement;
            selectedIndex = -1;
            isActivating = false;

            items = new[]
            {
                root.Q<Button>("ContinueButton"),
                root.Q<Button>("NewGameButton"),
                root.Q<Button>("LoadGameButton"),
                root.Q<Button>("OptionsButton"),
                root.Q<Button>("QuitButton"),
            };

            actions = new Action[] { null, StartNewGame, null, OpenSettings, QuitGame };

            items[0].SetEnabled(false);
            items[2].SetEnabled(false);

            for (int i = 0; i < items.Length; i++)
            {
                int index = i;

                items[i].focusable = false;

                items[i].clicked += () => Activate(index);

                items[i].RegisterCallback<PointerEnterEvent>(evt => SelectWithSound(index));
            }

            SelectFirstEnabled();
        }

        private void OnEnable()
        {
            UiCursor.RequestVisible();
        }

        private void OnDisable()
        {
            UiCursor.ReleaseVisible();
        }

        private void Update()
        {
            if (document.rootVisualElement != null && document.rootVisualElement != root)
            {
                BindUi();
            }

            if (isSettingsOpen || isActivating || Keyboard.current == null || Time.frameCount <= ignoreInputUntilFrame)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;

            if (keyboard.downArrowKey.wasPressedThisFrame)
            {
                MoveSelection(1);
            }
            else if (keyboard.upArrowKey.wasPressedThisFrame)
            {
                MoveSelection(-1);
            }
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                Activate(selectedIndex);
            }
        }

        private void SelectFirstEnabled()
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].enabledSelf)
                {
                    Select(i);
                    return;
                }
            }
        }

        private void MoveSelection(int direction)
        {
            int index = selectedIndex;

            for (int step = 0; step < items.Length; step++)
            {
                index = (index + direction + items.Length) % items.Length;

                if (items[index].enabledSelf)
                {
                    SelectWithSound(index);
                    return;
                }
            }
        }

        private void SelectWithSound(int index)
        {
            if (index != selectedIndex && !isActivating && AudioManager.Library != null)
            {
                AudioManager.Play(AudioManager.Library.uiMove);
            }
            Select(index);
        }

        private void Select(int index)
        {
            if (index == selectedIndex || isActivating)
            {
                return;
            }

            if (selectedIndex >= 0)
            {
                items[selectedIndex].RemoveFromClassList(SelectedClass);
            }

            selectedIndex = index;
            items[selectedIndex].AddToClassList(SelectedClass);
        }

        private void Activate(int index)
        {
            if (isActivating || index < 0 || !items[index].enabledSelf || actions[index] == null)
            {
                return;
            }

            if (AudioManager.Library != null)
            {
                AudioManager.Play(AudioManager.Library.uiConfirm);
            }

            Select(index);
            isActivating = true;

            Button item = items[index];
            item.AddToClassList(PressedClass);

            long delayMs = (long)(pressFlashSeconds * 1000f);
            item.schedule.Execute(() =>
            {
                item.RemoveFromClassList(PressedClass);
                isActivating = false;
                actions[index]();
            }).StartingIn(delayMs);
        }

        private void StartNewGame()
        {
            RunFlow.StartRun();
        }

        private void OpenSettings()
        {
            if (settingsUI == null)
            {
                return;
            }

            isSettingsOpen = true;
            settingsUI.Open(CloseSettings, "ds-art-back");
        }

        private void CloseSettings()
        {
            isSettingsOpen = false;

            ignoreInputUntilFrame = Time.frameCount;
        }

        private void QuitGame()
        {
            GameSettings.Save();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
