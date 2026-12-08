using UnityEngine;

public class ParallaxLayer : MonoBehaviour
{
    [Range(0f, 1f)]
    [SerializeField] private float parallaxAmount = 0.2f;

    [Tooltip("Check for 3-panel repeating layers (Sky, Stars, Mountains, Hills). Uncheck for Moon.")]
    [SerializeField] private bool infiniteHorizontal = true;

    private Transform cam;
    private Vector3 startPosition;
    private Vector3 cameraStartPosition;
    private float singleTileWidth;

    private void Awake()
    {
        cam = Camera.main.transform;
        startPosition = transform.position;
        cameraStartPosition = cam.position;

        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
        {
            // Full canvas width in Unity units (works accurately even with Tight mesh type)
            singleTileWidth = sr.sprite.rect.width / sr.sprite.pixelsPerUnit;
        }
    }

    private void LateUpdate()
    {
        float distance = cam.position.x - cameraStartPosition.x;

        Vector3 pos = startPosition;
        pos.x += distance * parallaxAmount;
        transform.position = pos;

        // Seamlessly shift startPosition by 1 tile width when the camera scrolls past it
        if (infiniteHorizontal && singleTileWidth > 0f)
        {
            float relativeDistance = cam.position.x - transform.position.x;

            if (relativeDistance >= singleTileWidth)
            {
                startPosition.x += singleTileWidth;
            }
            else if (relativeDistance <= -singleTileWidth)
            {
                startPosition.x -= singleTileWidth;
            }
        }
    }
}
