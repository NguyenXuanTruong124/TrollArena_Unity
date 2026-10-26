using System;

namespace TrollArena.Client.Auth
{
    [Serializable]
    public class UpdateProfileResponse
    {
        public string message;
        public UserData user;
    }
}
