using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using DungeonSurvivor.Core;
using DungeonSurvivor.Cards;

namespace DungeonSurvivor.Combat
{
    public struct ShotResult
    {
        public Vector3 endPoint;
        public Vector3 normal;
        public bool hitSomething;
        public bool hitDamageable;
    }

    [RequireComponent(typeof(ChargeMeter))]
    public class GunController : MonoBehaviour
    {
        [FormerlySerializedAs("config")]
        [SerializeField] private GunConfig defaultGun;

        [SerializeField] private Transform firePoint;

        private ChargeMeter chargeMeter;
        private PlayerStatModifiers statModifiers;
        private float fireCooldownTimer;
        private int shotsFired;
        private float currentSpread;
        private GunConfig equipped;

        public GunConfig Config
        {
            get
            {
                if (equipped == null)
                {
                    equipped = LoadoutSelection.SelectedGun ?? defaultGun;
                }

                return equipped;
            }
        }

        public event Action OnFired;

        public event Action<ShotResult> OnShotResolved;

        public event Action<GunConfig> OnGunChanged;

        private void Awake()
        {
            chargeMeter = GetComponent<ChargeMeter>();
            statModifiers = GetComponent<PlayerStatModifiers>();
        }

        private void Start()
        {
            OnGunChanged?.Invoke(Config);
        }

        public void Equip(GunConfig gun)
        {
            if (gun == null || gun == Config)
            {
                return;
            }

            equipped = gun;
            LoadoutSelection.SelectedGun = gun;
            currentSpread = gun.baseSpread;
            fireCooldownTimer = 0f;
            OnGunChanged?.Invoke(gun);
        }

        private void Update()
        {
            if (fireCooldownTimer > 0f)
            {
                fireCooldownTimer -= Time.deltaTime;
            }

            currentSpread = Mathf.MoveTowards(currentSpread, Config.baseSpread, Config.spreadRecovery * Time.deltaTime);

            if (GameplayInputLock.IsLocked)
            {
                return;
            }

            TryFire();
        }

        private void TryFire()
        {
            if (Mouse.current == null || !Mouse.current.rightButton.isPressed || fireCooldownTimer > 0f)
            {
                return;
            }

            bool free = statModifiers != null && statModifiers.HasFreeShot
                && (shotsFired + 1) % Mathf.Max(1, statModifiers.Economy.freeShotEvery) == 0;
            if (!free && !chargeMeter.TrySpendSlot())
            {
                return;
            }

            shotsFired++;

            GunConfig gun = Config;
            fireCooldownTimer = gun.fireInterval / (statModifiers != null ? statModifiers.FireRateMultiplier : 1f);
            OnFired?.Invoke();

            bool killedSomething = false;
            int pellets = Mathf.Max(1, gun.pelletsPerShot);
            for (int i = 0; i < pellets; i++)
            {
                killedSomething |= FireRay(gun, currentSpread + gun.pelletSpread);
            }

            if (killedSomething && statModifiers != null && statModifiers.HasRefund)
            {
                chargeMeter.RefundSlot();
            }

            currentSpread = Mathf.Min(currentSpread + gun.spreadPerShot, Mathf.Max(gun.maxSpread, gun.baseSpread));
        }

        private bool RaycastIgnoringShooter(Ray ray, float range, out RaycastHit result)
        {
            RaycastHit[] hits = Physics.RaycastAll(ray, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool found = false;
            result = default;
            foreach (RaycastHit h in hits)
            {
                if (h.collider.transform.IsChildOf(transform))
                {
                    continue;
                }
                if (!found || h.distance < result.distance)
                {
                    result = h;
                    found = true;
                }
            }
            return found;
        }

        private bool FireRay(GunConfig gun, float spreadDegrees)
        {
            Vector3 direction = firePoint.forward;
            if (spreadDegrees > 0f)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * Mathf.Tan(spreadDegrees * Mathf.Deg2Rad);
                direction = (firePoint.forward + firePoint.right * offset.x + firePoint.up * offset.y).normalized;
            }

            Ray ray = new Ray(firePoint.position, direction);

            if (!RaycastIgnoringShooter(ray, gun.maxRange, out RaycastHit hit))
            {
                OnShotResolved?.Invoke(new ShotResult { endPoint = ray.GetPoint(gun.maxRange) });
                return false;
            }

            IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();

            IHealthInfo health = damageable as IHealthInfo;
            bool wasAlive = health != null && health.CurrentHealth > 0f;

            float damage = gun.damage
                * gun.FalloffMultiplier(hit.distance)
                * (statModifiers != null ? statModifiers.GunDamageMultiplier : 1f);

            damageable?.TakeDamage(damage);

            OnShotResolved?.Invoke(new ShotResult
            {
                endPoint = hit.point,
                normal = hit.normal,
                hitSomething = true,
                hitDamageable = damageable != null
            });

            return wasAlive && health.CurrentHealth <= 0f;
        }
    }
}
