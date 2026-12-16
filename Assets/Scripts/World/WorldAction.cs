using UnityEngine;

namespace Fangwood.World
{
    /// <summary>A reachable scene object. The same action is used by E and by the free cursor.</summary>
    public abstract class WorldAction : MonoBehaviour
    {
        public abstract string Prompt { get; }
        public abstract void Use();
        public virtual Vector3 UsePoint => transform.position;
        public virtual float Range => 3f;
    }
}
