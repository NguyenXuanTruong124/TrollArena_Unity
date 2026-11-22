using System;

namespace TrollArena.Client.Auth
{
    [Serializable]
    public class RequestPasswordResetResponse
    {
        public string message;
        public string email;
    }
}
