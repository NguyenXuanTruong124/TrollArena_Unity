using System;

namespace TrollArena.Client.Auth
{
    [Serializable]
    public class ResetPasswordRequest
    {
        public string email;
        public string otp;
        public string newPassword;
    }
}
