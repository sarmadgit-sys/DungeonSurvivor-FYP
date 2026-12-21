using UnityEngine;
using DungeonSurvivor.Combat;

namespace DungeonSurvivor.Player
{
    [RequireComponent(typeof(Animator))]
    public class FirstPersonArmsAnimator : MonoBehaviour
    {
        private const int BaseLayer = 0;
        private const int LeftArmLayer = 1;
        private const int RightArmLayer = 2;

        private static readonly int SwordSpeedParam = Animator.StringToHash("SwordSpeed");

        [SerializeField] private string dashState = "Old_Dash";
        [SerializeField] private string jumpState = "Old_Jump";
        [SerializeField] private float layerFadeSpeed = 12f;

        private Animator animator;
        private SwordController sword;
        private GunController gun;
        private PlayerController player;

        private float armLayerTarget = 1f;
        private float fullBodyTimer;

        private void Awake()
        {
            animator = GetComponent<Animator>();

            GameObject playerGo = GameObject.FindWithTag("Player");
            if (playerGo != null)
            {
                sword = playerGo.GetComponent<SwordController>();
                gun = playerGo.GetComponent<GunController>();
                player = playerGo.GetComponent<PlayerController>();
            }
        }

        private void OnEnable()
        {
            if (sword != null) sword.OnSwingStarted += HandleSwing;
            if (gun != null)
            {
                gun.OnFired += HandleShot;
                gun.OnGunChanged += HandleGunChanged;
            }
            if (player != null)
            {
                player.OnDashStarted += HandleDash;
                player.OnJumped += HandleJump;
            }
        }

        private void OnDisable()
        {
            if (sword != null) sword.OnSwingStarted -= HandleSwing;
            if (gun != null)
            {
                gun.OnFired -= HandleShot;
                gun.OnGunChanged -= HandleGunChanged;
            }
            if (player != null)
            {
                player.OnDashStarted -= HandleDash;
                player.OnJumped -= HandleJump;
            }
        }

        private void Update()
        {
            if (fullBodyTimer > 0f)
            {
                fullBodyTimer -= Time.deltaTime;
                if (fullBodyTimer <= 0f)
                {
                    armLayerTarget = 1f;
                }
            }

            float step = layerFadeSpeed * Time.deltaTime;
            float weight = Mathf.MoveTowards(animator.GetLayerWeight(LeftArmLayer), armLayerTarget, step);
            animator.SetLayerWeight(LeftArmLayer, weight);
            animator.SetLayerWeight(RightArmLayer, weight);
        }

        private void HandleSwing(string state, float speed)
        {
            CancelFullBody();
            animator.SetFloat(SwordSpeedParam, speed);

            animator.CrossFade(state, 0.05f, LeftArmLayer, 0f);
        }

        private void HandleShot()
        {
            CancelFullBody();
            animator.CrossFade(gun.Config.armsShootState, 0.03f, RightArmLayer, 0f);
        }

        private void HandleGunChanged(GunConfig newGun)
        {
            animator.CrossFade(newGun.armsIdleState, 0.15f, RightArmLayer, 0f);
        }

        private void HandleDash()
        {
            PlayFullBody(dashState);
        }

        private void HandleJump()
        {
            PlayFullBody(jumpState);
        }

        private void PlayFullBody(string state)
        {
            animator.CrossFade(state, 0.08f, BaseLayer, 0f);
            fullBodyTimer = ClipLength(state);
            armLayerTarget = 0f;
        }

        private void CancelFullBody()
        {
            fullBodyTimer = 0f;
            armLayerTarget = 1f;
            animator.SetLayerWeight(LeftArmLayer, 1f);
            animator.SetLayerWeight(RightArmLayer, 1f);
        }

        private float ClipLength(string clipName)
        {
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip.name == clipName)
                {
                    return clip.length;
                }
            }

            return 0.5f;
        }
    }
}
