using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Wraps the existing 3x3 Tilemap chunks under Grid infinitely around the player (Vampire Survivors style),
/// aligns any uneven hand-placed spacing so seams disappear, and disables legacy map box walls / camera confiner.
/// </summary>
public class InfiniteMapController : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Grid mapGrid;
    [SerializeField] private bool disableLegacyBounds = true;
    [SerializeField] private bool autoSnapInitialGrid = true;

    private readonly List<Transform> chunks = new List<Transform>();
    private float chunkWidth = 52f;
    private float chunkHeight = 31f;
    private float wrapThresholdX;
    private float wrapThresholdY;
    private bool initialized;

    private void Start()
    {
        Initialize();
    }

    public void Initialize(Transform followTarget = null)
    {
        if (initialized) return;

        if (followTarget != null)
        {
            target = followTarget;
        }
        if (target == null)
        {
            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) target = playerObj.transform;
        }

        if (mapGrid == null)
        {
            mapGrid = FindFirstObjectByType<Grid>();
        }
        if (mapGrid == null) return;

        chunks.Clear();
        Tilemap referenceTilemap = null;
        for (int i = 0; i < mapGrid.transform.childCount; i++)
        {
            Transform child = mapGrid.transform.GetChild(i);
            var tm = child.GetComponent<Tilemap>();
            if (tm != null && child.gameObject.activeSelf)
            {
                chunks.Add(child);
                if (referenceTilemap == null)
                {
                    referenceTilemap = tm;
                }
            }
        }

        if (chunks.Count < 4 || referenceTilemap == null)
        {
            return;
        }

        // Measure true tilemap chunk size in world units from cellBounds * grid cellSize
        referenceTilemap.CompressBounds();
        BoundsInt cellBounds = referenceTilemap.cellBounds;
        Vector3 cellSize = mapGrid.cellSize;
        Vector3 gridScale = mapGrid.transform.lossyScale;

        float measuredW = cellBounds.size.x * cellSize.x * Mathf.Abs(gridScale.x);
        float measuredH = cellBounds.size.y * cellSize.y * Mathf.Abs(gridScale.y);

        if (measuredW > 1f && measuredH > 1f)
        {
            // Slight overlap (0.05) hides sub-pixel seams between adjacent chunks
            chunkWidth = measuredW - 0.05f;
            chunkHeight = measuredH - 0.05f;
        }

        if (autoSnapInitialGrid && chunks.Count == 9)
        {
            SnapNineChunksIntoCleanGrid();
        }

        wrapThresholdX = chunkWidth * 1.5f;
        wrapThresholdY = chunkHeight * 1.5f;

        if (disableLegacyBounds)
        {
            DisableStaticBoundsAndConfiner();
        }

        initialized = true;
    }

    private void SnapNineChunksIntoCleanGrid()
    {
        // Place the 9 chunks in a perfect 3x3 grid centered around the player (or origin)
        Vector3 center = target != null ? target.position : Vector3.zero;
        int idx = 0;
        for (int gy = -1; gy <= 1; gy++)
        {
            for (int gx = -1; gx <= 1; gx++)
            {
                Transform chunk = chunks[idx++];
                var tm = chunk.GetComponent<Tilemap>();
                Vector3 localCenterOffset = tm != null ? tm.localBounds.center : Vector3.zero;
                chunk.position = new Vector3(
                    center.x + gx * chunkWidth - localCenterOffset.x,
                    center.y + gy * chunkHeight - localCenterOffset.y,
                    chunk.position.z
                );
            }
        }
    }

    private void DisableStaticBoundsAndConfiner()
    {
        // Disable Cinemachine 2.x confiner so camera can follow infinitely
        var confiner = FindFirstObjectByType<CinemachineConfiner2D>();
        if (confiner != null)
        {
            confiner.enabled = false;
        }
        var legacyConfiner = FindFirstObjectByType<CinemachineConfiner>();
        if (legacyConfiner != null)
        {
            legacyConfiner.enabled = false;
        }

        // Disable static outer box walls ("bound", "bound (1)", "bound (2)", "bound (3)", "CameraBound")
        var allTransforms = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        for (int i = 0; i < allTransforms.Length; i++)
        {
            string n = allTransforms[i].name;
            if (n == "bound" || n.StartsWith("bound (") || n == "CameraBound" || n == "Camera Bounds")
            {
                allTransforms[i].gameObject.SetActive(false);
            }
        }
    }

    private void LateUpdate()
    {
        if (!initialized || target == null) return;

        Vector3 focus = target.position;
        float spanX = chunkWidth * 3f;
        float spanY = chunkHeight * 3f;

        for (int i = 0; i < chunks.Count; i++)
        {
            Transform chunk = chunks[i];
            var tm = chunk.GetComponent<Tilemap>();
            Vector3 worldCenter = tm != null ? chunk.TransformPoint(tm.localBounds.center) : chunk.position;

            float dx = focus.x - worldCenter.x;
            float dy = focus.y - worldCenter.y;

            Vector3 shift = Vector3.zero;
            if (dx > wrapThresholdX) shift.x = spanX;
            else if (dx < -wrapThresholdX) shift.x = -spanX;

            if (dy > wrapThresholdY) shift.y = spanY;
            else if (dy < -wrapThresholdY) shift.y = -spanY;

            if (shift.x != 0f || shift.y != 0f)
            {
                chunk.position += shift;
            }
        }
    }
}
