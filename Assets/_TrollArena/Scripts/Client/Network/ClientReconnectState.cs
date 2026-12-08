namespace TrollArena.Client.Network
{
    public enum ClientReconnectState
    { Idle, Connected, Disconnected, WaitingToRetry, Reconnecting, Synchronizing, ConnectedAndRestored, Failed, MatchEnded, IntentionalExit }
}
