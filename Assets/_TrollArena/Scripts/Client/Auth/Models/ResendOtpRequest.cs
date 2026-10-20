using System;

namespace TrollArena.Client.Auth
{
    [Serializable]
    public class ResendOtpRequest
    {
        public string email;
        public string type; // "register" | "reset_password"
    }
}
