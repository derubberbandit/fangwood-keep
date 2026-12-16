using UnityEngine;

namespace Fangwood.Data
{
    /// <summary>A contract tied to one authored monster instance, not every monster of a species.</summary>
    [CreateAssetMenu(menuName = "Fangwood/Hunt Quest")]
    public class HuntQuestDefinition : GameDataAsset
    {
        protected override string IdPrefix => "quest";

        public string giverName;
        public string giverTitle;
        public Sprite giverSprite;
        public string targetSaveId;
        [TextArea] public string offer;
        [TextArea] public string reminder;
        [TextArea] public string success;
        [TextArea] public string thanks;
        [TextArea] public string directions;
        [Min(0)] public int gold;
        [Min(0)] public int experience;
    }
}
