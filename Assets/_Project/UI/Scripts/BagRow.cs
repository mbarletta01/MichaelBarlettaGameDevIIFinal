using GarlicGame.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>
    /// One bag row, made by BagScreen from the row prefab. An item: press = Use / Equip, right = Drop.
    /// An ability: press = into slot 1, right = into slot 2.
    /// </summary>
    public class BagRow : MonoBehaviour
    {
        [SerializeField] private Button itemButton;
        [SerializeField] private TMP_Text itemLabel;
        [SerializeField] private Button dropButton;

        public ItemDefinition Item { get; private set; }       // null on ability rows
        public AbilityDefinition Ability { get; private set; } // null on item rows
        public int SlotIndex { get; private set; }
        public Button ItemButton => itemButton;

        public void Show(int slotIndex, ItemDefinition item, int count, bool inHand, System.Action<BagRow> use, System.Action<BagRow> drop)
        {
            SlotIndex = slotIndex;
            Item = item;
            itemLabel.text = $"{item.DisplayName}  x{count}" + (inHand ? "   <i>in hand</i>" : "");
            itemButton.onClick.RemoveAllListeners();
            itemButton.onClick.AddListener(() => use(this));
            dropButton.gameObject.SetActive(item.CanBeTraded);
            dropButton.onClick.RemoveAllListeners();
            dropButton.onClick.AddListener(() => drop(this));
        }

        /// <summary>Ability row: name + where it's slotted. Press = slot 1, the right button = slot 2.</summary>
        public void ShowAbility(AbilityDefinition ability, string whereLabel, string secondSlotLabel,
            System.Action<BagRow> toFirstSlot, System.Action<BagRow> toSecondSlot)
        {
            Ability = ability;
            Item = null;
            itemLabel.text = $"{ability.DisplayName}   <i>{whereLabel}</i>";
            itemButton.onClick.RemoveAllListeners();
            itemButton.onClick.AddListener(() => toFirstSlot(this));
            dropButton.gameObject.SetActive(true);
            TMP_Text secondLabel = dropButton.GetComponentInChildren<TMP_Text>(true);
            if (secondLabel != null) secondLabel.text = secondSlotLabel;
            dropButton.onClick.RemoveAllListeners();
            dropButton.onClick.AddListener(() => toSecondSlot(this));
        }

        /// <summary>Explicit gamepad / key moves: up and down to the rows around it, right to Drop and back.</summary>
        public void Link(BagRow above, BagRow below)
        {
            bool hasDrop = dropButton.gameObject.activeSelf;
            itemButton.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = above != null ? above.itemButton : null,
                selectOnDown = below != null ? below.itemButton : null,
                selectOnRight = hasDrop ? dropButton : null,
            };
            dropButton.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = above != null ? above.ClosestTo(true) : null,
                selectOnDown = below != null ? below.ClosestTo(true) : null,
                selectOnLeft = itemButton,
            };
        }

        /// <summary>Drop if this row has one and it's wanted, else the item.</summary>
        private Selectable ClosestTo(bool wantDrop) =>
            wantDrop && dropButton.gameObject.activeSelf ? dropButton : itemButton;

        /// <summary>This row's item or Drop button is selected.</summary>
        public bool Owns(GameObject selected) =>
            selected != null && (selected == itemButton.gameObject || selected == dropButton.gameObject);
    }
}
