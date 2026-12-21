using System.Collections.Generic;
using UnityEngine;

namespace DungeonSurvivor.UI
{
    [CreateAssetMenu(menuName = "Dungeon Survivor/Dialogue", fileName = "NewDialogue")]
    public class DialogueData : ScriptableObject
    {
        [System.Serializable]
        public class Topic
        {
            [Tooltip("The clickable button text in the topic menu.")]
            public string title = "New topic";

            [Tooltip("Shown one at a time; E, Enter or a click goes to the next.")]
            [TextArea(2, 5)]
            public List<string> lines = new List<string>();
        }

        [Tooltip("Shown as the title of the dialogue box.")]
        public string speakerName = "The Maiden";

        [Tooltip("Shown above the topic menu.")]
        [TextArea(2, 4)]
        public string greeting = "Ask, and I will tell you what I can.";

        public List<Topic> topics = new List<Topic>();

        [Tooltip("Text of the last button, which closes the conversation.")]
        public string farewellLabel = "Farewell";
    }
}
