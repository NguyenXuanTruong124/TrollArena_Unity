using System;

namespace TrollArena.Client.Auth
{
    [Serializable]
    public class RefreshTokenResponse
    {
        public string message;
        public string accessToken;
        public string refreshToken;
        public int expiresIn;
    }
}
