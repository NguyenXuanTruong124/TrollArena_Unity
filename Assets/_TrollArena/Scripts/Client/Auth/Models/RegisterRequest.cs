using System;

namespace TrollArena.Client.Auth
{
    [Serializable]
    public class RegisterRequest
    {
        public string username;
        public string email;
        public string password;
        public string displayName;
    }
}
