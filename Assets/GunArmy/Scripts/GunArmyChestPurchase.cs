using System;

namespace GunArmy
{
    // One live request per chest. Request identity never survives closing or a domain reload.
    public sealed class GunArmyChestPurchase
    {
        private object active;
        public bool Pending => active != null;
        public void Cancel() => active = null;

        private static bool Valid(GunArmySaveData data) =>
            data != null && data.HasPendingChestOffer && data.PendingChestOfferPrice > 0 &&
            data.Coins >= 0 && (uint)data.PendingChestOfferType < WeaponCatalog.All.Length &&
            (uint)data.PendingChestOfferQuality <= (uint)WeaponQuality.Ultimate;

        public bool Buy(GunArmySaveData data, out bool leveled)
        {
            leveled = false;
            return !Pending && Valid(data) && data.Coins >= data.PendingChestOfferPrice &&
                Settle(data, data.PendingChestOfferPrice, out leveled);
        }

        private static bool Settle(GunArmySaveData data, long debit, out bool leveled)
        {
            leveled = false;
            var progress = GunArmyProgression.FindOrCreate(data.WeaponCollection, data.PendingChestOfferType);
            int previous = Math.Max(1,progress.Level);
            if (!GunArmySave.TrySpendCoins(data,debit)) return false;
            GunArmyProgression.Acquire(data,progress,data.PendingChestOfferQuality);
            leveled = progress.Level > previous;
            GunArmyEconomy.AfterPurchase(data);
            data.HasPendingChestOffer = false;
            data.PendingChestOfferPrice = 0;
            data.PendingChestOfferType = WeaponType.Pistol;
            data.PendingChestOfferQuality = WeaponQuality.Normal;
            return true;
        }

        public void Request(GunArmySaveData data, Func<bool> stillOpen, Action<bool,bool> finished)
        {
            var platform = GunArmyPlatformService.Current;
            if (platform == null || !platform.SupportsRewardedVideo) return;
            Begin(data,platform.ShowRewardedVideo,stillOpen,finished);
        }

#if UNITY_EDITOR
        public void Simulate(GunArmySaveData data, Action<Action<bool>> show,
            Func<bool> stillOpen, Action<bool,bool> finished) => Begin(data,show,stillOpen,finished);
#endif

        private void Begin(GunArmySaveData data, Action<Action<bool>> show,
            Func<bool> stillOpen, Action<bool,bool> finished)
        {
            if (Pending || !Valid(data) || data.Coins >= data.PendingChestOfferPrice || !stillOpen()) return;
            var type = data.PendingChestOfferType;
            var quality = data.PendingChestOfferQuality;
            long price = data.PendingChestOfferPrice;
            var token = active = new object();
            void Complete(bool watched)
            {
                if (active != token) return;
                active = null;
                bool leveled = false;
                // Kills can cover the gap while the video plays. Honor the original quote once.
                bool bought = watched && stillOpen() && Valid(data) && data.PendingChestOfferType == type &&
                    data.PendingChestOfferQuality == quality && data.PendingChestOfferPrice == price &&
                    Settle(data,Math.Min(data.Coins,price),out leveled);
                finished(bought,leveled);
            }
            try { show(Complete); }
            catch (Exception ex) when (active == token)
            {
                UnityEngine.Debug.LogWarning("Rewarded video unavailable: " + ex.Message);
                Complete(false);
            }
        }
    }
}
