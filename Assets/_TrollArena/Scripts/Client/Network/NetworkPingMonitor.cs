using Unity.Netcode;
using UnityEngine;

public class NetworkPingMonitor : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float sampleInterval = 1f;

    private float nextSampleTime;

    private void Update()
    {
        if (Time.unscaledTime < nextSampleTime)
            return;

        nextSampleTime = Time.unscaledTime + sampleInterval;

        var networkManager = NetworkManager.Singleton;

        if (networkManager == null || !networkManager.IsClient)
            return;

        if (!networkManager.IsConnectedClient)
            return;

        long rtt =(long) networkManager.NetworkConfig.NetworkTransport
            .GetCurrentRtt(NetworkManager.ServerClientId);

        Debug.Log($"[NETWORK] RTT: {rtt} ms");
    }
}
