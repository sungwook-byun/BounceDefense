using UnityEngine;

[CreateAssetMenu(fileName = "MonsterData", menuName = "Bounce Defense/Monster Data")]
public class MonsterData : ScriptableObject
{
    [SerializeField] private string monsterName;
    [SerializeField] private MonsterController monsterPrefab;
    [SerializeField] private int maxHealth = 10;
    [SerializeField] private int attackDamage = 10;
    [SerializeField] private int expReward = 10;
    [SerializeField] private Vector2Int gridSize = Vector2Int.one;
    [SerializeField] private int poolPrewarmCount = 4;

    public string MonsterName => monsterName;
    public MonsterController Prefab => monsterPrefab;
    public int MaxHealth => maxHealth;
    public int AttackDamage => attackDamage;
    public int ExpReward => expReward;
    public Vector2Int GridSize => gridSize;
    public int PrewarmCount => poolPrewarmCount;

    private void OnValidate()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        attackDamage = Mathf.Max(1, attackDamage);
        expReward = Mathf.Max(0, expReward);
        gridSize.x = Mathf.Max(1, gridSize.x);
        gridSize.y = Mathf.Max(1, gridSize.y);
        poolPrewarmCount = Mathf.Max(0, poolPrewarmCount);
    }
}
