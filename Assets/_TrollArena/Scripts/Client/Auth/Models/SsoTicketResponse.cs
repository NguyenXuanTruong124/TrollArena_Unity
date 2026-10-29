using System;

namespace TrollArena.Client.Auth
{
    [Serializable]
    public class SsoTicketResponse
    {
        public string ticket;
        public int expiresIn;
    }
}

