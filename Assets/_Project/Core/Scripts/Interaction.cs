using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>Something the player can interact with (NPC, merchant, pickup). PlayerInteractor only knows this interface.</summary>
    public interface IInteractable
    {
        /// <summary>Prompt verb ("Talk", "Pick up Small Heal").</summary>
        string Prompt { get; }

        /// <summary>Usable right now?</summary>
        bool CanInteract { get; }

        /// <summary>Holding the player (dialogue / shop open): no moving or fighting; interact presses go here.</summary>
        bool IsBusy { get; }

        void Interact(IInteractor interactor);

        /// <summary>Stop now and release the player (hit, out of range, reset). Instant ones may leave it empty.</summary>
        void CancelInteraction();
    }

    /// <summary>Whoever interacts (the player), exposing only what interactables need.</summary>
    public interface IInteractor
    {
        GameObject GameObject { get; }

        /// <summary>The bag itself, not its component.</summary>
        InventoryModel Inventory { get; }
        Wallet Wallet { get; }
        Health Health { get; }
    }
}
