using UnityEngine;

namespace TrollArena.Client.Player
{
    public class LocalPlayerCameraTarget : MonoBehaviour
    {
        public static Transform Current { get; private set; }

        public static void Register(Transform target)
        {
            Current = target;
        }

        public static void Unregister(Transform target)
        {
            if (Current == target)
            {
                Current = null;
            }
        }
    }
}
