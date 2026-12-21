using UnityEngine;

namespace DungeonSurvivor.Sanctuary
{
    public class SanctuaryRotator : MonoBehaviour
    {
        public Vector3 worldAxis = Vector3.forward;
        public Vector3 worldPivot;
        public float degreesPerSecond = -22f;

        void Update()
        {
            transform.RotateAround(worldPivot, worldAxis, degreesPerSecond * Time.deltaTime);
        }
    }
}
