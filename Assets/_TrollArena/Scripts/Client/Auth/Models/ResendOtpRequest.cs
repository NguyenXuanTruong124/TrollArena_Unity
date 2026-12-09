using System;

namespace TrollArena.Client.Auth
{
    [Serializable]
    public class ResendOtpRequest
    {
        public string email;
        public string type;
    }
}
