using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Multi-depth 2D atmospheric parallax layer for BladeNSpell:
/// - Layer 1 (Ground shadow depth): Drifting soft cloud shadows moving slower than the world
/// - Layer 2 (Foreground depth): Glowing arcane fireflies / ambient dust motes shifting faster with parallax
/// Wraps infinitely around the active camera so the arena feels alive and deep everywhere.
/// </summary>
public class ParallaxAtmosphereLayer : MonoBehaviour
{
    private class ParallaxElement
    {
        public Transform Transform;
        public SpriteRenderer Renderer;
        public float ParallaxFactor;
        public Vector2 DriftVelocity;
        public float BaseAlpha;
        public float PulseSpeed;
        public float PulsePhase;
    }

    [Header("Parallax Density")]
    [SerializeField] private int cloudShadowCount = 10;
    [SerializeField] private int arcaneMoteCount = 26;
    [SerializeField] private float wrapHalfWidth = 22f;
    [SerializeField] private float wrapHalfHeight = 14f;

    private Camera mainCam;
    private Vector3 lastCamPos;
    private readonly List<ParallaxElement> elements = new List<ParallaxElement>();
    private bool initialized;

    private void Start()
    {
        Initialize();
    }

    public void Initialize()
    {
        if (initialized) return;
        mainCam = Camera.main;
        if (mainCam == null) return;

        lastCamPos = mainCam.transform.position;
        var feel = GameFeelManager.EnsureInstance();
        Sprite circleSprite = feel.GetSoftCircleSprite();

        // 1. Soft drifting cloud shadows (above Ground, below Warning/NPCs)
        for (int i = 0; i < cloudShadowCount; i++)
        {
            var go = new GameObject($"ParallaxCloudShadow_{i}");
            go.transform.SetParent(transform, false);
            go.transform.position = RandomPointAround(lastCamPos);
            float sx = Random.Range(7f, 14f);
            float sy = Random.Range(4.5f, 9f);
            go.transform.localScale = new Vector3(sx, sy, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circleSprite;
            sr.sortingLayerName = "Ground";
            sr.sortingOrder = 15;
            float alpha = Random.Range(0.08f, 0.16f);
            sr.color = new Color(0.04f, 0.08f, 0.15f, alpha);

            elements.Add(new ParallaxElement
            {
                Transform = go.transform,
                Renderer = sr,
                ParallaxFactor = Random.Range(0.18f, 0.30f),
                DriftVelocity = new Vector2(Random.Range(0.25f, 0.55f), Random.Range(-0.12f, 0.12f)),
                BaseAlpha = alpha,
                PulseSpeed = 0f,
                PulsePhase = 0f
            });
        }

        // 2. Glowing ambient dust / arcane fireflies (foreground parallax)
        Color[] motePalette =
        {
            new Color(0.45f, 0.94f, 1.00f, 1f), // Arcane Cyan
            new Color(1.00f, 0.84f, 0.42f, 1f), // Warm Gold
            new Color(0.75f, 0.98f, 0.65f, 1f)  // Meadow Firefly
        };

        for (int i = 0; i < arcaneMoteCount; i++)
        {
            var go = new GameObject($"ParallaxMote_{i}");
            go.transform.SetParent(transform, false);
            go.transform.position = RandomPointAround(lastCamPos);
            float scale = Random.Range(0.18f, 0.46f);
            go.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circleSprite;
            sr.sortingLayerName = "Player";
            sr.sortingOrder = 25;
            Color tint = motePalette[i % motePalette.Length];
            float alpha = Random.Range(0.22f, 0.52f);
            sr.color = new Color(tint.r, tint.g, tint.b, alpha);

            elements.Add(new ParallaxElement
            {
                Transform = go.transform,
                Renderer = sr,
                ParallaxFactor = Random.Range(-0.18f, -0.06f), // Foreground shifts opposite camera delta for depth!
                DriftVelocity = new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(0.15f, 0.55f)),
                BaseAlpha = alpha,
                PulseSpeed = Random.Range(1.4f, 3.2f),
                PulsePhase = Random.Range(0f, Mathf.PI * 2f)
            });
        }

        initialized = true;
    }

    private Vector3 RandomPointAround(Vector3 center)
    {
        return new Vector3(
            center.x + Random.Range(-wrapHalfWidth, wrapHalfWidth),
            center.y + Random.Range(-wrapHalfHeight, wrapHalfHeight),
            0f
        );
    }

    private void LateUpdate()
    {
        if (!initialized) return;
        if (mainCam == null)
        {
            mainCam = Camera.main;
            if (mainCam == null) return;
            lastCamPos = mainCam.transform.position;
        }

        Vector3 camPos = mainCam.transform.position;
        Vector3 camDelta = camPos - lastCamPos;
        lastCamPos = camPos;

        float dt = Time.deltaTime;
        float time = Time.time;
        float spanX = wrapHalfWidth * 2f;
        float spanY = wrapHalfHeight * 2f;

        for (int i = 0; i < elements.Count; i++)
        {
            var el = elements[i];
            Vector3 p = el.Transform.position;

            // Parallax movement + gentle ambient drift
            p.x += camDelta.x * el.ParallaxFactor + el.DriftVelocity.x * dt;
            p.y += camDelta.y * el.ParallaxFactor + el.DriftVelocity.y * dt;

            // Seamless toroidal wrap around camera
            if (p.x - camPos.x > wrapHalfWidth) p.x -= spanX;
            else if (p.x - camPos.x < -wrapHalfWidth) p.x += spanX;

            if (p.y - camPos.y > wrapHalfHeight) p.y -= spanY;
            else if (p.y - camPos.y < -wrapHalfHeight) p.y += spanY;

            el.Transform.position = p;

            if (el.PulseSpeed > 0f && el.Renderer != null)
            {
                Color c = el.Renderer.color;
                c.a = el.BaseAlpha * (0.55f + 0.45f * Mathf.Sin(time * el.PulseSpeed + el.PulsePhase));
                el.Renderer.color = c;
            }
        }
    }
}
