using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ResultHpBar : MonoBehaviour
{
    [SerializeField] private Image healthFill;
    [SerializeField] private RectTransform healthFillRect;
    [SerializeField] private TMP_Text percentText;
    [SerializeField] private Image[] stars = new Image[3];
    [SerializeField] private Sprite filledStarSprite;
    [SerializeField] private Sprite emptyStarSprite;

    private int currentHealth;
    private int maxHealth = 1;
    private RectTransform cachedFillRect;
    private Vector2 originalAnchorMin;
    private Vector2 originalAnchorMax;
    private Vector2 originalPivot;
    private Vector2 originalSizeDelta;
    private Vector2 originalAnchoredPosition;
    private bool fillRectCached;

    private void Awake()
    {
        CacheFill();
    }

    private void OnEnable()
    {
        RefreshView();
    }

    public void SetHealth(int currentHealth, int maxHealth)
    {
        this.currentHealth = currentHealth;
        this.maxHealth = Mathf.Max(1, maxHealth);
        RefreshView();
    }

    private void RefreshView()
    {
        float ratio = Mathf.Clamp01((float)currentHealth / maxHealth);

        if (healthFill != null)
        {
            healthFill.fillAmount = ratio;
        }

        SetFill(ratio);

        if (percentText != null)
        {
            percentText.text = $"{Mathf.FloorToInt(ratio * 100f)}%";
        }

        SetStars(ratio);
    }

    private void CacheFill()
    {
        cachedFillRect = healthFillRect;

        if (cachedFillRect == null && healthFill != null)
        {
            cachedFillRect = healthFill.rectTransform;
        }

        if (cachedFillRect == null)
        {
            return;
        }

        originalAnchorMin = cachedFillRect.anchorMin;
        originalAnchorMax = cachedFillRect.anchorMax;
        originalPivot = cachedFillRect.pivot;
        originalSizeDelta = cachedFillRect.sizeDelta;
        originalAnchoredPosition = cachedFillRect.anchoredPosition;
        fillRectCached = true;
    }

    private void SetFill(float ratio)
    {
        if (fillRectCached == false)
        {
            CacheFill();
        }

        if (cachedFillRect == null)
        {
            return;
        }

        float width = Mathf.Max(0f, originalSizeDelta.x * Mathf.Clamp01(ratio));
        Vector2 anchor = new Vector2(originalAnchorMin.x, originalAnchorMin.y);
        Vector2 position = originalAnchoredPosition;
        position.x -= originalSizeDelta.x * originalPivot.x;

        cachedFillRect.anchorMin = anchor;
        cachedFillRect.anchorMax = new Vector2(originalAnchorMin.x, originalAnchorMax.y);
        cachedFillRect.pivot = new Vector2(0f, originalPivot.y);
        cachedFillRect.anchoredPosition = position;
        cachedFillRect.sizeDelta = new Vector2(width, originalSizeDelta.y);
    }

    private void SetStars(float ratio)
    {
        int percent = Mathf.FloorToInt(ratio * 100f);
        int filledCount = percent <= 33 ? 1 : percent <= 66 ? 2 : 3;

        for (int i = 0; i < stars.Length; i++)
        {
            if (stars[i] == null)
            {
                continue;
            }

            stars[i].sprite = i < filledCount ? filledStarSprite : emptyStarSprite;
        }
    }
}
