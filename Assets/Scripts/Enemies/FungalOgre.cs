using UnityEngine;

namespace DungeonSurvivor.Enemies
{
    public class FungalOgre : Boss
    {
        [SerializeField] private FungalOgreConfig config;

        protected override EnemyConfig BaseConfig => config;
        protected override BossConfig Config => config;
    }
}
