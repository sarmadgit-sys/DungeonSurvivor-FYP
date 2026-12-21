using UnityEngine;
using DungeonSurvivor.Combat;
using DungeonSurvivor.Player;

namespace DungeonSurvivor.Audio
{
    public class PlayerSounds : MonoBehaviour
    {
        private PlayerController movement;
        private CharacterController body;
        private SwordController sword;
        private GunController gun;
        private ChargeMeter meter;
        private PlayerHealth health;

        private Vector3 lastPosition;
        private float distanceSinceStep;
        private bool wasGrounded = true;
        private float airTime;

        private void Awake()
        {
            movement = GetComponent<PlayerController>();
            body = GetComponent<CharacterController>();
            sword = GetComponent<SwordController>();
            gun = GetComponent<GunController>();
            meter = GetComponent<ChargeMeter>();
            health = GetComponent<PlayerHealth>();
        }

        private void OnEnable()
        {
            lastPosition = transform.position;
            if (movement != null) { movement.OnDashStarted += HandleDash; movement.OnJumped += HandleJump; }
            if (sword != null) { sword.OnSwingStarted += HandleSwing; sword.OnHitLanded += HandleSwordHit; }
            if (gun != null) { gun.OnFired += HandleFired; }
            if (meter != null) { meter.OnSlotFilled += HandleSlotFilled; meter.OnMeterFull += HandleMeterFull; }
            if (health != null) { health.OnDamaged += HandleDamaged; health.OnDied += HandleDied; }
        }

        private void OnDisable()
        {
            if (movement != null) { movement.OnDashStarted -= HandleDash; movement.OnJumped -= HandleJump; }
            if (sword != null) { sword.OnSwingStarted -= HandleSwing; sword.OnHitLanded -= HandleSwordHit; }
            if (gun != null) { gun.OnFired -= HandleFired; }
            if (meter != null) { meter.OnSlotFilled -= HandleSlotFilled; meter.OnMeterFull -= HandleMeterFull; }
            if (health != null) { health.OnDamaged -= HandleDamaged; health.OnDied -= HandleDied; }
        }

        private static SoundLibrary Lib => AudioManager.Library;

        private void Update()
        {
            if (Lib == null || body == null)
            {
                return;
            }

            bool grounded = body.isGrounded;

            Vector3 moved = transform.position - lastPosition;
            moved.y = 0f;
            lastPosition = transform.position;

            if (grounded && !movement.IsInvincible)
            {
                distanceSinceStep += moved.magnitude;
                if (distanceSinceStep >= Lib.footstepStride)
                {
                    distanceSinceStep = 0f;
                    AudioManager.Play(Lib.footstep);
                }
            }

            if (!grounded)
            {
                airTime += Time.deltaTime;
            }
            else
            {
                if (!wasGrounded && airTime >= Lib.landMinAirTime)
                {
                    AudioManager.Play(Lib.land);
                    distanceSinceStep = 0f;
                }
                airTime = 0f;
            }
            wasGrounded = grounded;
        }

        private void HandleDash() { if (Lib != null) AudioManager.Play(Lib.dash); }
        private void HandleJump() { if (Lib != null) AudioManager.Play(Lib.jump); }

        private void HandleSwing(string state, float speed) { if (Lib != null) AudioManager.Play(Lib.swordSwing); }
        private void HandleSwordHit(Vector3 point) { if (Lib != null) AudioManager.Play(Lib.swordHit, point); }

        private void HandleFired()
        {
            if (Lib == null)
            {
                return;
            }
            SoundCue shot = gun.Config != null && gun.Config.fireSound != null ? gun.Config.fireSound : Lib.defaultGunShot;
            AudioManager.Play(shot);
        }

        private void HandleSlotFilled() { if (Lib != null) AudioManager.Play(Lib.meterSlotFilled); }
        private void HandleMeterFull() { if (Lib != null) AudioManager.Play(Lib.meterFull); }
        private void HandleDamaged(float amount)
        {
            if (Lib != null)
            {
                AudioManager.Play(Lib.playerHurt);
                AudioManager.Play(Lib.playerHurtVoice);
            }
        }
        private void HandleDied() { if (Lib != null) AudioManager.Play(Lib.playerDeath); }
    }
}
