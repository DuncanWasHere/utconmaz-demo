using System.Collections.Generic;
using UnityEngine;

namespace Utconmaz.Items {
    [CreateAssetMenu(menuName = "UTCONMAZ/Items/Key")]
    public sealed class KeyItem : Item {
        protected override void AddDefaultTags(List<string> results) {
            AddTag(results, "key");
        }
    }
}
