using UnityEngine;
using DungeonSurvivor.Combat;

namespace DungeonSurvivor.Player
{
    public class WeaponEffects : MonoBehaviour
    {
        [SerializeField] private ViewModelConfig config;

        [Header("Points on the weapons")]
        [SerializeField] private TrailRenderer swordTrail;
        [SerializeField] private Transform muzzle;
        [SerializeField] private GunViewModels gunModels;

        [Header("Effect prefabs")]
        [SerializeField] private GameObject muzzleFlash;
        [SerializeField] private GameObject tracer;
        [SerializeField] private GameObject blood;
        [SerializeField] private GameObject bulletImpact;

        private SwordController sword;
        private GunController gun;
        private Transform cameraTransform;

        private float trailTimer;

        private void Awake()
        {
            cameraTransform = Camera.main != null ? Camera.main.transform : transform;

            GameObject playerGo = GameObject.FindWithTag("Player");
            if (playerGo != null)
            {
                sword = playerGo.GetComponent<SwordController>();
                gun = playerGo.GetComponent<GunController>();
            }

            swordTrail.emitting = false;
        }

        private void OnEnable()
        {
            if (sword != null)
            {
                sword.OnSwingStarted += HandleSwing;
                sword.OnHitLanded += HandleSwordHit;
            }

            if (gun != null) gun.OnShotResolved += HandleShot;
        }

        private void OnDisable()
        {
            if (sword != null)
            {
                sword.OnSwingStarted -= HandleSwing;
                sword.OnHitLanded -= HandleSwordHit;
            }

            if (gun != null) gun.OnShotResolved -= HandleShot;
        }

        private void Update()
        {
            if (trailTimer > 0f)
            {
                trailTimer -= Time.deltaTime;
                if (trailTimer <= 0f)
                {
                    swordTrail.emitting = false;
                }
            }
        }

        private void HandleSwing(string state, float speed)
        {
            swordTrail.emitting = true;
            trailTimer = config.swordTrailTime;
        }

        private void HandleSwordHit(Vector3 point)
        {
            Spawn(blood, point, cameraTransform.position - point, config.bloodScale);
        }

        private void HandleShot(ShotResult shot)
        {
            Transform muzzle = gunModels != null && gunModels.CurrentMuzzle != null ? gunModels.CurrentMuzzle : this.muzzle;

            GameObject flashPrefab = gun != null && gun.Config.muzzleFlash != null ? gun.Config.muzzleFlash : muzzleFlash;
            GameObject flash = Spawn(flashPrefab, muzzle.position, cameraTransform.forward, 1f);
            flash.transform.SetParent(muzzle, true);

            DSBeam streak = Instantiate(tracer, muzzle.position, Quaternion.identity).GetComponent<DSBeam>();
            streak.fromP = muzzle.position;
            streak.toP = shot.endPoint;
            streak.width = config.tracerWidth;
            streak.life = config.tracerLife;

            if (shot.hitDamageable)
            {
                Spawn(blood, shot.endPoint, shot.normal, config.bulletBloodScale);
            }
            else if (shot.hitSomething)
            {
                Spawn(bulletImpact, shot.endPoint, shot.normal, 1f);
            }
        }

        private static GameObject Spawn(GameObject prefab, Vector3 position, Vector3 direction, float scale)
        {
            GameObject effect = Instantiate(prefab, position, Quaternion.LookRotation(direction));
            effect.transform.localScale = Vector3.one * scale;
            return effect;
        }
    }
}
