using UnityEngine;

namespace DungeonSurvivor.Combat
{
    public class TestPunchingBag : MonoBehaviour, IDamageable
    {
        public float health = 30f;

        public void TakeDamage(float amount)
        {
            health -= amount;
            Debug.Log($"{name} took {amount} damage, health now {health}", this);

            if (health <= 0f)
            {
                Debug.Log($"{name} died", this);
                gameObject.SetActive(false);
            }
        }
    }
}
