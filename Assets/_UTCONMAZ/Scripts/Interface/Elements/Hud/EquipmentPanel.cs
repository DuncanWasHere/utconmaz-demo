using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Interface {
    [UxmlElement]
    public partial class EquipmentPanel : VisualElement {
        private readonly VisualElement bodyElement;
        private readonly VisualElement iconShellElement;
        private readonly VisualElement iconElement;
        private readonly VisualElement ammoColumnElement;
        private readonly VisualElement ammoRowElement;
        private readonly Label ammoCurrentElement;
        private readonly Label ammoSeparatorElement;
        private readonly Label ammoReserveElement;
        private readonly VisualElement ammoLabelShellElement;
        private readonly Label ammoLabelElement;

        private string weaponName = "UNARMED";
        private string ammoLabel = string.Empty;
        private int ammoCurrent;
        private int ammoReserve;
        private bool showAmmo = true;
        private bool singleCount;

        [UxmlAttribute]
        public string WeaponName {
            get => weaponName;
            set {
                weaponName = string.IsNullOrWhiteSpace(value) ? "UNARMED" : value.Trim().ToUpperInvariant();
                tooltip = weaponName;
            }
        }

        [UxmlAttribute]
        public string AmmoLabel {
            get => ammoLabel;
            set {
                ammoLabel = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();
                ammoLabelElement.text = ammoLabel;
                RefreshAmmo();
            }
        }

        [UxmlAttribute]
        public int AmmoCurrent {
            get => ammoCurrent;
            set {
                ammoCurrent = Mathf.Max(0, value);
                RefreshAmmo();
            }
        }

        [UxmlAttribute]
        public int AmmoReserve {
            get => ammoReserve;
            set {
                ammoReserve = Mathf.Max(0, value);
                RefreshAmmo();
            }
        }

        [UxmlAttribute]
        public bool ShowAmmo {
            get => showAmmo;
            set {
                showAmmo = value;
                RefreshAmmo();
            }
        }

        [UxmlAttribute]
        public bool SingleCount {
            get => singleCount;
            set {
                singleCount = value;
                EnableInClassList("is-single-count", singleCount);
                RefreshAmmo();
            }
        }

        public VisualElement IconElement => iconElement;

        public EquipmentPanel() {
            AddToClassList("equipment-panel");

            bodyElement = new VisualElement();
            bodyElement.AddToClassList("equipment-panel__body");

            iconShellElement = new VisualElement();
            iconShellElement.AddToClassList("equipment-panel__icon-shell");

            iconElement = new VisualElement();
            iconElement.AddToClassList("equipment-panel__icon");

            ammoColumnElement = new VisualElement();
            ammoColumnElement.AddToClassList("equipment-panel__ammo-column");

            ammoRowElement = new VisualElement();
            ammoRowElement.AddToClassList("equipment-panel__ammo-row");

            ammoCurrentElement = new Label();
            ammoCurrentElement.AddToClassList("equipment-panel__ammo-current");

            ammoSeparatorElement = new Label("/");
            ammoSeparatorElement.AddToClassList("equipment-panel__ammo-separator");

            ammoReserveElement = new Label();
            ammoReserveElement.AddToClassList("equipment-panel__ammo-reserve");

            ammoLabelShellElement = new VisualElement();
            ammoLabelShellElement.AddToClassList("equipment-panel__ammo-label-shell");

            ammoLabelElement = new Label();
            ammoLabelElement.AddToClassList("equipment-panel__ammo-label");

            iconShellElement.Add(iconElement);
            ammoRowElement.Add(ammoCurrentElement);
            ammoRowElement.Add(ammoSeparatorElement);
            ammoRowElement.Add(ammoReserveElement);
            ammoLabelShellElement.Add(ammoLabelElement);
            ammoColumnElement.Add(ammoRowElement);
            ammoColumnElement.Add(ammoLabelShellElement);

            bodyElement.Add(iconShellElement);
            bodyElement.Add(ammoColumnElement);

            Add(bodyElement);

            pickingMode = PickingMode.Ignore;

            WeaponName = "UNARMED";
            ClearReadout();
        }

        public void SetWeapon(string displayName, string ammoTypeLabel, int currentAmmo, int reserveAmmo, bool shouldShowAmmo, Texture2D icon = null) {
            style.display = DisplayStyle.Flex;

            SingleCount = false;
            WeaponName = displayName;
            AmmoLabel = ammoTypeLabel;

            ammoCurrent = Mathf.Max(0, currentAmmo);
            ammoReserve = Mathf.Max(0, reserveAmmo);
            showAmmo = shouldShowAmmo;

            if (icon != null) {
                iconElement.style.backgroundImage = new StyleBackground(icon);
            }

            RefreshAmmo();
        }

        public void SetItem(string displayName, int quantity, Texture2D icon = null) {
            style.display = DisplayStyle.Flex;

            SingleCount = true;
            WeaponName = displayName;
            AmmoLabel = "ITEM";

            ammoCurrent = Mathf.Max(1, quantity);
            ammoReserve = 0;
            showAmmo = true;

            if (icon != null) {
                iconElement.style.backgroundImage = new StyleBackground(icon);
            }

            RefreshAmmo();
        }

        public void ClearReadout() {
            WeaponName = "UNARMED";
            AmmoLabel = string.Empty;

            ammoCurrent = 0;
            ammoReserve = 0;
            showAmmo = false;
            singleCount = false;

            EnableInClassList("is-single-count", false);
            style.display = DisplayStyle.None;
            RefreshAmmo();
        }

        private void RefreshAmmo() {
            bool hasAmmoLabel = !string.IsNullOrWhiteSpace(ammoLabel);
            bool shouldDisplayAmmo = showAmmo && hasAmmoLabel;

            ammoColumnElement.style.display = shouldDisplayAmmo ? DisplayStyle.Flex : DisplayStyle.None;
            ammoSeparatorElement.style.display = singleCount ? DisplayStyle.None : DisplayStyle.Flex;
            ammoReserveElement.style.display = singleCount ? DisplayStyle.None : DisplayStyle.Flex;

            ammoCurrentElement.text = ammoCurrent.ToString();
            ammoReserveElement.text = ammoReserve.ToString();
            ammoLabelElement.text = ammoLabel;
        }
    }
}
