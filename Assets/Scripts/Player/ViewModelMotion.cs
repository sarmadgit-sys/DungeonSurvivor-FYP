using UnityEngine;
using UnityEngine.InputSystem;
using DungeonSurvivor.Combat;
using DungeonSurvivor.Core;

namespace DungeonSurvivor.Player
{
    public class ViewModelMotion : MonoBehaviour
    {
        [SerializeField] private ViewModelConfig config;

        [SerializeField] private Transform leftShoulder;
        [SerializeField] private Transform rightShoulder;

        private CharacterController characterController;
        private GunController gun;

        private Vector3 basePosition;
        private Quaternion baseRotation;

        private float bobPhase;
        private float bobStrength;
        private Vector2 sway;
        private float recoilPitch;
        private float recoilBack;

        private Vector3 leftLastSet, leftLastBase;
        private Vector3 rightLastSet, rightLastBase;

        private void Awake()
        {
            basePosition = transform.localPosition;
            baseRotation = transform.localRotation;

            GameObject playerGo = GameObject.FindWithTag("Player");
            if (playerGo != null)
            {
                characterController = playerGo.GetComponent<CharacterController>();
                gun = playerGo.GetComponent<GunController>();
            }
        }

        private void OnEnable()
        {
            if (gun != null) gun.OnFired += HandleShot;
        }

        private void OnDisable()
        {
            if (gun != null) gun.OnFired -= HandleShot;
        }

        private void HandleShot()
        {
            float scale = gun != null ? gun.Config.viewKickScale : 1f;
            recoilPitch += config.recoilKickUp * scale;
            recoilBack += config.recoilKickBack * scale;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            Vector3 bobOffset = UpdateBob(dt);
            UpdateSway(dt);
            UpdateRecoil(dt);

            transform.localPosition = basePosition + bobOffset + new Vector3(0f, 0f, -recoilBack);

            transform.localRotation = baseRotation
                * Quaternion.Euler(-sway.y - recoilPitch, sway.x, 0f);

            SpreadArm(leftShoulder, -config.armSpread, ref leftLastSet, ref leftLastBase);
            SpreadArm(rightShoulder, config.armSpread, ref rightLastSet, ref rightLastBase);
        }

        private void SpreadArm(Transform shoulder, float offset, ref Vector3 lastSet, ref Vector3 lastBase)
        {
            if (shoulder == null)
            {
                return;
            }

            bool animatorSkipped = (shoulder.localPosition - lastSet).sqrMagnitude < 1e-10f;
            Vector3 basePos = animatorSkipped ? lastBase : shoulder.localPosition;

            shoulder.localPosition = basePos;
            shoulder.position += transform.right * offset;

            lastBase = basePos;
            lastSet = shoulder.localPosition;
        }

        private Vector3 UpdateBob(float dt)
        {
            float speed = 0f;
            bool grounded = false;
            if (characterController != null)
            {
                Vector3 v = characterController.velocity;
                speed = new Vector2(v.x, v.z).magnitude;
                grounded = characterController.isGrounded;
            }

            float targetStrength = grounded ? Mathf.Clamp01(speed / config.fullBobSpeed) : 0f;
            bobStrength = Mathf.Lerp(bobStrength, targetStrength, config.bobSmoothing * dt);
            bobPhase += dt * config.bobFrequency * bobStrength;

            float x = Mathf.Cos(bobPhase * 0.5f) * config.bobAmountSideways;
            float y = -Mathf.Abs(Mathf.Sin(bobPhase * 0.5f)) * config.bobAmountVertical;
            return new Vector3(x, y, 0f) * bobStrength;
        }

        private void UpdateSway(float dt)
        {
            Vector2 target = Vector2.zero;
            if (Mouse.current != null && !GameplayInputLock.IsLocked)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                target = new Vector2(-delta.x, -delta.y) * config.swayAmount;
                target = Vector2.ClampMagnitude(target, config.swayMaxAngle);
            }

            sway = Vector2.Lerp(sway, target, config.swaySmoothing * dt);
        }

        private void UpdateRecoil(float dt)
        {
            recoilPitch = Mathf.Lerp(recoilPitch, 0f, config.recoilRecovery * dt);
            recoilBack = Mathf.Lerp(recoilBack, 0f, config.recoilRecovery * dt);
        }
    }
}
