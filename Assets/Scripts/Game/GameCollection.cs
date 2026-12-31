using System;
using CatCard.UI;
using UnityEngine;

namespace CatCard
{
    public sealed partial class GameManager
    {
        private int pendingAwards;
        private bool openingAward;

        internal void Album()
        {
            if (Phase == GamePhase.Menu && !IsBlocked) ShowPopup<CompanionAlbumUI>(true);
        }

        internal void CardCollection()
        {
            if (Phase == GamePhase.Menu && !OtherPopup && UI.IsOpen<CompanionAlbumUI>())
                ShowPopup<AlbumUI>();
        }

        internal void SetPrint(bool front, int index)
        {
            if ((uint)index >= CollectionProgress.StyleCount || !UI.IsOpen<AlbumUI>()) return;
            var album = Progress.Collection;
            if (front) album.Front = index;
            else album.Back = index;
            Table.RefreshPrints();
            saveAt = Time.unscaledTime + .25f;
        }

        internal void PettedSleeper()
        {
            if (!Ready || Practice != null) return;
            int unlocked = Progress.Collection.Earn(Achievement.SleepingCat);
            if (unlocked == 0) return;
            QueueAchievements(unlocked);
            saveAt = Time.unscaledTime;
            FlushSave();
        }

        private void QueueAchievements(int unlocked) => pendingAwards |= unlocked;

        // Wait until counting finishes. The notification lives on the Top
        // canvas and has no raycast targets, including while it fades out.
        private async void ShowPendingAchievement()
        {
            if (openingAward || Table.Busy || UI.IsOpen<AchievementUI>() ||
                IsBlocked && Phase != GamePhase.Results) return;
            int index = 0;
            while ((pendingAwards & (1 << index)) == 0) index++;
            pendingAwards &= ~(1 << index);
            openingAward = true;
            try { await UI.OpenAsync<AchievementUI>(index); }
            catch (Exception error) { Debug.LogException(error); }
            finally { openingAward = false; }
        }
    }
}
