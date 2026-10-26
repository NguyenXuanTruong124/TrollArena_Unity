using System;

namespace TrollArena.Client.Auth
{
    [Serializable]
    public class UpdateProfileRequest
    {
        public string displayName;
        public string email;
        public string avatar;
    }
}
