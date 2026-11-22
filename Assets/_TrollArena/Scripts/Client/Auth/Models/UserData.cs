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
        public string equippedSkin;
        public string role;
        public string status;
        public string createdAt;
        public string updatedAt;
        public WalletData wallets;
        public WalletData wallet;

        public WalletData ActiveWallet
        {
            get
            {
                if (wallet != null && (wallet.coins > 0 || wallet.gems > 0)) return wallet;
                if (wallets != null && (wallets.coins > 0 || wallets.gems > 0)) return wallets;
                return wallet ?? wallets ?? new WalletData();
            }
        }
    }
}
