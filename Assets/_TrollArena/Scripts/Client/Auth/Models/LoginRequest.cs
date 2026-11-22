using System;

namespace TrollArena.Client.Auth
{
    [Serializable]
    public class LoginRequest
    {
        public string username;
        public string password;
    }
}