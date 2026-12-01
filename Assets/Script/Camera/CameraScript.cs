using UnityEngine;

/// <summary>
/// Reusable 2D parallax helper (upgraded from legacy CameraScript).
/// Attach to any background sprite or layer for smooth parallax scrolling with optional wrapping.
/// </summary>
public class CameraScript : MonoBehaviour
{
    public Transform cameraTransform;
    public float parallaxFactor = 0.5f;
    public bool wrapHorizontally = false;
    public bool wrapVertically = false;
    public float wrapWidth = 40f;
    public float wrapHeight = 24f;

    private Vector3 lastCameraPosition;

    void Start()
    {
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
        if (cameraTransform != null)
        {
            lastCameraPosition = cameraTransform.position;
        }
    }

    void LateUpdate()
    {
        if (cameraTransform == null) return;

        Vector3 deltaMovement = cameraTransform.position - lastCameraPosition;
        transform.position += new Vector3(deltaMovement.x * parallaxFactor, deltaMovement.y * parallaxFactor, 0f);
        lastCameraPosition = cameraTransform.position;

        Vector3 p = transform.position;
        if (wrapHorizontally && wrapWidth > 0.1f)
        {
            if (Mathf.Abs(cameraTransform.position.x - p.x) >= wrapWidth)
            {
                float offset = (cameraTransform.position.x - p.x) % wrapWidth;
                p.x = cameraTransform.position.x - offset;
            }
        }
        if (wrapVertically && wrapHeight > 0.1f)
        {
            if (Mathf.Abs(cameraTransform.position.y - p.y) >= wrapHeight)
            {
                float offset = (cameraTransform.position.y - p.y) % wrapHeight;
                p.y = cameraTransform.position.y - offset;
            }
        }
        transform.position = p;
    }
}
