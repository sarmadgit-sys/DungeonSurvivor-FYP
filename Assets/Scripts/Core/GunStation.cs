using UnityEngine;
using UnityEngine.InputSystem;
using DungeonSurvivor.Combat;

namespace DungeonSurvivor.Core
{
    [RequireComponent(typeof(BoxCollider))]
    public class GunStation : MonoBehaviour
    {
        [SerializeField] private GunConfig gun;

        private BoxCollider zone;
        private Transform player;
        private GunController gunController;

        private void Awake()
        {
            zone = GetComponent<BoxCollider>();
            zone.isTrigger = true;
        }

        private void Update()
        {
            if (player == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p == null) return;
                player = p.transform;
                gunController = p.GetComponent<GunController>();
            }

            bool inRange = zone.bounds.Contains(player.position + Vector3.up * 0.9f) && !GameplayInputLock.IsLocked;
            if (!inRange || gunController == null)
            {
                UI.InteractPrompt.Hide(this);
                return;
            }

            bool equipped = gunController.Config == gun;
            if (equipped) UI.InteractPrompt.Show(this, null, gun.displayName + " equipped");
            else UI.InteractPrompt.Show(this, "G", "Take the " + gun.displayName);

            if (!equipped && Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
            {
                gunController.Equip(gun);
            }
        }

        private void OnDrawGizmos()
        {
            var b = GetComponent<BoxCollider>();
            if (b == null) return;
            Gizmos.color = new Color(1f, 0.7f, 0.3f, 0.35f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(b.center, b.size);
        }
    }
}
