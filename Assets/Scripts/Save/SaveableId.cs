using System.Text;
using UnityEngine;

namespace Fangwood.Save
{
    /// <summary>
    /// Stable id for a scene object whose state goes into save files (monsters now; doors and chests later).
    /// Leave the id empty to use the object's hierarchy path, which is stable as long as you don't rename or
    /// reorder the object. Give it an explicit id when the object will be moved around while editing.
    /// Objects without this component are saved by hierarchy path too (see <see cref="For"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public class SaveableId : MonoBehaviour
    {
        [Tooltip("Unique within the scene, e.g. \"testroom.skeleton.1\". Empty = hierarchy path.")]
        [SerializeField] private string id;

        public string Id => string.IsNullOrWhiteSpace(id) ? HierarchyPath(transform) : id;

        public void SetId(string newId) => id = newId;

        /// <summary>The save id of any scene object: its SaveableId if it has one, otherwise its hierarchy path.</summary>
        public static string For(GameObject go)
        {
            if (go == null) return null;
            var saveable = go.GetComponent<SaveableId>();
            return saveable != null ? saveable.Id : HierarchyPath(go.transform);
        }

        /// <summary>"Parent/Child#index" with the sibling index, so two siblings with the same name stay distinct.</summary>
        public static string HierarchyPath(Transform t)
        {
            var sb = new StringBuilder();
            for (var current = t; current != null; current = current.parent)
            {
                string part = current.name + "#" + current.GetSiblingIndex();
                sb.Insert(0, sb.Length == 0 ? part : part + "/");
            }
            return sb.ToString();
        }
    }
}
