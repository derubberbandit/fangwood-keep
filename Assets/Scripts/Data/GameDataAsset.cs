using UnityEngine;

namespace Fangwood.Data
{
    /// <summary>
    /// Base class for all content assets (items, spells, classes, monsters).
    /// The id is what save files and lookups use, so it must stay stable once content ships.
    /// </summary>
    public abstract class GameDataAsset : ScriptableObject
    {
        [Tooltip("Stable unique id, e.g. \"item.short_sword\". Saves reference this, so don't change it casually.")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [TextArea(2, 6)]
        [SerializeField] private string description;
        [SerializeField] private Sprite icon;

        public string Id => id;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public string Description => description;
        public Sprite Icon => icon;

        /// <summary>Prefix used when generating an id, e.g. "item".</summary>
        protected abstract string IdPrefix { get; }

#if UNITY_EDITOR
        protected virtual void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                id = IdPrefix + "." + name.Trim().ToLowerInvariant().Replace(' ', '_');
                UnityEditor.EditorUtility.SetDirty(this);
            }
        }
#endif
    }
}
