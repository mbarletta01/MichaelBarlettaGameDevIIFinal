using System.Collections.Generic;
using GarlicGame.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace GarlicGame.Player
{
    /// <summary>
    /// Ricochet "bullet time" look: afterimages while flying, screen effect during the chain. Watches only.
    /// Numbers: RicochetBulletTimeConfig. Real time (runs through hitstop).
    /// </summary>
    [RequireComponent(typeof(PlayerRicochetSkill))]
    public class RicochetBulletTimeView : MonoBehaviour
    {
        [SerializeField] private RicochetBulletTimeConfig config;
        [Tooltip("Body sprite to copy. Empty = first under Visual.")]
        [SerializeField] private SpriteRenderer body;

        private PlayerRicochetSkill skill;
        private readonly List<(SpriteRenderer image, float bornAt)> images = new List<(SpriteRenderer, float)>();
        private int nextImage;
        private float nextImageAt;
        private Volume volume;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            skill = GetComponent<PlayerRicochetSkill>();
            if (body == null)
            {
                Transform visual = transform.Find("Visual");
                if (visual != null) body = visual.GetComponentInChildren<SpriteRenderer>(true);
            }
            if (config == null) { Debug.LogError($"{name}: RicochetBulletTimeView has no RicochetBulletTimeConfig.", this); enabled = false; }
        }

        private void OnDisable()
        {
            foreach ((SpriteRenderer image, float _) in images) if (image != null) image.enabled = false;
            if (volume != null) volume.weight = 0f;
        }

        private void OnDestroy()
        {
            foreach ((SpriteRenderer image, float _) in images) if (image != null) Destroy(image.gameObject);
            if (volume != null) Destroy(volume.gameObject);
        }

        private void LateUpdate()
        {
            float now = Time.unscaledTime;
            if (config.Afterimages && body != null && skill.IsTripping && now >= nextImageAt)
            {
                LeaveAfterimage(now);
                nextImageAt = now + config.AfterimageInterval;
            }
            FadeAfterimages(now);
            BlendScreenEffect(skill.IsActive && !skill.IsInRhythmSegment);
        }

        private void LeaveAfterimage(float now)
        {
            if (images.Count < config.MaxAfterimages) images.Add((CreateImage(), now));
            (SpriteRenderer image, float _) = images[nextImage];
            images[nextImage] = (image, now);
            nextImage = (nextImage + 1) % images.Count;

            image.sprite = body.sprite;
            image.flipX = body.flipX;
            image.flipY = body.flipY;
            image.sortingLayerID = body.sortingLayerID;
            image.sortingOrder = body.sortingOrder - 1; // behind the real body
            image.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
            image.transform.localScale = body.transform.lossyScale;
            image.enabled = true;
        }

        private void FadeAfterimages(float now)
        {
            foreach ((SpriteRenderer image, float bornAt) in images)
            {
                if (image == null || !image.enabled) continue;
                float t = (now - bornAt) / config.AfterimageLifetime;
                if (t >= 1f) { image.enabled = false; continue; }
                Color c = config.AfterimageColor;
                c.a *= 1f - t;
                image.color = c;
            }
        }

        // Not parented: they stay behind.
        private SpriteRenderer CreateImage()
        {
            var go = new GameObject("RicochetAfterimage");
            var image = go.AddComponent<SpriteRenderer>();
            image.sharedMaterial = body.sharedMaterial;
            image.enabled = false;
            return image;
        }

        private void BlendScreenEffect(bool on)
        {
            if (config.ScreenEffect == null) return;
            if (volume == null)
            {
                var go = new GameObject("RicochetBulletTimeVolume") { layer = 0 }; // the camera reads volumes on Default
                volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 10f; // over the room's own post-processing
                volume.sharedProfile = config.ScreenEffect;
                volume.weight = 0f;
            }
            float target = on ? config.ScreenEffectStrength * (Systems.PlayerOptions.ReduceFlashing ? 0.35f : 1f) : 0f;
            float seconds = on ? config.FadeIn : config.FadeOut;
            float step = seconds > 0f ? Time.unscaledDeltaTime / seconds : 1f;
            volume.weight = Mathf.MoveTowards(volume.weight, target, step * Mathf.Max(config.ScreenEffectStrength, 0.01f));
        }
    }
}
