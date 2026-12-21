using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonSurvivor.UI
{
    public class NpcTalkZone : MonoBehaviour
    {
        [SerializeField] private DialogueData dialogue;

        [Tooltip("How close (metres, measured flat on the floor) the player must be to talk.")]
        [SerializeField] private float talkRadius = 2.5f;

        private Transform player;
        private DialogueUI dialogueUI;
        private void Start()
        {
            dialogueUI = FindFirstObjectByType<DialogueUI>();
            if (dialogueUI == null)
            {
                Debug.LogWarning("NpcTalkZone: no DialogueUI in the scene, " + name + " can't talk.");
            }
        }

        private void Update()
        {
            if (player == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p == null) return;
                player = p.transform;
            }

            Vector3 offset = player.position - transform.position;
            offset.y = 0f;

            bool inRange = offset.magnitude <= talkRadius
                && !Core.GameplayInputLock.IsLocked
                && dialogueUI != null && dialogue != null;
            if (!inRange)
            {
                InteractPrompt.Hide(this);
                return;
            }

            InteractPrompt.Show(this, "E", "Talk to " + dialogue.speakerName);

            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                InteractPrompt.Hide(this);
                dialogueUI.Open(dialogue);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.7f, 0.5f, 1f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, talkRadius);
        }
    }
}
