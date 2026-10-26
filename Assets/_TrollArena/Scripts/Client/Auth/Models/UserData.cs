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
        public string avatar;
        public string role;
        public string status;
        public string createdAt;
        public string updatedAt;
        public WalletData wallets;
        public WalletData wallet;

        public WalletData ActiveWallet => wallets ?? wallet;
    }
}