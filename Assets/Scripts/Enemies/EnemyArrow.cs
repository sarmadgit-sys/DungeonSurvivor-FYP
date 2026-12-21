using UnityEngine;
using DungeonSurvivor.Combat;

namespace DungeonSurvivor.Enemies
{
    public class EnemyArrow : MonoBehaviour
    {
        private static readonly RaycastHit[] hits = new RaycastHit[16];

        [SerializeField] private GameObject impactEffect;

        [SerializeField] private DungeonSurvivor.Audio.SoundCue hitSound;
        [SerializeField] private float lifetime = 5f;

        private float speed;
        private float damage;
        private Vector3 checkedUpTo;

        public void Launch(float launchSpeed, float launchDamage, Vector3 checkFrom)
        {
            speed = launchSpeed;
            damage = launchDamage;
            checkedUpTo = checkFrom;
            Destroy(gameObject, lifetime);

            FlyTo(transform.position);
        }

        private void Update()
        {
            FlyTo(transform.position + transform.forward * (speed * Time.deltaTime));
        }

        private void FlyTo(Vector3 next)
        {
            if (TryGetFirstHit(checkedUpTo, next, out RaycastHit hit))
            {
                Hit(hit);
                return;
            }

            transform.position = next;
            checkedUpTo = next;
        }

        private void Hit(RaycastHit hit)
        {
            if (hit.collider.CompareTag("Player"))
            {
                hit.collider.GetComponent<IDamageable>()?.TakeDamage(damage);
            }

            if (impactEffect != null)
            {
                Instantiate(impactEffect, hit.point, Quaternion.LookRotation(hit.normal));
            }

            DungeonSurvivor.Audio.AudioManager.Play(hitSound, hit.point);

            enabled = false;
            Destroy(gameObject);
        }

        public static bool TryGetFirstHit(Vector3 from, Vector3 to, out RaycastHit closest)
        {
            closest = default;
            Vector3 path = to - from;
            float closestDistance = float.MaxValue;

            int count = Physics.RaycastNonAlloc(
                from, path.normalized, hits, path.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance < closestDistance && hits[i].collider.GetComponentInParent<Enemy>() == null)
                {
                    closestDistance = hits[i].distance;
                    closest = hits[i];
                }
            }

            return closestDistance < float.MaxValue;
        }
    }
}
