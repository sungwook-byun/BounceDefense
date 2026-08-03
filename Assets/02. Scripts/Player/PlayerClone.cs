using System.Collections;
using UnityEngine;

public class PlayerClone : MonoBehaviour
{
    private float activeAlpha = 0.55f;
    private float blinkAlpha = 0.35f;
    private float blinkSpeed = 8f;

    private Color[] baseColors;
    private Coroutine moveRoutine;
    private Coroutine fadeRoutine;
    private bool blinking;
    private SpriteRenderer[] renderers;

    private void Awake()
    {
        CacheSprites();
        SetAlpha(0f);
    }

    private void Update()
    {
        if (blinking == false)
        {
            return;
        }

        float t = (Mathf.Sin(Time.unscaledTime * blinkSpeed) + 1f) * 0.5f;
        SetAlpha(Mathf.Lerp(blinkAlpha, activeAlpha, t));
    }

    public void Show(Vector3 startPosition, Vector3 targetPosition, float duration)
    {
        StopRoutines();
        gameObject.SetActive(true);
        transform.position = startPosition;
        SetAlpha(0f);
        blinking = false;
        moveRoutine = StartCoroutine(MoveIn(startPosition, targetPosition, duration));
    }

    public void Hide(float duration)
    {
        StopRoutines();
        blinking = false;
        fadeRoutine = StartCoroutine(FadeOut(duration));
    }

    public void HideImmediate()
    {
        StopRoutines();
        blinking = false;
        SetAlpha(0f);
        gameObject.SetActive(false);
    }

    public void SetFlip(bool flipX)
    {
        EnsureSprites();

        if (renderers == null)
        {
            return;
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].flipX = flipX;
            }
        }
    }

    private IEnumerator MoveIn(Vector3 startPosition, Vector3 targetPosition, float duration)
    {
        float time = 0f;
        float safeDuration = Mathf.Max(0.01f, duration);

        while (time < safeDuration)
        {
            time += Time.unscaledDeltaTime;
            float ratio = Mathf.Clamp01(time / safeDuration);
            transform.position = Vector3.Lerp(startPosition, targetPosition, ratio);
            SetAlpha(Mathf.Lerp(0f, activeAlpha, ratio));
            yield return null;
        }

        transform.position = targetPosition;
        SetAlpha(activeAlpha);
        blinking = true;
        moveRoutine = null;
    }

    private IEnumerator FadeOut(float duration)
    {
        float time = 0f;
        float safeDuration = Mathf.Max(0.01f, duration);

        while (time < safeDuration)
        {
            time += Time.unscaledDeltaTime;
            float ratio = Mathf.Clamp01(time / safeDuration);
            SetAlpha(Mathf.Lerp(activeAlpha, 0f, ratio));
            yield return null;
        }

        SetAlpha(0f);
        gameObject.SetActive(false);
        fadeRoutine = null;
    }

    private void StopRoutines()
    {
        if (moveRoutine != null)
        {
            StopCoroutine(moveRoutine);
            moveRoutine = null;
        }

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }
    }

    private void CacheSprites()
    {
        if (renderers == null || renderers.Length == 0)
        {
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        baseColors = new Color[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                baseColors[i] = renderers[i].color;
            }
            else
            {
                baseColors[i] = Color.white;
            }
        }
    }

    private void SetAlpha(float alpha)
    {
        EnsureSprites();

        if (renderers == null)
        {
            return;
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
            {
                continue;
            }

            Color color = baseColors != null && i < baseColors.Length ? baseColors[i] : renderers[i].color;
            color.a = alpha;
            renderers[i].color = color;
        }
    }

    private void EnsureSprites()
    {
        if (renderers == null || baseColors == null || baseColors.Length != renderers.Length)
        {
            CacheSprites();
        }
    }
}

