namespace TrollArena.Client.Network
{
    public sealed class ActiveMatchConnectionContext
    {
        public string RoomId { get; }
        public string MatchSessionId { get; }
        public ActiveMatchConnectionContext(string roomId, string matchSessionId)
        { RoomId = roomId; MatchSessionId = matchSessionId; }
    }
}
