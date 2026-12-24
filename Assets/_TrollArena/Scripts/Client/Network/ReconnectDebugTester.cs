#if UNITY_EDITOR || DEVELOPMENT_BUILD
using TrollArena.Client.Network;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class ReconnectDebugTester : MonoBehaviour
{
    private void Update()
    {
        var keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        bool normalReconnect =
            keyboard.f8Key.wasPressedThisFrame;

        bool retryReconnect =
            keyboard.f9Key.wasPressedThisFrame;

        bool expireReconnect =
            keyboard.f10Key.wasPressedThisFrame;

        if (!normalReconnect &&
            !retryReconnect &&
            !expireReconnect)
            return;

        var network = NetworkManager.Singleton;
        var reconnect = ClientReconnectManager.Instance;

        if (network == null ||
            !network.IsConnectedClient ||
            reconnect == null ||
            reconnect.Context == null)
            return;

        if (reconnect.State != ClientReconnectState.Connected &&
            reconnect.State != ClientReconnectState.ConnectedAndRestored)
            return;

        int failures = expireReconnect
            ? int.MaxValue
            : retryReconnect ? 2 : 0;

        reconnect.DebugSimulateFailedAttempts(failures);

        Debug.Log(
            $"[RECONNECT-TEST] Starting reconnect | " +
            $"ExpireTest={expireReconnect} | " +
            $"SimulatedFailures={failures}"
        );

        reconnect.UnexpectedDisconnect();
    }
}
#endif