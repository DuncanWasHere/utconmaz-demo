using UnityEditor;
using UnityEngine;

namespace Utconmaz.Items.Editor {
    [CustomPropertyDrawer(typeof(ItemStack))]
    public sealed class ItemStackPropertyDrawer : PropertyDrawer {
        private const float VerticalGap = 2f;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            EditorGUI.BeginProperty(position, label, property);

            Rect foldoutRect = GetLineRect(position, 0);
            property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, label, true);

            if (property.isExpanded) {
                EditorGUI.indentLevel++;

                Rect fieldsRect = new(
                    position.x,
                    position.y + EditorGUIUtility.singleLineHeight + VerticalGap,
                    position.width,
                    position.height - EditorGUIUtility.singleLineHeight - VerticalGap
                );

                ItemStackEditorFields.Draw(fieldsRect, property);
                EditorGUI.indentLevel--;
            } else {
                ItemStackEditorFields.Normalize(property);
            }

            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
            if (!property.isExpanded) {
                return EditorGUIUtility.singleLineHeight;
            }

            return EditorGUIUtility.singleLineHeight + VerticalGap + ItemStackEditorFields.GetHeight(property);
        }

        private static Rect GetLineRect(Rect position, int line) {
            float lineHeight = EditorGUIUtility.singleLineHeight;
            float y = position.y + line * (lineHeight + VerticalGap);
            return new Rect(position.x, y, position.width, lineHeight);
        }
    }

    internal static class ItemStackEditorFields {
        private const float VerticalGap = 2f;

        public static void Draw(Rect position, SerializedProperty property) {
            Normalize(property);

            SerializedProperty itemProperty = property.FindPropertyRelative("item");
            SerializedProperty quantityProperty = property.FindPropertyRelative("quantity");
            SerializedProperty conditionProperty = property.FindPropertyRelative("condition");
            SerializedProperty loadedAmmoProperty = property.FindPropertyRelative("loadedAmmo");

            int line = 0;

            EditorGUI.PropertyField(GetLineRect(position, line++), itemProperty);

            Item item = itemProperty.objectReferenceValue as Item;

            if (item == null) {
                quantityProperty.intValue = 1;
                conditionProperty.floatValue = -1f;
                ClearLoadedAmmo(loadedAmmoProperty);
                return;
            }

            if (item is IStackableItem) {
                int maxStack = GetMaxStack(item);

                quantityProperty.intValue = EditorGUI.IntSlider(
                    GetLineRect(position, line++),
                    "Quantity",
                    Mathf.Clamp(quantityProperty.intValue, 1, maxStack),
                    1,
                    maxStack
                );
            } else {
                quantityProperty.intValue = 1;
            }

            if (item is IDegradableItem) {
                conditionProperty.floatValue = EditorGUI.Slider(
                    GetLineRect(position, line++),
                    "Condition",
                    conditionProperty.floatValue < 0f ? 1f : conditionProperty.floatValue,
                    0f,
                    1f
                );
            } else {
                conditionProperty.floatValue = -1f;
            }

            if (item is WeaponItem) {
                ClearLoadedAmmo(loadedAmmoProperty);
                return;
            }

            if (item is AmmoMagazineItem ammoMagazineItem) {
                loadedAmmoProperty = EnsureLoadedAmmoExists(property, ammoMagazineItem.capacity);

                EditorGUI.LabelField(GetLineRect(position, line++), "Loaded Ammo", EditorStyles.boldLabel);

                LoadedAmmoProperties loadedAmmoProperties = new(loadedAmmoProperty);

                if (!loadedAmmoProperties.IsValid) {
                    Debug.LogError("ItemStackPropertyDrawer could not read LoadedAmmoState fields.", property.serializedObject.targetObject);
                    return;
                }

                loadedAmmoProperties.AmmoItem.objectReferenceValue = item;

                loadedAmmoProperties.CartridgeCount.intValue = EditorGUI.IntSlider(
                    GetLineRect(position, line++),
                    "Cartridge Count",
                    loadedAmmoProperties.CartridgeCount.intValue,
                    0,
                    Mathf.Max(0, ammoMagazineItem.capacity)
                );

                ClampLoadedMagazine(ammoMagazineItem, item, loadedAmmoProperties);
                return;
            }

            ClearLoadedAmmo(loadedAmmoProperty);
        }

        public static float GetHeight(SerializedProperty property) {
            SerializedProperty itemProperty = property.FindPropertyRelative("item");
            Item item = itemProperty.objectReferenceValue as Item;

            int lineCount = 1;

            if (item == null) {
                return GetHeight(lineCount);
            }

            if (item is IStackableItem) {
                lineCount++;
            }

            if (item is IDegradableItem) {
                lineCount++;
            }

            if (item is AmmoMagazineItem) {
                lineCount += 2;
            }

            return GetHeight(lineCount);
        }

        public static void Normalize(SerializedProperty property) {
            SerializedProperty itemProperty = property.FindPropertyRelative("item");
            SerializedProperty quantityProperty = property.FindPropertyRelative("quantity");
            SerializedProperty conditionProperty = property.FindPropertyRelative("condition");
            SerializedProperty loadedAmmoProperty = property.FindPropertyRelative("loadedAmmo");

            Item item = itemProperty.objectReferenceValue as Item;

            if (quantityProperty.intValue < 1) {
                quantityProperty.intValue = 1;
            }

            if (item is IStackableItem) {
                quantityProperty.intValue = Mathf.Clamp(quantityProperty.intValue, 1, GetMaxStack(item));
            } else {
                quantityProperty.intValue = 1;
            }

            if (item is IDegradableItem) {
                if (conditionProperty.floatValue <= 0f) {
                    conditionProperty.floatValue = 1f;
                }

                conditionProperty.floatValue = Mathf.Clamp01(conditionProperty.floatValue);
            } else {
                conditionProperty.floatValue = -1f;
            }

            if (item is WeaponItem) {
                ClearLoadedAmmo(loadedAmmoProperty);
                return;
            }

            if (item is AmmoMagazineItem ammoMagazineItem) {
                if (loadedAmmoProperty.managedReferenceValue == null) {
                    loadedAmmoProperty = EnsureLoadedAmmoExists(property, ammoMagazineItem.capacity);
                }

                LoadedAmmoProperties loadedAmmoProperties = new(loadedAmmoProperty);

                if (loadedAmmoProperties.IsValid) {
                    NormalizeMagazineAmmo(ammoMagazineItem, item, loadedAmmoProperties);
                }

                return;
            }

            ClearLoadedAmmo(loadedAmmoProperty);
        }

        public static string GetLoadedAmmoSummary(SerializedProperty loadedAmmoProperty) {
            if (loadedAmmoProperty == null || loadedAmmoProperty.managedReferenceValue == null) {
                return "0";
            }

            LoadedAmmoProperties loadedAmmoProperties = new(loadedAmmoProperty);

            if (!loadedAmmoProperties.IsValid) {
                return "0";
            }

            return Mathf.Max(0, loadedAmmoProperties.CartridgeCount.intValue).ToString();
        }

        private static void NormalizeMagazineAmmo(AmmoMagazineItem ammoMagazineItem, Item item, LoadedAmmoProperties loadedAmmoProperties) {
            loadedAmmoProperties.AmmoItem.objectReferenceValue = item;

            loadedAmmoProperties.CartridgeCount.intValue = Mathf.Clamp(
                loadedAmmoProperties.CartridgeCount.intValue,
                0,
                Mathf.Max(0, ammoMagazineItem.capacity)
            );
        }

        private static void ClampLoadedMagazine(AmmoMagazineItem ammoMagazineItem, Item item, LoadedAmmoProperties loadedAmmoProperties) {
            loadedAmmoProperties.AmmoItem.objectReferenceValue = item;
            loadedAmmoProperties.CartridgeCount.intValue = Mathf.Clamp(loadedAmmoProperties.CartridgeCount.intValue, 0, ammoMagazineItem.capacity);
        }

        private static int GetMaxStack(Item item) {
            if (item is IStackableItem stackableItem) {
                return Mathf.Max(1, stackableItem.MaxStack);
            }

            return 1;
        }

        private static float GetHeight(int lineCount) {
            return lineCount * EditorGUIUtility.singleLineHeight + Mathf.Max(0, lineCount - 1) * VerticalGap;
        }

        private static Rect GetLineRect(Rect position, int line) {
            float lineHeight = EditorGUIUtility.singleLineHeight;
            float y = position.y + line * (lineHeight + VerticalGap);
            return new Rect(position.x, y, position.width, lineHeight);
        }

        private static SerializedProperty EnsureLoadedAmmoExists(SerializedProperty itemStackProperty, int defaultCartridgeCount) {
            SerializedProperty loadedAmmoProperty = itemStackProperty.FindPropertyRelative("loadedAmmo");

            if (loadedAmmoProperty.managedReferenceValue != null) {
                return loadedAmmoProperty;
            }

            string path = itemStackProperty.propertyPath;

            loadedAmmoProperty.managedReferenceValue = new LoadedAmmoState {
                cartridgeCount = Mathf.Max(0, defaultCartridgeCount)
            };

            itemStackProperty.serializedObject.ApplyModifiedProperties();
            itemStackProperty.serializedObject.Update();

            SerializedProperty refreshedStackProperty = itemStackProperty.serializedObject.FindProperty(path);
            return refreshedStackProperty.FindPropertyRelative("loadedAmmo");
        }

        private static void ClearLoadedAmmo(SerializedProperty loadedAmmoProperty) {
            if (loadedAmmoProperty == null) {
                return;
            }

            loadedAmmoProperty.managedReferenceValue = null;
        }

        private readonly struct LoadedAmmoProperties {
            public readonly SerializedProperty AmmoItem;
            public readonly SerializedProperty CartridgeCount;

            public bool IsValid => AmmoItem != null && CartridgeCount != null;

            public LoadedAmmoProperties(SerializedProperty loadedAmmoProperty) {
                AmmoItem = loadedAmmoProperty?.FindPropertyRelative("ammoItem");
                CartridgeCount = loadedAmmoProperty?.FindPropertyRelative("cartridgeCount");
            }
        }
    }
}
