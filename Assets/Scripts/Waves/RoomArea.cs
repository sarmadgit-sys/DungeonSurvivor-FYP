using UnityEngine;

namespace DungeonSurvivor.Waves
{
    public class RoomArea : MonoBehaviour
    {
        [SerializeField] private int roomNumber = 1;

        [SerializeField] private Transform[] spawnPoints = new Transform[0];

        [SerializeField] private Transform[] bossSpawnPoints = new Transform[0];

        [SerializeField] private RoomDoor entryDoor;
        [SerializeField] private RoomDoor exitDoor;

        [SerializeField] private Vector3 areaCenter = new Vector3(0f, 6f, 0f);
        [SerializeField] private Vector3 areaSize = new Vector3(84f, 14f, 84f);

        public int RoomNumber => roomNumber;
        public Transform[] SpawnPoints => spawnPoints;
        public Transform[] BossSpawnPoints => bossSpawnPoints;
        public RoomDoor EntryDoor => entryDoor;
        public RoomDoor ExitDoor => exitDoor;

        public bool Contains(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition) - areaCenter;
            Vector3 half = areaSize * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        private void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.6f);
            Gizmos.DrawWireCube(areaCenter, areaSize);
            Gizmos.matrix = Matrix4x4.identity;

            Gizmos.color = Color.red;
            foreach (Transform point in spawnPoints)
            {
                if (point != null)
                {
                    Gizmos.DrawSphere(point.position + Vector3.up * 0.5f, 0.5f);
                }
            }

            Gizmos.color = new Color(0.6f, 0.2f, 1f);
            foreach (Transform point in bossSpawnPoints)
            {
                if (point != null)
                {
                    Gizmos.DrawWireSphere(point.position + Vector3.up * 2f, 2f);
                }
            }
        }
    }
}
