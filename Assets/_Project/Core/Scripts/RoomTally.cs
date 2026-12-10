namespace GarlicGame.Systems
{
    /// <summary>One room visit's counts and its summary line (RoomStats writes it). Plain, tested.</summary>
    public class RoomTally
    {
        public string Room { get; private set; } = "";
        public int HitsTaken;     // hits on players (not damage-over-time ticks)
        public float DamageTaken; // all damage to players, ticks included
        public int Lights;        // light steps started
        public int Heavies;       // heavies released
        public int Skills;        // skill launches (ricochet, pinball, spin, gather)
        public int Kills;         // enemies defeated

        public void Reset(string room)
        {
            Room = room ?? "";
            HitsTaken = 0;
            DamageTaken = 0f;
            Lights = Heavies = Skills = Kills = 0;
        }

        /// <summary>"Room summary PT_02_Fight_A (left): 48.2s game, 61.0s real, 3 hits taken (34 damage), ...".</summary>
        public string Summary(float gameSeconds, float realSeconds, string reason) =>
            $"Room summary {Room} ({reason}): {gameSeconds:0.0}s game, {realSeconds:0.0}s real, " +
            $"{HitsTaken} hits taken ({DamageTaken:0.#} damage), {Lights} light / {Heavies} heavy / {Skills} skills, " +
            $"{Kills} kills";
    }
}
