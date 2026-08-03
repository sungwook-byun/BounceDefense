using System.Collections.Generic;
using UnityEngine;

public class MonsterDeadZone : MonoBehaviour
{
    [SerializeField] private PlayerHp playerHealth;
    [SerializeField] private Transform playerHitPoint;
    private float shakeDuration = 1f;
    private float lungeDuration = 0.18f;
    private float shakeMagnitude = 0.04f;
    private float shakeFrequency = 18f;
    [SerializeField] private DamageTextSpawner damageTextSpawner;

    private readonly Dictionary<Collider2D, MonsterController> monsterCache = new();

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (TryGetMonster(other, out MonsterController monster) == false)
        {
            return;
        }

        Vector3 targetPosition = playerHitPoint != null ? playerHitPoint.position : monster.transform.position;
        monster.StartAttack(playerHealth, targetPosition, shakeDuration, lungeDuration, shakeMagnitude, shakeFrequency, damageTextSpawner);
    }

    private bool TryGetMonster(Collider2D other, out MonsterController monster)
    {
        monster = null;

        if (other == null)
        {
            return false;
        }

        if (monsterCache.TryGetValue(other, out monster) && monster != null)
        {
            return true;
        }

        if (other.TryGetComponent(out monster) == false &&
            (other.attachedRigidbody == null || other.attachedRigidbody.TryGetComponent(out monster) == false))
        {
            monster = other.GetComponentInParent<MonsterController>();
        }

        if (monster == null)
        {
            monsterCache.Remove(other);
            return false;
        }

        monsterCache[other] = monster;
        return true;
    }
}



