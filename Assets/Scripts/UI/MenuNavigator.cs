using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using DungeonSurvivor.Audio;

namespace DungeonSurvivor.UI
{
    public class MenuNavigator
    {
        public const string SelectedClass = "ds-row--selected";

        private class Row
        {
            public VisualElement element;
            public Action submit;
            public Action<int> adjust;
        }

        private readonly List<Row> rows = new List<Row>();
        private int selectedIndex = -1;

        private ScrollView scrollView;
        private const float KeyboardScrollStep = 80f;

        private int ignoreInputUntilFrame = -1;

        public void AttachScrollView(ScrollView view)
        {
            scrollView = view;
        }

        public void AddRow(VisualElement element, Action submit, Action<int> adjust = null)
        {
            Row row = new Row { element = element, submit = submit, adjust = adjust };
            int index = rows.Count;
            rows.Add(row);

            element.RegisterCallback<PointerEnterEvent>(evt =>
            {
                if (index != selectedIndex && element.enabledInHierarchy)
                {
                    PlayUi(AudioManager.Library != null ? AudioManager.Library.uiMove : null);
                }
                Select(index);
            });

            if (submit != null)
            {
                element.RegisterCallback<ClickEvent>(evt =>
                {
                    if (element.enabledInHierarchy)
                    {
                        PlayUi(AudioManager.Library != null ? AudioManager.Library.uiConfirm : null);
                        submit();
                    }
                });
            }
        }

        public void Activate()
        {
            ignoreInputUntilFrame = Time.frameCount;

            if (scrollView != null)
            {
                scrollView.scrollOffset = Vector2.zero;
            }

            if (selectedIndex >= 0)
            {
                rows[selectedIndex].element.RemoveFromClassList(SelectedClass);
                selectedIndex = -1;
            }

            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].element.enabledSelf)
                {
                    Select(i);
                    return;
                }
            }
        }

        public void HandleKeyboard()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || Time.frameCount <= ignoreInputUntilFrame || rows.Count == 0)
            {
                return;
            }

            if (keyboard.downArrowKey.wasPressedThisFrame)
            {
                Move(1);
            }
            else if (keyboard.upArrowKey.wasPressedThisFrame)
            {
                Move(-1);
            }
            else if (keyboard.leftArrowKey.wasPressedThisFrame)
            {
                Adjust(-1);
            }
            else if (keyboard.rightArrowKey.wasPressedThisFrame)
            {
                Adjust(1);
            }
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                Submit();
            }
        }

        private void Select(int index)
        {
            if (index == selectedIndex)
            {
                return;
            }

            if (selectedIndex >= 0)
            {
                rows[selectedIndex].element.RemoveFromClassList(SelectedClass);
            }

            selectedIndex = index;
            VisualElement element = rows[selectedIndex].element;
            element.AddToClassList(SelectedClass);

            if (scrollView != null && scrollView.contentContainer.Contains(element) && element.layout.height > 0f)
            {
                scrollView.ScrollTo(element);
            }
        }

        private void Move(int direction)
        {
            if (scrollView != null && CountEnabledRows() <= 1)
            {
                scrollView.scrollOffset += new Vector2(0f, direction * KeyboardScrollStep);
                return;
            }

            int index = selectedIndex;
            for (int step = 0; step < rows.Count; step++)
            {
                index = (index + direction + rows.Count) % rows.Count;
                if (rows[index].element.enabledSelf)
                {
                    if (index != selectedIndex)
                    {
                        PlayUi(AudioManager.Library != null ? AudioManager.Library.uiMove : null);
                    }
                    Select(index);
                    return;
                }
            }
        }

        private int CountEnabledRows()
        {
            int count = 0;
            foreach (Row row in rows)
            {
                if (row.element.enabledSelf)
                {
                    count++;
                }
            }

            return count;
        }

        private static void PlayUi(SoundCue cue)
        {
            AudioManager.Play(cue);
        }

        private void Adjust(int direction)
        {
            if (selectedIndex < 0 || !rows[selectedIndex].element.enabledSelf)
            {
                return;
            }

            if (rows[selectedIndex].adjust != null)
            {
                PlayUi(AudioManager.Library != null ? AudioManager.Library.uiAdjust : null);
                rows[selectedIndex].adjust(direction);
            }
        }

        private void Submit()
        {
            if (selectedIndex < 0 || !rows[selectedIndex].element.enabledSelf)
            {
                return;
            }

            Row row = rows[selectedIndex];
            if (row.submit != null)
            {
                PlayUi(AudioManager.Library != null ? AudioManager.Library.uiConfirm : null);
                row.submit();
            }
            else
            {
                row.adjust?.Invoke(1);
            }
        }
    }
}
