using System;
using UnityEngine;
using DungeonSurvivor.Cards;

namespace DungeonSurvivor.Combat
{
    [RequireComponent(typeof(SwordController))]
    public class ChargeMeter : MonoBehaviour
    {
        [SerializeField] private ChargeMeterConfig config;

        public event Action OnSlotFilled;

        public event Action OnMeterFull;

        public event Action<int> OnFilledSlotsChanged;

        private SwordController swordController;
        private PlayerStatModifiers statModifiers;
        private GunController gun;

        public event Action<int> OnMaxSlotsChanged;
        private int lastMaxSlots;

        private float currentCharge;

        public int FilledSlots => Mathf.FloorToInt(currentCharge);
        public int MaxSlots => BaseSlots + (statModifiers != null ? statModifiers.ExtraMeterSlots : 0);
        private int BaseSlots => gun != null && gun.Config != null ? gun.Config.meterSlots : config.maxSlots;
        public bool IsFull => FilledSlots >= MaxSlots;

        private void Awake()
        {
            swordController = GetComponent<SwordController>();
            statModifiers = GetComponent<PlayerStatModifiers>();
            gun = GetComponent<GunController>();
            lastMaxSlots = MaxSlots;
        }

        private void OnEnable()
        {
            swordController.OnHitLanded += HandleSwordHitLanded;
            if (statModifiers != null)
            {
                statModifiers.OnStatsChanged += HandleStatsChanged;
            }

            if (gun != null)
            {
                gun.OnGunChanged += HandleGunChanged;
            }
        }

        private void OnDisable()
        {
            swordController.OnHitLanded -= HandleSwordHitLanded;
            if (statModifiers != null)
            {
                statModifiers.OnStatsChanged -= HandleStatsChanged;
            }

            if (gun != null)
            {
                gun.OnGunChanged -= HandleGunChanged;
            }
        }

        private void HandleGunChanged(GunConfig _)
        {
            int filledBefore = FilledSlots;
            currentCharge = Mathf.Min(currentCharge, MaxSlots);
            HandleStatsChanged();
            if (FilledSlots != filledBefore)
            {
                OnFilledSlotsChanged?.Invoke(FilledSlots);
            }
        }

        private void HandleStatsChanged()
        {
            if (MaxSlots != lastMaxSlots)
            {
                lastMaxSlots = MaxSlots;
                OnMaxSlotsChanged?.Invoke(MaxSlots);
            }
        }

        public void RefundSlot()
        {
            AddCharge(1f);
        }

        private void HandleSwordHitLanded(Vector3 _)
        {
            int hits = gun != null && gun.Config != null && gun.Config.hitsPerSlot > 0 ? gun.Config.hitsPerSlot : config.hitsPerSlot;
            AddCharge(1f / hits * (statModifiers != null ? statModifiers.ChargeGainMultiplier : 1f));
        }

        private void AddCharge(float amount)
        {
            int slotsBefore = FilledSlots;

            currentCharge = Mathf.Clamp(currentCharge + amount, 0f, MaxSlots);

            int slotsAfter = FilledSlots;

            if (slotsAfter > slotsBefore)
            {
                OnSlotFilled?.Invoke();
                OnFilledSlotsChanged?.Invoke(slotsAfter);
            }

            if (IsFull && slotsBefore < MaxSlots)
            {
                OnMeterFull?.Invoke();
            }
        }

        public bool TrySpendSlot()
        {
            if (FilledSlots < 1)
            {
                return false;
            }

            currentCharge -= 1f;
            OnFilledSlotsChanged?.Invoke(FilledSlots);
            return true;
        }
    }
}
