using System;

namespace TrollArena.Client.Auth
{
    [Serializable]
    public class VerifyOtpRequest
    {
        public string email;
        public string otp;
    }
}
