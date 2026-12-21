namespace DungeonSurvivor.Core
{
    public static class GameplayInputLock
    {
        private static int lockCount;

        public static bool IsLocked => lockCount > 0;

        public static void Lock()
        {
            lockCount++;
        }

        public static void Unlock()
        {
            if (lockCount > 0)
            {
                lockCount--;
            }
        }

        public static void ResetAll()
        {
            lockCount = 0;
        }
    }
}
