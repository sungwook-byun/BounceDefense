using TMPro;
using UnityEngine;

public class DamageText : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private int sortingOrder = 5;
    private const float Lifetime = 0.65f;
    private const float MoveSpeed = 0.75f;
    private const float ComboMaxMoveAngle = 180f;

    private DamageTextSpawner owner;
    private Color defaultColor;
    private Color baseColor;
    private Vector3 moveDirection = Vector3.up;
    private float timer;

    public bool UsesComboPool { get; private set; }

    private void Awake()
    {
        if (text != null)
        {
            defaultColor = text.color;
            baseColor = defaultColor;
        }

        ApplySortingOrder();
    }

    public void Play(DamageTextSpawner spawner, Vector3 position, int damage, Color color)
    {
        Play(spawner, position, damage.ToString(), color);
    }

    public void Play(DamageTextSpawner spawner, Vector3 position, string value, Color color)
    {
        Play(spawner, position, value, color, false);
    }

    public void Play(DamageTextSpawner spawner, Vector3 position, string value, Color color, bool usesComboPool)
    {
        owner = spawner;
        UsesComboPool = usesComboPool;
        timer = 0f;
        moveDirection = GetMoveDirection();
        transform.position = position;
        gameObject.SetActive(true);
        ApplySortingOrder();

        if (text == null)
        {
            return;
        }

        baseColor = color;
        text.text = value;
        text.color = color;
    }

    public void PlayWithDefaultColor(DamageTextSpawner spawner, Vector3 position, string value, bool usesComboPool)
    {
        owner = spawner;
        UsesComboPool = usesComboPool;
        timer = 0f;
        moveDirection = GetMoveDirection();
        transform.position = position;
        gameObject.SetActive(true);
        ApplySortingOrder();

        if (text == null)
        {
            return;
        }

        baseColor = defaultColor;
        text.text = value;
        text.color = defaultColor;
    }

    private void Update()
    {
        timer += Time.deltaTime;
        transform.position += moveDirection * (MoveSpeed * Time.deltaTime);

        if (text != null)
        {
            float progress = Lifetime > 0f ? Mathf.Clamp01(timer / Lifetime) : 1f;
            Color color = baseColor;
            color.a = baseColor.a * (1f - progress);
            text.color = color;
        }

        if (timer < Lifetime)
        {
            return;
        }

        if (owner != null)
        {
            owner.Release(this);
            return;
        }

        gameObject.SetActive(false);
    }

    private void ApplySortingOrder()
    {
        if (targetRenderer != null)
        {
            targetRenderer.sortingOrder = sortingOrder;
        }
    }

    private Vector3 GetMoveDirection()
    {
        if (UsesComboPool == false)
        {
            return Vector3.up;
        }

        float minAngle = Mathf.Min(0f, ComboMaxMoveAngle);
        float maxAngle = Mathf.Max(0f, ComboMaxMoveAngle);
        float angle = Random.Range(minAngle, maxAngle) * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f).normalized;
    }
}



