using UnityEngine;

namespace TrollArena.Client.Chat
{
    public static class ClientChatInputLock
    {
        public static bool IsLocked { get; private set; }

        private static int lastUnlockFrame = -1;

        public static bool IsInputBlocked => IsLocked || lastUnlockFrame == Time.frameCount;

        public static void SetLocked(bool locked)
        {
            if (IsLocked == locked) return;

            IsLocked = locked;

            if (!locked)
            {
                lastUnlockFrame = Time.frameCount;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            IsLocked = false;
            lastUnlockFrame = -1;
        }
    }
}