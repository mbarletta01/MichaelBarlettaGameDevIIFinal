using System.Collections;
using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Local co-op: Start on another gamepad joins. Joined players get their own controls limited to that pad;
    /// player 1 stops hearing it. They follow through doors and drop on disconnect. Numbers: Resources/CoopSettings.
    /// Player 1's pad = last pad that pressed one of their buttons, so their own Start never joins.
    /// </summary>
    public class CoopJoin : MonoBehaviour, IDebugInfo
    {
        /// <summary>A joined player: gamepad and number. Respawned every scene.</summary>
        private class Guest
        {
            public Gamepad Pad;
            public int Number;
            public CombatTarget Player; // this scene's character (null between scenes)
        }

        private static CoopJoin instance;

        private readonly List<Guest> guests = new List<Guest>();
        private InputDevice leadPad; // the gamepad player 1 is using, if any
        private CoopSettings settings;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance != null) return;
            var go = new GameObject("CoopJoin");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CoopJoin>();
        }

        private void OnEnable()
        {
            settings = CoopSettings.Current;
            settings.JoinButton.performed += OnJoinPressed;
            settings.JoinButton.Enable();
            InputSystem.onActionChange += OnActionChange;
            InputSystem.onDeviceChange += OnDeviceChange;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            settings.JoinButton.performed -= OnJoinPressed;
            settings.JoinButton.Disable();
            InputSystem.onActionChange -= OnActionChange;
            InputSystem.onDeviceChange -= OnDeviceChange;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            // Return all devices to the project actions on exit.
            if (InputSystem.actions != null) InputSystem.actions.devices = null;
        }

        // ---------- Joining and leaving ----------

        private void OnJoinPressed(InputAction.CallbackContext context)
        {
            if (!(context.control?.device is Gamepad pad)) return;
            if (pad == leadPad || IsGuestPad(pad)) return; // player 1's own Start, or someone already in
            if (CombatTarget.Lead == null) return;            // menus: nobody to join
            if (guests.Count + 1 >= settings.MaxPlayers)
            {
                GameLog.Write(LogCategory.State, $"Co-op: {pad.displayName} pressed Join, but {settings.MaxPlayers} players is the most", this);
                return;
            }
            if (settings.PlayerPrefab == null)
            {
                Debug.LogError("CoopJoin: Resources/CoopSettings has no Player Prefab, so nobody can join.", this);
                return;
            }

            var guest = new Guest { Pad = pad, Number = NextFreeNumber() };
            guests.Add(guest);
            ShareDevices();
            Spawn(guest);
            GameLog.Write(LogCategory.State, $"Co-op: player {guest.Number} joined on {pad.displayName} ({PlayerCount} players)", this);
        }

        private void Leave(Guest guest, string why)
        {
            guests.Remove(guest);
            if (guest.Player != null) Destroy(guest.Player.gameObject);
            ShareDevices();
            GameLog.Write(LogCategory.State, $"Co-op: player {guest.Number} left ({why}); {PlayerCount} players", this);
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected)
            {
                Guest guest = guests.Find(g => g.Pad == device);
                if (guest != null) Leave(guest, "gamepad disconnected");
                if (device == leadPad) leadPad = null;
            }
            // New devices belong to player 1 until used to join.
            if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected) ShareDevices();
        }

        // Track player 1's pad.
        private void OnActionChange(object actionOrMap, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed || !(actionOrMap is InputAction action)) return;
            if (action.actionMap?.asset != InputSystem.actions) return; // a joined player's own copy
            if (action.activeControl?.device is Gamepad pad && !IsGuestPad(pad)) leadPad = pad;
        }

        /// <summary>Player 1 uses every device except joined pads. Joined copies are limited to their pad (Spawn).</summary>
        private void ShareDevices()
        {
            InputActionAsset lead = InputSystem.actions;
            if (lead == null) return;
            if (guests.Count == 0)
            {
                lead.devices = null;
                return;
            }
            var mine = new List<InputDevice>();
            foreach (InputDevice device in InputSystem.devices)
                if (!(device is Gamepad pad && IsGuestPad(pad))) mine.Add(device);
            lead.devices = mine.ToArray();
        }

        // ---------- Putting joined players in the scene ----------

        // Respawn joined players beside player 1 after a scene change; wait a frame for GameSession to place them.
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single && guests.Count > 0) StartCoroutine(RespawnNextFrame());
        }

        private IEnumerator RespawnNextFrame()
        {
            yield return null;
            ShareDevices();
            foreach (Guest guest in guests)
                if (guest.Player == null) Spawn(guest);
        }

        private void Spawn(Guest guest)
        {
            CombatTarget lead = CombatTarget.Lead;
            if (lead == null) return; // a scene without players (menus)

            // Built inside an inactive holder so controls and number are set before scripts wake.
            var holder = new GameObject("(joining player)");
            holder.SetActive(false);
            Vector2 spot = (Vector2)lead.transform.position + settings.SpawnOffset;
            GameObject player = Instantiate(settings.PlayerPrefab, spot, Quaternion.identity, holder.transform);
            player.name = $"Player {guest.Number}";

            PlayerControls controls = player.GetComponent<PlayerControls>();
            if (controls == null) controls = player.AddComponent<PlayerControls>();
            controls.UseOwnActions(CopyActionsFor(guest.Pad));
            if (player.TryGetComponent(out CombatTarget target)) target.SetNumber(guest.Number);

            player.transform.SetParent(null, true); // wakes up here, in the current scene
            Destroy(holder);
            guest.Player = target;
        }

        /// <summary>Action copy for one joined player: only their pad, same remaps.</summary>
        private static InputActionAsset CopyActionsFor(Gamepad pad)
        {
            InputActionAsset copy = Instantiate(InputSystem.actions);
            copy.LoadBindingOverridesFromJson(InputSystem.actions.SaveBindingOverridesAsJson());
            copy.devices = new InputDevice[] { pad };
            return copy;
        }

        // ---------- Helpers ----------

        private int PlayerCount => guests.Count + 1;

        private bool IsGuestPad(InputDevice device) => guests.Exists(g => g.Pad == device);

        private int NextFreeNumber()
        {
            int number = 2;
            while (guests.Exists(g => g.Number == number)) number++;
            return number;
        }

        // ---------- F1 overlay ----------

        public string DebugTitle => "Co-op";

        public void AppendDebugInfo(StringBuilder into)
        {
            into.Append("players: ").Append(PlayerCount).Append(" / ").Append(settings != null ? settings.MaxPlayers : 0)
                .Append("   player 1's pad: ").AppendLine(leadPad != null ? leadPad.displayName : "-");
            foreach (Guest g in guests)
                into.Append("player ").Append(g.Number).Append(": ").Append(g.Pad.displayName)
                    .AppendLine(g.Player == null ? "   (not in this scene)" : g.Player.IsDown ? "   (down)" : "");
        }
    }
}
