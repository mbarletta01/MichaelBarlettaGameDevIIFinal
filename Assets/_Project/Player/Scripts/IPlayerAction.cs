namespace GarlicGame.Player
{
    /// <summary>
    /// A player action owning a PlayerState (attack, guard, skill...).
    /// CanStart asks the owner whether it may be cancelled, so cancel rules live in the cancelled action.
    /// </summary>
    public interface IPlayerAction
    {
        /// <summary>State this action holds while running.</summary>
        PlayerState State { get; }

        /// <summary>May an action wanting `next` cut this short now? E.g. dodge in attack recovery.</summary>
        bool CanBeCancelledBy(PlayerState next);

        /// <summary>Running now. Its State held while not running = stuck: PlayerStateController frees it.</summary>
        bool IsRunning { get; }
    }
}
