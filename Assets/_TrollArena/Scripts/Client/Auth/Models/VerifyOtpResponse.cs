using System;

namespace TrollArena.Client.Auth
{
    [Serializable]
    public class VerifyOtpResponse
    {
        public string message;
        public UserData user;
        public string accessToken;
        public string refreshToken;
        public int expiresIn;
    }
}
