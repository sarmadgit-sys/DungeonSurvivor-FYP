using System;
using UnityEngine;
using UnityEngine.InputSystem;
using DungeonSurvivor.Cards;
using DungeonSurvivor.Core;

namespace DungeonSurvivor.Player
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerStatModifiers))]

    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private PlayerMovementConfig config;
        [SerializeField] private Transform cameraPivot;

        public PlayerMovementConfig Config => config;
        public event Action OnDashStarted;
        public event Action OnDashEnded;
        public event Action OnJumped;

        public bool IsInvincible { get; private set; }

        private float secondWindTimer;
        public bool IsSecondWindActive => secondWindTimer > 0f;

        public float DashReadiness => CurrentDashCooldown > 0f
            ? 1f - Mathf.Clamp01(dashCooldownTimer / CurrentDashCooldown)
            : 1f;

        private CharacterController controller;
        private PlayerStatModifiers statModifiers;

        private float CurrentDashDuration => config.dashDuration / statModifiers.DashSpeedMultiplier;
        private float CurrentDashCooldown => statModifiers.DashCooldown(config.dashCooldown);
        private float verticalVelocity;
        private float pitch;

        private bool isDashing;
        private float dashTimer;
        private float dashCooldownTimer;
        private Vector3 dashDirection;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            statModifiers = GetComponent<PlayerStatModifiers>();

            UiCursor.ForceGameplayMode();
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;

            if (GameplayInputLock.IsLocked)
            {
                ApplyVerticalMotion(deltaTime, allowJump: false);
                Vector3 lockedMotion = ReadWalkVelocity() + Vector3.up * verticalVelocity;
                controller.Move(lockedMotion * deltaTime);
                return;
            }

            HandleLook();
            TickDashCooldown(deltaTime);
            secondWindTimer -= deltaTime;
            TryStartDash();

            Vector3 horizontalVelocity = isDashing
                ? TickDash(deltaTime)
                : ReadWalkVelocity();

            ApplyVerticalMotion(deltaTime);

            Vector3 motion = horizontalVelocity + Vector3.up * verticalVelocity;
            controller.Move(motion * deltaTime);
        }

        private void HandleLook()
        {
            if (Mouse.current == null || cameraPivot == null)
            {
                return;
            }

            Vector2 mouseDelta = Mouse.current.delta.ReadValue();

            float sensitivity = config.mouseSensitivity * GameSettings.MouseSensitivityMultiplier;

            float yaw = mouseDelta.x * sensitivity;
            float pitchDelta = mouseDelta.y * sensitivity;

            transform.Rotate(Vector3.up * yaw);

            pitch = Mathf.Clamp(pitch - pitchDelta, -config.lookPitchLimit, config.lookPitchLimit);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private Vector3 ReadWalkVelocity()
        {
            Vector2 input = ReadMoveInput();

            Vector3 move = transform.right * input.x + transform.forward * input.y;

            if (move.sqrMagnitude > 1f)
            {
                move.Normalize();
            }

            float speed = config.walkSpeed;
            if (IsSecondWindActive && statModifiers.Economy != null)
            {
                speed *= 1f + statModifiers.Economy.secondWindSpeedBonus;
            }
            return move * speed;
        }

        private Vector2 ReadMoveInput()
        {
            if (Keyboard.current == null)
            {
                return Vector2.zero;
            }

            float x = 0f;
            float y = 0f;

            if (Keyboard.current.dKey.isPressed) x += 1f;
            if (Keyboard.current.aKey.isPressed) x -= 1f;
            if (Keyboard.current.wKey.isPressed) y += 1f;
            if (Keyboard.current.sKey.isPressed) y -= 1f;

            return new Vector2(x, y);
        }

        private void ApplyVerticalMotion(float deltaTime, bool allowJump = true)
        {
            if (controller.isGrounded)
            {
                verticalVelocity = -2f;

                if (allowJump && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    verticalVelocity = Mathf.Sqrt(config.jumpHeight * -2f * config.gravity);
                    OnJumped?.Invoke();
                }
            }

            verticalVelocity += config.gravity * deltaTime;
        }

        private void TickDashCooldown(float deltaTime)
        {
            if (dashCooldownTimer > 0f)
            {
                dashCooldownTimer -= deltaTime;
            }
        }

        private void TryStartDash()
        {
            if (isDashing || dashCooldownTimer > 0f || Keyboard.current == null)
            {
                return;
            }

            bool shiftPressed = Keyboard.current.leftShiftKey.wasPressedThisFrame
                || Keyboard.current.rightShiftKey.wasPressedThisFrame;
            if (!shiftPressed)
            {
                return;
            }

            Vector2 input = ReadMoveInput();
            Vector3 direction = transform.right * input.x + transform.forward * input.y;
            dashDirection = direction.sqrMagnitude > 0.01f ? direction.normalized : transform.forward;

            isDashing = true;
            IsInvincible = true;
            dashTimer = CurrentDashDuration;
            dashCooldownTimer = CurrentDashCooldown;

            OnDashStarted?.Invoke();
        }

        private Vector3 TickDash(float deltaTime)
        {
            dashTimer -= deltaTime;
            if (dashTimer <= 0f)
            {
                isDashing = false;
                IsInvincible = false;
                secondWindTimer = statModifiers.SecondWindSeconds;
                OnDashEnded?.Invoke();
                return Vector3.zero;
            }

            float dashDistance = config.dashDistance * statModifiers.DashDistanceMultiplier;
            return dashDirection * (dashDistance / CurrentDashDuration);
        }
    }
}
