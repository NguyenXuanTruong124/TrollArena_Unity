using System;

namespace TrollArena.Client.Auth
{
    [Serializable]
    public class UserData
    {
        public string id;
        public string username;
        public string email;
        public string displayName;
        public string role;
        public WalletData wallets;
    }
}