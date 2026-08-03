using System.Collections.Generic;
using UnityEngine;

public class DamageTextSpawner : MonoBehaviour
{
    [SerializeField] private DamageText damageTextPrefab;
    [SerializeField] private DamageText comboPrefab;
    private const int DamagePrewarmCount = 16;
    private const int ComboPrewarmCount = 8;
    [SerializeField] private Color monsterDamageColor = Color.white;
    [SerializeField] private Color criticalDamageColor = Color.red;
    [SerializeField] private Color playerDamageColor = Color.white;
    [SerializeField] private float randomOffsetX = 0.12f;
    [SerializeField] private float randomOffsetY = 0.08f;
    [SerializeField] private Vector3 comboOffset = new Vector3(0f, 0.22f, 0f);

    private readonly Queue<DamageText> pool = new();
    private readonly Queue<DamageText> comboPool = new();
    private readonly List<string> comboTextCache = new() { string.Empty };

    private void Awake()
    {
        Prewarm();
    }

    public void ShowMonsterHit(Vector3 position, int damage, bool isCritical)
    {
        Show(position, damage, isCritical ? criticalDamageColor : monsterDamageColor);
    }

    // 몬스터 피해 숫자와 콤보 텍스트를 함께 표시하는 함수
    public void ShowMonsterHit(Vector3 position, int damage, bool isCritical, int comboCount)
    {
        Vector3 textPosition = GetRandomPosition(position);
        ShowText(textPosition, damage.ToString(), isCritical ? criticalDamageColor : monsterDamageColor);

        if (comboCount > 0)
        {
            ShowCombo(textPosition + comboOffset, MakeComboText(comboCount));
        }
    }

    public void ShowPlayerHit(Vector3 position, int damage)
    {
        Show(position, damage, playerDamageColor);
    }

    // 사용이 끝난 데미지 텍스트를 알맞은 풀로 돌려보내는 함수
    public void Release(DamageText view)
    {
        if (view == null)
        {
            return;
        }

        view.gameObject.SetActive(false);

        if (view.UsesComboPool)
        {
            comboPool.Enqueue(view);
            return;
        }

        pool.Enqueue(view);
    }

    private void Show(Vector3 position, int damage, Color color)
    {
        ShowText(GetRandomPosition(position), damage.ToString(), color);
    }

    private void ShowText(Vector3 position, string value, Color color)
    {
        DamageText view = Get();

        if (view != null)
        {
            view.Play(this, position, value, color);
        }
    }

    private void ShowCombo(Vector3 position, string value)
    {
        DamageText view = GetCombo();

        if (view != null)
        {
            view.PlayWithDefaultColor(this, position, value, true);
        }
    }

    private Vector3 GetRandomPosition(Vector3 position)
    {
        position.x += Random.Range(-randomOffsetX, randomOffsetX);
        position.y += Random.Range(0f, randomOffsetY);
        return position;
    }

    // 데미지 텍스트와 콤보 텍스트를 미리 생성하는 함수
    private void Prewarm()
    {
        for (int i = 0; i < DamagePrewarmCount; i++)
        {
            DamageText view = Create(damageTextPrefab);

            if (view != null)
            {
                Release(view);
            }
        }

        for (int i = 0; i < ComboPrewarmCount; i++)
        {
            DamageText view = Create(comboPrefab);

            if (view != null)
            {
                view.PlayWithDefaultColor(this, transform.position, string.Empty, true);
                Release(view);
            }
        }
    }

    private DamageText Get()
    {
        if (pool.Count > 0)
        {
            return pool.Dequeue();
        }

        return Create(damageTextPrefab);
    }

    private DamageText GetCombo()
    {
        if (comboPool.Count > 0)
        {
            return comboPool.Dequeue();
        }

        return Create(comboPrefab);
    }

    private DamageText Create(DamageText source)
    {
        if (source == null)
        {
            return null;
        }

        DamageText view = Instantiate(source, GetPoolRoot());
        view.gameObject.SetActive(false);
        return view;
    }

    private Transform GetPoolRoot()
    {
        return transform;
    }

    // 콤보 수에 맞는 문자열을 캐싱해 재사용하는 함수
    private string MakeComboText(int comboCount)
    {
        while (comboTextCache.Count <= comboCount)
        {
            comboTextCache.Add($"{comboTextCache.Count} COMBO");
        }

        return comboTextCache[comboCount];
    }

    private void OnValidate()
    {
        randomOffsetX = Mathf.Max(0f, randomOffsetX);
        randomOffsetY = Mathf.Max(0f, randomOffsetY);
    }
}




