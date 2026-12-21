using System;
using UnityEngine;

namespace DungeonSurvivor.Core
{
    public class EssenceWallet : MonoBehaviour
    {
        private int currentEssence;

        public int CurrentEssence => currentEssence;

        public event Action<int> OnEssenceChanged;

        public void AddEssence(int amount)
        {
            currentEssence += amount;
            OnEssenceChanged?.Invoke(currentEssence);
        }

        public bool TrySpend(int amount)
        {
            if (currentEssence < amount)
            {
                return false;
            }

            currentEssence -= amount;
            OnEssenceChanged?.Invoke(currentEssence);
            return true;
        }
    }
}
