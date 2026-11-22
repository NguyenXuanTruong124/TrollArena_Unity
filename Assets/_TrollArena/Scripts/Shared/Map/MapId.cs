namespace TrollArena.Shared.Map
{
    public enum MapId
    {
        Winter = 0,
        Fire = 1
    }

    public enum PlayableRegionType
    {
        SAFE_PLAYABLE = 0,
        CONTESTED_PLAYABLE = 1,
        HIGH_RISK_PLAYABLE = 2,
        TRANSIT_ONLY = 3,
        NON_PLAYABLE = 4,
        HAZARD = 5
    }

    public enum GiftSpawnTier
    {
        Common = 0,
        Valuable = 1,
        Special = 2
    }
}
