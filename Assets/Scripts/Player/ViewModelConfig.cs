using UnityEngine;

namespace DungeonSurvivor.Player
{
    [CreateAssetMenu(fileName = "ViewModelConfig", menuName = "Dungeon Survivor/View Model Config")]
    public class ViewModelConfig : ScriptableObject
    {
        [Header("Walking bob")]
        public float bobFrequency = 9f;
        public float bobAmountSideways = 0.012f;
        public float bobAmountVertical = 0.018f;
        public float fullBobSpeed = 5f;
        public float bobSmoothing = 10f;

        [Header("Look sway")]
        public float swayAmount = 0.035f;
        public float swayMaxAngle = 5f;
        public float swaySmoothing = 8f;

        [Header("Shot recoil")]
        public float recoilKickUp = 7f;
        public float recoilKickBack = 0.04f;
        public float recoilRecovery = 12f;

        [Header("Arm placement")]
        public float armSpread = 0.07f;

        [Header("Weapon effects")]
        public float swordTrailTime = 0.75f;
        public float bloodScale = 1f;
        public float bulletBloodScale = 0.7f;
        public float tracerWidth = 0.05f;
        public float tracerLife = 0.07f;
    }
}
