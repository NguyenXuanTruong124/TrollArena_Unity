using System;

namespace TrollArena.Client.Auth
{
    [Serializable]
    public class ResendOtpResponse
    {
        public string message;
        public string expiresAt;
    }
}
