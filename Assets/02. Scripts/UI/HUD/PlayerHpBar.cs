using TMPro;
using UnityEngine;

public class PlayerHpBar : MonoBehaviour
{
    [SerializeField] private RectTransform hpFill;
    [SerializeField] private TMP_Text hpText;
    private int maxHealth = 100;
    private int currentHealth = 100;

    private void Awake()
    {
        SetHealth(currentHealth, maxHealth);
    }

    public void SetHealth(int current, int max)
    {
        maxHealth = Mathf.Max(1, max);
        currentHealth = Mathf.Clamp(current, 0, maxHealth);

        float ratio = (float)currentHealth / maxHealth;
        SetFillAmount(ratio);
        UpdateText();
    }

    public void SetCurrentHealth(int current)
    {
        SetHealth(current, maxHealth);
    }

    private void SetFillAmount(float amount)
    {
        if (hpFill == null)
        {
            return;
        }

        Vector2 anchorMax = hpFill.anchorMax;
        anchorMax.x = Mathf.Clamp01(amount);
        hpFill.anchorMax = anchorMax;
    }

    private void UpdateText()
    {
        if (hpText == null)
        {
            return;
        }

        hpText.text = currentHealth.ToString();
    }
}

