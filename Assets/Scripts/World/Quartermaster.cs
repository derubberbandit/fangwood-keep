using Fangwood.UI;
using UnityEngine;

namespace Fangwood.World
{
    public class Quartermaster : WorldAction
    {
        public ShopUI shop;
        public override Vector3 UsePoint => transform.position + Vector3.up;
        public override string Prompt => "Trade with " + name;
        public override void Use() => shop.Open();
    }
}
