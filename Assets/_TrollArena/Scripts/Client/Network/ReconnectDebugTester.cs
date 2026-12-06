#if UNITY_EDITOR

using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;
using TrollArena.Client.Network;

public class ReconnectDebugTester : MonoBehaviour
{
    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.f8Key.wasPressedThisFrame)
        {
            SimulateDisconnect();
        }
    }

    private void SimulateDisconnect()
    {
        var network = NetworkManager.Singleton;
        var reconnect = ClientReconnectManager.Instance;

        if (network == null ||
            !network.IsConnectedClient ||
            network.ShutdownInProgress)
        {
            Debug.LogWarning(
                "[RECONNECT-TEST] Network is not connected."
            );
            return;
        }

        if (reconnect == null || reconnect.Context == null)
        {
            Debug.LogWarning(
                "[RECONNECT-TEST] No active match context."
            );
            return;
        }

        if (reconnect.State != ClientReconnectState.Connected &&
            reconnect.State != ClientReconnectState.ConnectedAndRestored)
        {
            Debug.LogWarning(
                "[RECONNECT-TEST] Invalid reconnect state."
            );
            return;
        }

        ClientReconnectManager.DiagnosticEvent(
            "TEST_DISCONNECT",
            "Simulating local connection loss using F8"
        );

        reconnect.UnexpectedDisconnect();
    }
}

#endif