using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    // GameSession, BUFFS: the lead player's running buffs ride through doors like health, and are saved (save v7).
    public partial class GameSession
    {
        private readonly List<(BuffDefinition buff, float timeLeft)> carriedBuffs = new List<(BuffDefinition, float)>();

        /// <summary>Remember the lead player's buffs and time left (before a scene change or a save).</summary>
        private void CaptureBuffs(GameObject player)
        {
            carriedBuffs.Clear();
            if (!player.TryGetComponent(out BuffReceiver receiver)) return;
            foreach (BuffSet.Active active in receiver.Active) carriedBuffs.Add((active.Buff, active.TimeLeft));
        }

        /// <summary>Give the remembered buffs back (scene loaded). Kept, so a retry restores them too.</summary>
        private void RestoreBuffs(GameObject player)
        {
            if (carriedBuffs.Count == 0 || !player.TryGetComponent(out BuffReceiver receiver)) return;
            foreach ((BuffDefinition buff, float timeLeft) in carriedBuffs) receiver.Apply(buff, timeLeft);
        }

        /// <summary>Remembered buffs as save entries (Id + time left).</summary>
        private List<BuffEntry> ExportBuffs()
        {
            var entries = new List<BuffEntry>();
            foreach ((BuffDefinition buff, float timeLeft) in carriedBuffs)
                if (buff != null && timeLeft > 0f) entries.Add(new BuffEntry { BuffId = buff.Id, TimeLeft = timeLeft });
            return entries;
        }

        /// <summary>Load saved buffs; given to the player when the saved scene loads. Unknown Ids are skipped.</summary>
        private void ImportBuffs(List<BuffEntry> entries, ContentCatalog catalog)
        {
            carriedBuffs.Clear();
            if (entries == null || catalog == null) return;
            foreach (BuffEntry entry in entries)
            {
                BuffDefinition buff = catalog.FindBuff(entry.BuffId);
                if (buff == null) { Debug.LogWarning($"Save refers to unknown buff '{entry.BuffId}'. Skipped."); continue; }
                if (entry.TimeLeft > 0f) carriedBuffs.Add((buff, entry.TimeLeft));
            }
        }
    }
}
