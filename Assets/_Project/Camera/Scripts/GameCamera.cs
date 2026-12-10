using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GarlicGame.Systems
{
    /// <summary>
    /// On the Cinemachine camera: follows the player inside room bounds and applies CameraConfig.
    /// Co-op: one player = direct follow; more = Target Group. Never zooms out (see COOP_NOTES.md).
    /// Needs CinemachineCamera, PositionComposer, Confiner2D, PixelPerfect; Main Camera needs Brain + Pixel Perfect Camera.
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    // Late phase: after the views that ask for zoom / lean (order 0), before CinemachineBrain (100). Same-frame effects.
    [DefaultExecutionOrder(50)]
    public class GameCamera : MonoBehaviour, IDebugInfo
    {
        [SerializeField] private CameraConfig config;

        [Tooltip("Empty or a player: follow the players. Anything else followed as set.")]
        [SerializeField] private Transform followTarget;

        [Tooltip("Room bounds (trigger Box / PolygonCollider2D). Empty = none.")]
        [SerializeField] private Collider2D roomBounds;

        /// <summary>The room's area (navigation reads it too). Null = none.</summary>
        public Collider2D RoomBounds => roomBounds;

        private CinemachineCamera cinemachineCamera;
        private CinemachinePositionComposer composer;
        private CinemachineConfiner2D confiner;
        private PixelPerfectCamera pixelPerfect; // lives on the Main Camera, not here
        private Vector2Int lastWindowSize;       // builds only re-apply when the window size changes
        private Vector2Int appliedReference;     // the resolution last rendered at (changes while zoomed in)
        private CinemachineTargetGroup playerGroup; // made the first time a second player joins

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            cinemachineCamera = GetComponent<CinemachineCamera>();
            composer = GetComponent<CinemachinePositionComposer>();
            confiner = GetComponent<CinemachineConfiner2D>();

            // Impulse listener for camera shake, added here.
            if (!TryGetComponent<CinemachineImpulseListener>(out _)) gameObject.AddComponent<CinemachineImpulseListener>();

            if (config == null) Debug.LogError($"{nameof(GameCamera)}: no {nameof(CameraConfig)} found.", this);
        }

        private void Start()
        {
            FollowPlayers();
            // Snap to the player on start.
            if (cinemachineCamera.Follow != null) cinemachineCamera.PreviousStateIsValid = false;
            Apply();
        }

        private void OnEnable()
        {
            CombatTarget.Joined += OnPlayersChanged;
            CombatTarget.Left += OnPlayersChanged;
        }

        private void OnDisable()
        {
            CombatTarget.Joined -= OnPlayersChanged;
            CombatTarget.Left -= OnPlayersChanged;
        }

        private void OnPlayersChanged(CombatTarget _) => FollowPlayers();

        /// <summary>Follow target: a set non-player target, else the player or the group.</summary>
        private void FollowPlayers()
        {
            if (cinemachineCamera == null) return;
            // Player as Follow Target means "the players". Anything else followed as set.
            if (followTarget != null && !CombatTarget.IsPlayer(followTarget.gameObject))
            {
                cinemachineCamera.Follow = followTarget;
                return;
            }

            IReadOnlyList<CombatTarget> players = CombatTarget.Players;
            if (players.Count <= 1)
            {
                cinemachineCamera.Follow = players.Count == 1 ? players[0].transform : null;
                return;
            }

            if (playerGroup == null)
            {
                var go = new GameObject("Players (camera group)");
                go.transform.SetParent(transform, false);
                playerGroup = go.AddComponent<CinemachineTargetGroup>();
            }
            playerGroup.Targets.Clear();
            foreach (CombatTarget player in players)
                playerGroup.Targets.Add(new CinemachineTargetGroup.Target { Object = player.transform, Weight = 1f, Radius = 0.5f });
            cinemachineCamera.Follow = playerGroup.transform;
            GameLog.Write(LogCategory.State, $"Camera: following {players.Count} players as a group", this);
        }

        private void LateUpdate()
        {
            CameraEffects.Tick(Time.unscaledDeltaTime);
#if UNITY_EDITOR
            // Editor: re-apply every frame for live config edits.
            Apply();
#else
            // Builds: only on window resize.
            if (Screen.width != lastWindowSize.x || Screen.height != lastWindowSize.y)
            {
                lastWindowSize = new Vector2Int(Screen.width, Screen.height);
                Apply();
            }
#endif
            ApplyEffects();
        }

        /// <summary>
        /// CameraEffects zoom and lean, every frame. Zoom renders fewer pixels; smooth only with Fixed View,
        /// other fits step in whole pixels.
        /// </summary>
        private void ApplyEffects()
        {
            if (config == null) return;
            float motion = PlayerOptions.CameraMotion; // the player's Camera Motion option (accessibility)
            float zoom = 1f + (CameraEffects.Zoom - 1f) * motion;
            Vector2Int zoomed = CameraEffects.ZoomedReference(ConfigReference, zoom);
            if (zoomed != appliedReference) ApplyReference(zoomed);
            if (composer != null) composer.TargetOffset = CameraEffects.Lean * motion;
        }

        // ---------- F1 overlay: what the screen is showing ----------

        public string DebugTitle => "Display";

        public void AppendDebugInfo(System.Text.StringBuilder into)
        {
            into.Append("window: ").Append(Screen.width).Append('x').Append(Screen.height)
                .Append("   fit: ").AppendLine(config != null ? config.Fit.ToString() : "-");
            Camera cam = Camera.main;
            if (cam == null || !cam.orthographic) return;
            float tilesHigh = cam.orthographicSize * 2f; // 1 unit = 1 tile
            into.Append("view: ").Append((tilesHigh * cam.aspect).ToString("0.0")).Append(" x ").Append(tilesHigh.ToString("0.0"))
                .Append(" tiles");
            if (pixelPerfect != null) into.Append("   pixel zoom: ").Append(pixelPerfect.pixelRatio).Append('x');
            into.AppendLine();
            into.Append("effects: zoom x").Append(CameraEffects.Zoom.ToString("0.00")).Append("   lean ")
                .Append(CameraEffects.Lean.ToString("0.0")).Append("   held by ")
                .AppendLine(CameraEffects.HeldBy is Object held ? held.name : CameraEffects.HeldBy != null ? "?" : "-");
        }

        public void SetRoomBounds(Collider2D bounds)
        {
            roomBounds = bounds;
            Apply();
        }

        private void Apply()
        {
            if (config == null) return;

            if (composer != null)
            {
                composer.Damping = new Vector3(config.FollowDamping.x, config.FollowDamping.y, 0f);

                ScreenComposerSettings composition = composer.Composition;
                composition.DeadZone.Enabled = config.DeadZone.x > 0f || config.DeadZone.y > 0f;
                composition.DeadZone.Size = config.DeadZone;
                composer.Composition = composition;

                composer.Lookahead = new LookaheadSettings
                {
                    Enabled = config.LookaheadTime > 0f,
                    Time = config.LookaheadTime,
                    Smoothing = config.LookaheadSmoothing,
                    IgnoreY = false,
                };
            }

            // Resolved late: Main Camera may not exist in Awake.
            if (pixelPerfect == null && Camera.main != null) pixelPerfect = Camera.main.GetComponent<PixelPerfectCamera>();

            if (pixelPerfect != null)
            {
                // Framing for non-multiple window sizes.
                switch (config.Fit)
                {
                    case WindowFit.FillWindow:
                        // Whole-number scale, view widened to fill (no bars). Crop Frame = None does it.
                        // Don't pre-widen the reference: rounding can drop the zoom a step.
                        pixelPerfect.cropFrame = PixelPerfectCamera.CropFrame.None;
                        break;

                    case WindowFit.FixedView:
                        // Reference view, upscaled to fit (Stretch Fill); Retro AA keeps pixels even.
                        pixelPerfect.cropFrame = PixelPerfectCamera.CropFrame.StretchFill;
                        break;

                    default: // BlackBars
                        pixelPerfect.cropFrame = PixelPerfectCamera.CropFrame.Windowbox;
                        break;
                }

                // Snapping mode is a look decision: from config.
                pixelPerfect.gridSnapping = config.PixelSnapping switch
                {
                    PixelSnapMode.SnapSpritesToPixels => PixelPerfectCamera.GridSnapping.PixelSnapping,
                    PixelSnapMode.UpscaleRenderTexture => PixelPerfectCamera.GridSnapping.UpscaleRenderTexture,
                    _ => PixelPerfectCamera.GridSnapping.None,
                };

                // World on screen: reference, smaller while zoomed in.
                ApplyReference(CameraEffects.ZoomedReference(ConfigReference, CameraEffects.Zoom));
            }

            if (confiner != null)
            {
                confiner.Damping = config.EdgeDamping;
                confiner.SlowingDistance = config.EdgeSlowingDistance;
                if (confiner.BoundingShape2D != roomBounds)
                {
                    confiner.BoundingShape2D = roomBounds;
                    confiner.InvalidateBoundingShapeCache();
                }
            }
        }

        /// <summary>Config reference resolution (640x360 if unset).</summary>
        private Vector2Int ConfigReference
        {
            get
            {
                Vector2Int reference = config.ReferenceResolution;
                return reference.x <= 0 || reference.y <= 0 ? new Vector2Int(640, 360) : reference;
            }
        }

        /// <summary>Render `reference` pixels of world.</summary>
        private void ApplyReference(Vector2Int reference)
        {
            if (pixelPerfect == null) return;
            appliedReference = reference;
            pixelPerfect.refResolutionX = reference.x;
            pixelPerfect.refResolutionY = reference.y;

            // CinemachinePixelPerfect snaps the lens size, so the lens must know the reference too.
            if (cinemachineCamera != null && pixelPerfect.assetsPPU > 0)
            {
                LensSettings lens = cinemachineCamera.Lens;
                lens.OrthographicSize = reference.y / 2f / pixelPerfect.assetsPPU;
                cinemachineCamera.Lens = lens;
            }
        }
    }
}
