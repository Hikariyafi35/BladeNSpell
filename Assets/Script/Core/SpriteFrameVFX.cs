using UnityEngine;

/// <summary>
/// Lightweight frame-by-frame sprite sheet animator for spell VFX, arrows, and impacts.
/// Works seamlessly with Object Pooling and dynamic Sprite[] arrays without Animator overhead.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFrameVFX : MonoBehaviour
{
    private SpriteRenderer sr;
    private Sprite[] frames;
    private float fps = 16f;
    private bool loop;
    private bool destroyOnComplete = true;
    private float timer;
    private int currentFrame;
    private bool isPlaying;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    public void Play(
        Sprite[] spriteFrames,
        float framesPerSecond = 16f,
        bool loopAnimation = false,
        bool destroyWhenDone = true,
        string sortingLayer = "Player",
        int sortingOrder = 35,
        Color? tint = null)
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        frames = spriteFrames;
        fps = Mathf.Max(1f, framesPerSecond);
        loop = loopAnimation;
        destroyOnComplete = destroyWhenDone;
        timer = 0f;
        currentFrame = 0;

        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = sortingOrder;
        sr.color = tint ?? Color.white;

        if (frames != null && frames.Length > 0)
        {
            sr.sprite = frames[0];
            isPlaying = true;
        }
        else
        {
            isPlaying = false;
            if (destroyOnComplete) Destroy(gameObject);
        }
    }

    public void Stop()
    {
        isPlaying = false;
    }

    private void Update()
    {
        if (!isPlaying || frames == null || frames.Length == 0) return;

        timer += Time.deltaTime;
        float frameDuration = 1f / fps;
        while (timer >= frameDuration)
        {
            timer -= frameDuration;
            currentFrame++;

            if (currentFrame >= frames.Length)
            {
                if (loop)
                {
                    currentFrame = 0;
                }
                else
                {
                    isPlaying = false;
                    if (destroyOnComplete)
                    {
                        Destroy(gameObject);
                    }
                    return;
                }
            }

            sr.sprite = frames[currentFrame];
        }
    }

    public static SpriteFrameVFX SpawnOneShot(
        Sprite[] frames,
        Vector3 position,
        float scale = 1.8f,
        float fps = 18f,
        float rotationZ = 0f,
        Color? tint = null,
        string sortingLayer = "Player",
        int sortingOrder = 38)
    {
        if (frames == null || frames.Length == 0) return null;

        var go = new GameObject("SpriteFrameVFX");
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, rotationZ));
        go.transform.localScale = Vector3.one * scale;

        var vfx = go.AddComponent<SpriteFrameVFX>();
        vfx.Play(frames, fps, loopAnimation: false, destroyWhenDone: true, sortingLayer: sortingLayer, sortingOrder: sortingOrder, tint: tint);
        return vfx;
    }
}
