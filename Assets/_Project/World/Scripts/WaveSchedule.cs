using System.Collections.Generic;

namespace GarlicGame.World
{
    /// <summary>
    /// When each wave of a room fight comes in. Plain C# (tested); RoomEncounter shows the enemies.
    /// Wave 0 starts with the fight. Wave N starts once the enemies still up from earlier waves are down
    /// to its Start When Left, then waits its Delay.
    /// </summary>
    public class WaveSchedule
    {
        public struct Wave
        {
            public int Size;
            /// <summary>Start once this many (or fewer) earlier enemies are still up. 0 = all down.</summary>
            public int StartWhenLeft;
            /// <summary>Seconds from "ready" to coming in.</summary>
            public float Delay;
        }

        private readonly List<Wave> waves;
        private float waitLeft = -1f; // counting down to the next wave; -1 = not ready yet

        public int Count => waves.Count;
        /// <summary>Waves started so far (wave 0 counts once Begin is called).</summary>
        public int Started { get; private set; }
        public bool AllStarted => Started >= waves.Count;
        /// <summary>Enemies in the waves started so far.</summary>
        public int EnemiesStarted { get; private set; }
        /// <summary>Seconds until the next wave, or -1 if not ready.</summary>
        public float NextIn => waitLeft;

        public WaveSchedule(List<Wave> waves) => this.waves = waves ?? new List<Wave>();

        /// <summary>The fight starts: wave 0 comes in. Returns 0, or -1 with no waves.</summary>
        public int Begin()
        {
            if (Started > 0 || waves.Count == 0) return -1;
            return StartWave();
        }

        /// <summary>A started wave grew (split halves).</summary>
        public void AddToStarted(int count)
        {
            if (count > 0 && Started > 0) EnemiesStarted += count;
        }

        /// <summary>Advance. `defeated` = enemies down so far. Returns the wave that starts now, or -1.</summary>
        public int Tick(int defeated, float deltaTime)
        {
            if (Started == 0 || AllStarted) return -1;
            int stillUp = EnemiesStarted - defeated;
            Wave next = waves[Started];

            if (waitLeft < 0f)
            {
                if (stillUp > next.StartWhenLeft) return -1;
                waitLeft = next.Delay;
            }
            waitLeft -= deltaTime;
            if (waitLeft > 0f) return -1;
            return StartWave();
        }

        private int StartWave()
        {
            int index = Started;
            EnemiesStarted += waves[index].Size;
            Started++;
            waitLeft = -1f;
            return index;
        }
    }
}
