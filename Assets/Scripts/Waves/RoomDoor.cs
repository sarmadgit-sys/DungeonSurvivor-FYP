using UnityEngine;

namespace DungeonSurvivor.Waves
{
    public class RoomDoor : MonoBehaviour
    {
        [SerializeField] private Transform movingPart;
        [SerializeField] private Vector3 openOffset = new Vector3(0f, 3.6f, 0f);
        [SerializeField] private float moveDuration = 2f;

        private Vector3 closedPosition;
        private float openAmount;
        private float targetAmount;

        public bool IsOpen => targetAmount > 0.5f;

        private void Awake()
        {
            if (movingPart != null)
            {
                closedPosition = movingPart.localPosition;
            }
        }

        public void Open()
        {
            targetAmount = 1f;
        }

        public void Close()
        {
            targetAmount = 0f;
        }

        private void Update()
        {
            if (movingPart == null || Mathf.Approximately(openAmount, targetAmount))
            {
                return;
            }

            openAmount = Mathf.MoveTowards(openAmount, targetAmount, Time.deltaTime / Mathf.Max(0.01f, moveDuration));

            movingPart.localPosition = closedPosition + openOffset * Mathf.SmoothStep(0f, 1f, openAmount);
        }
    }
}
