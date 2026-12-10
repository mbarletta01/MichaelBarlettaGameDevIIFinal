namespace GarlicGame.World
{
    /// <summary>Encounter stage: not started, fighting, all down (pause), cleared.</summary>
    public enum EncounterStage { Waiting, Fighting, Clearing, Cleared }

    /// <summary>
    /// Room encounter rules, plain C# (tested). RoomEncounter feeds counts; this decides when it's cleared.
    /// Clear Delay makes the gate opening read as the reward.
    /// </summary>
    public class EncounterProgress
    {
        private float clearTimer;

        public EncounterStage Stage { get; private set; } = EncounterStage.Waiting;
        public int Total { get; private set; }
        public int Defeated { get; private set; }
        public int Left => Total - Defeated;

        /// <summary>Start with `total` enemies. None = cleared after the delay.</summary>
        public void Begin(int total, float clearDelay)
        {
            if (Stage != EncounterStage.Waiting) return;
            Total = total < 0 ? 0 : total;
            Defeated = 0;
            Stage = EncounterStage.Fighting;
            CheckAllDown(clearDelay);
        }

        /// <summary>Report enemies down. Never decreases.</summary>
        public void SetDefeated(int defeated, float clearDelay)
        {
            if (Stage != EncounterStage.Fighting) return;
            if (defeated > Defeated) Defeated = defeated > Total ? Total : defeated;
            CheckAllDown(clearDelay);
        }

        /// <summary>More enemies joined mid-fight (split halves). Only while fighting or in the clear pause.</summary>
        public void AddEnemies(int count)
        {
            if (count <= 0) return;
            if (Stage != EncounterStage.Fighting && Stage != EncounterStage.Clearing) return;
            Total += count;
            Stage = EncounterStage.Fighting; // not all down any more
        }

        /// <summary>Advance the post-fight pause. True on the step it clears.</summary>
        public bool Tick(float deltaTime)
        {
            if (Stage != EncounterStage.Clearing) return false;
            clearTimer -= deltaTime;
            if (clearTimer > 0f) return false;
            Stage = EncounterStage.Cleared;
            return true;
        }

        /// <summary>Already cleared (remembered): skip to the end.</summary>
        public void MarkCleared()
        {
            Stage = EncounterStage.Cleared;
            Defeated = Total;
        }

        private void CheckAllDown(float clearDelay)
        {
            if (Defeated < Total) return;
            Stage = EncounterStage.Clearing;
            clearTimer = clearDelay;
        }
    }
}
