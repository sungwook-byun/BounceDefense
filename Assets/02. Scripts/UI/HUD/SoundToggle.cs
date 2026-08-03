using UnityEngine;
using UnityEngine.UI;

public class SoundToggle : MonoBehaviour
{
    [SerializeField] private Toggle toggle;
    [SerializeField] private RectTransform handle;
    [SerializeField] private Image background;
    [SerializeField] private float onX = 65f;
    [SerializeField] private float offX = -65f;
    [SerializeField] private Color onColor = new Color(0.35f, 0.85f, 0.45f, 1f);
    [SerializeField] private Color offColor = new Color(0.45f, 0.45f, 0.45f, 1f);

    private const float MoveDuration = 0.14f;

    private float moveTimer;
    private float startX;
    private float targetX;
    private Color startColor;
    private Color targetColor;
    private bool isMoving;

    private void Awake()
    {
        if (toggle != null)
        {
            toggle.onValueChanged.AddListener(OnValueChanged);
            ApplyState(toggle.isOn, true);
        }
    }

    private void OnEnable()
    {
        if (toggle != null)
        {
            ApplyState(toggle.isOn, true);
        }
    }

    private void OnDestroy()
    {
        if (toggle != null)
        {
            toggle.onValueChanged.RemoveListener(OnValueChanged);
        }
    }

    private void Update()
    {
        if (isMoving == false)
        {
            return;
        }

        moveTimer += Time.unscaledDeltaTime;
        float ratio = Mathf.Clamp01(moveTimer / MoveDuration);
        float easedRatio = ratio * ratio * (3f - 2f * ratio);

        SetHandle(Mathf.Lerp(startX, targetX, easedRatio));

        if (background != null)
        {
            background.color = Color.Lerp(startColor, targetColor, easedRatio);
        }

        if (ratio < 1f)
        {
            return;
        }

        isMoving = false;
        SetHandle(targetX);

        if (background != null)
        {
            background.color = targetColor;
        }
    }

    private void OnValueChanged(bool isOn)
    {
        ApplyState(isOn, false);
    }

    private void ApplyState(bool isOn, bool immediate)
    {
        targetX = isOn ? onX : offX;
        targetColor = isOn ? onColor : offColor;

        if (immediate)
        {
            isMoving = false;
            SetHandle(targetX);

            if (background != null)
            {
                background.color = targetColor;
            }

            return;
        }

        moveTimer = 0f;
        startX = handle != null ? handle.anchoredPosition.x : targetX;
        startColor = background != null ? background.color : targetColor;
        isMoving = true;
    }

    private void SetHandle(float x)
    {
        if (handle == null)
        {
            return;
        }

        Vector2 position = handle.anchoredPosition;
        position.x = x;
        handle.anchoredPosition = position;
    }
}


