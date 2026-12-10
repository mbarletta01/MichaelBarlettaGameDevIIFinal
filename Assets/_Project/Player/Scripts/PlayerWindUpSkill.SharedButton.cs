using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine.InputSystem;

namespace GarlicGame.Player
{
    // PlayerWindUpSkill, SHARED BUTTON: slot 2 and Interact share Y by default. Prompt up = the press interacts and
    // this skill doesn't start (SharedButtonRules). Decided by control, so remaps keep working.
    public abstract partial class PlayerWindUpSkill
    {
        private PlayerInteractor interactor; // optional
        private readonly List<InputControl> pressedControls = new List<InputControl>();

        private void FindInteractor() => interactor = GetComponent<PlayerInteractor>();

        /// <summary>This press came through a control Interact uses while its prompt is up: leave it to Interact.</summary>
        private bool PressGoesToInteract()
        {
            if (interactor == null || interactor.InteractAction == null) return false;
            bool promptShowing = interactor.HasPrompt || interactor.InteractedThisFrame;
            if (!promptShowing) return false;
            ActionControls.PressedThisFrame(skill, pressedControls);
            if (!SharedButtonRules.InteractTakesPress(promptShowing, pressedControls, ActionControls.Of(interactor.InteractAction)))
                return false;
            GameLog.Write(LogCategory.Skills, $"{SkillName} press went to Interact (shared button, prompt showing)", this);
            return true;
        }
    }
}
