using UnityEngine;

namespace Fangwood.World
{
    /// <summary>Both levers follow the gate, including after loading or an obstructed close.</summary>
    public class GateLever : WorldAction
    {
        public SlidingDoor gate;
        public Transform handle;
        public override string Prompt => "Pull lever  -  " + (gate.IsOpen ? "Close " : "Open ") + gate.name;
        public override void Use() => gate.Toggle();

        private Quaternion Target => Quaternion.Euler(gate.IsOpen ? -135f : -45f, 0f, 0f);
        private void Start() => handle.localRotation = Target;
        private void Update() => handle.localRotation = Quaternion.RotateTowards(handle.localRotation, Target, 360f * Time.deltaTime);
    }
}
