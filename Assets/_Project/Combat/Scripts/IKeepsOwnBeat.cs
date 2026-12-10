namespace GarlicGame.Combat
{
    /// <summary>
    /// An attacker whose freezes are part of a rhythm (ricochet chain). While true, kill feedback leaves time and the
    /// camera alone (no kill freeze or punch), so the beat stays even. On the attacker, found from HitInfo.Source.
    /// </summary>
    public interface IKeepsOwnBeat
    {
        bool KeepsOwnBeat { get; }
    }
}
