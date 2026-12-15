using UnityEngine;

namespace Fangwood.Monsters
{
    /// <summary>Turns this object to face the camera around the vertical axis only, so sprites stay upright.</summary>
    public class BillboardSprite : MonoBehaviour
    {
        private Camera targetCamera;

        private void LateUpdate()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;

            Vector3 toCamera = targetCamera.transform.position - transform.position;
            toCamera.y = 0f;
            if (toCamera.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.LookRotation(-toCamera.normalized, Vector3.up);
        }
    }
}
