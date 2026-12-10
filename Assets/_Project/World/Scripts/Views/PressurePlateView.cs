using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>Placeholder PressurePlate view: colour and a small sink when pressed. From PressurePlateConfig.</summary>
    public class PressurePlateView : MonoBehaviour
    {
        [Tooltip("Plate to show. Searches this object and parents if empty.")]
        [SerializeField] private PressurePlate plate;
        [Tooltip("The sprite to colour. Found in children if empty.")]
        [SerializeField] private SpriteRenderer body;

        private Vector3 basePosition;

        private void Awake()
        {
            if (plate == null) plate = GetComponentInParent<PressurePlate>();
            if (body == null) body = GetComponentInChildren<SpriteRenderer>();
            if (body != null) basePosition = body.transform.localPosition;
        }

        private void LateUpdate()
        {
            if (plate == null || body == null || plate.Config == null) return;
            PressurePlateConfig config = plate.Config;
            body.color = plate.IsOn ? config.DownColor : config.UpColor;
            body.transform.localPosition = basePosition + Vector3.down * (plate.IsOn ? config.PressDepth : 0f);
        }
    }
}
