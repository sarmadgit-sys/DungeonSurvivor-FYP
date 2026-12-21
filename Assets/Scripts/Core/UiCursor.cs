namespace DungeonSurvivor.Core
{
    public static class UiCursor
    {
        private static int visibleRequestCount;

        public static bool IsCursorVisible => visibleRequestCount > 0;

        public static void RequestVisible()
        {
            visibleRequestCount++;
            Apply();
        }

        public static void ReleaseVisible()
        {
            if (visibleRequestCount > 0)
            {
                visibleRequestCount--;
            }

            Apply();
        }

        public static void ResetAll()
        {
            visibleRequestCount = 0;
            Apply();
        }

        public static void ForceGameplayMode()
        {
            visibleRequestCount = 0;
            Apply();
        }

        private static void Apply()
        {
            if (visibleRequestCount > 0)
            {
                UnityEngine.Cursor.lockState = UnityEngine.CursorLockMode.None;
                UnityEngine.Cursor.visible = true;
            }
            else
            {
                UnityEngine.Cursor.lockState = UnityEngine.CursorLockMode.Locked;
                UnityEngine.Cursor.visible = false;
            }
        }
    }
}
