using UnityEngine;

public class MonsterHpBar : MonoBehaviour
{
    [SerializeField] private Transform hpFill;
    [SerializeField] private SpriteRenderer fillRenderer;

    private Vector3 initialFillScale;
    private Vector3 initialFillPosition;
    private float initialFillWidth;

    private void Awake()
    {
        CacheFill();
    }

    public void SetHealth(int currentHealth, int maxHealth)
    {
        float ratio = maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;
        SetFillAmount(ratio);
    }

    public void SetFillAmount(float amount)
    {
        if (hpFill == null)
        {
            return;
        }

        if (initialFillScale == Vector3.zero)
        {
            CacheFill();
        }

        float clampedAmount = Mathf.Clamp01(amount);
        Vector3 scale = initialFillScale;
        scale.x = initialFillScale.x * clampedAmount;

        Vector3 position = initialFillPosition;
        position.x = initialFillPosition.x - initialFillWidth * (1f - clampedAmount) * 0.5f;

        hpFill.localScale = scale;
        hpFill.localPosition = position;
    }

    private void CacheFill()
    {
        if (hpFill == null)
        {
            return;
        }

        initialFillScale = hpFill.localScale;
        initialFillPosition = hpFill.localPosition;
        initialFillWidth = Mathf.Abs(initialFillScale.x) * GetFillWidth();
    }

    private float GetFillWidth()
    {
        if (fillRenderer == null || fillRenderer.sprite == null)
        {
            return 1f;
        }

        return fillRenderer.sprite.bounds.size.x;
    }
}


