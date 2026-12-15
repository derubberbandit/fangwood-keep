using System;

namespace Fangwood.Data
{
    /// <summary>The seven primary attributes. 10 is average; every 2 points above or below is +/-1 bonus.</summary>
    [Serializable]
    public class CharacterAttributes
    {
        public int might = 10;
        public int intellect = 10;
        public int personality = 10;
        public int endurance = 10;
        public int accuracy = 10;
        public int speed = 10;
        public int luck = 10;

        public CharacterAttributes Clone() => (CharacterAttributes)MemberwiseClone();
    }
}
