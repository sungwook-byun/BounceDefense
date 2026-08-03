using System.Collections.Generic;
using UnityEngine;
using CartoonFX;

public class SkillVfx : MonoBehaviour
{
    [SerializeField] private VfxEntry fire;
    [SerializeField] private VfxEntry ice;
    [SerializeField] private VfxEntry cluster;
    [SerializeField] private VfxEntry laser;
    [SerializeField] private VfxEntry ghost;

    private readonly Dictionary<GameObject, Queue<VfxInstance>> pools = new();
    private readonly Dictionary<MonsterController, VfxInstance> fireByMonster = new();
    private readonly Dictionary<MonsterController, VfxInstance> iceByMonster = new();
    private readonly List<VfxInstance> activeInstances = new();
    private bool shuttingDown;

    private void Awake()
    {
        CFXR_Effect.GlobalDisableCameraShake = true;
        Prewarm(fire);
        Prewarm(ice);
        Prewarm(cluster);
        Prewarm(laser);
        Prewarm(ghost);
    }

    private void OnEnable()
    {
        shuttingDown = false;
    }

    // 활성화된 스킬 이펙트의 유지 시간과 반환 시점을 관리하는 함수
    private void Update()
    {
        if (shuttingDown)
        {
            return;
        }

        for (int i = activeInstances.Count - 1; i >= 0; i--)
        {
            VfxInstance instance = activeInstances[i];

            if (instance == null || instance.IsValid == false)
            {
                ClearOwner(instance);
                activeInstances.RemoveAt(i);
                continue;
            }

            instance.TimeLeft -= Time.deltaTime;

            if (instance.FollowTarget != null && instance.FollowTarget.gameObject.activeInHierarchy == false)
            {
                ReturnInstance(instance);
                activeInstances.RemoveAt(i);
                continue;
            }

            if (instance.TimeLeft <= 0f)
            {
                ReturnInstance(instance);
                activeInstances.RemoveAt(i);
            }
        }
    }

    public void PlayFire(MonsterController monster, float duration)
    {
        if (shuttingDown || isActiveAndEnabled == false)
        {
            return;
        }

        PlayOnMonster(fire, monster, duration, fireByMonster);
    }

    public void PlayIce(MonsterController monster, float duration)
    {
        if (shuttingDown || isActiveAndEnabled == false)
        {
            return;
        }

        PlayOnMonster(ice, monster, duration, iceByMonster);
    }

    public void PlayCluster(Vector3 position)
    {
        if (shuttingDown || isActiveAndEnabled == false)
        {
            return;
        }

        PlayAt(cluster, position, cluster.Duration);
    }

    public void PlayLaser(float y)
    {
        if (shuttingDown || isActiveAndEnabled == false)
        {
            return;
        }

        Vector3 position = new Vector3(0f, y, 0f);
        PlayAt(laser, position, laser.Duration);
    }

    public void PlayGhost(Vector3 position)
    {
        if (shuttingDown || isActiveAndEnabled == false)
        {
            return;
        }

        PlayAt(ghost, position, ghost.Duration);
    }

    private void OnDisable()
    {
        shuttingDown = true;
        StopActiveVfx();
    }

    private void OnDestroy()
    {
        ClearRuntime();
    }

    // 몬스터에게 붙어 지속되는 스킬 이펙트를 재생하는 함수
    private void PlayOnMonster(VfxEntry entry, MonsterController monster, float duration, Dictionary<MonsterController, VfxInstance> activeMap)
    {
        if (entry.Prefab == null || monster == null)
        {
            return;
        }

        if (activeMap.TryGetValue(monster, out VfxInstance current) && current != null && current.IsValid)
        {
            current.TimeLeft = Mathf.Max(current.TimeLeft, duration);
            return;
        }

        activeMap.Remove(monster);

        VfxInstance instance = GetInstance(entry);

        if (instance == null)
        {
            return;
        }

        instance.OwnerMap = activeMap;
        instance.FollowTarget = monster.transform;
        instance.MapKey = monster;
        instance.TimeLeft = Mathf.Max(duration, entry.Duration);
        instance.Transform.SetParent(monster.transform, false);
        instance.Transform.localPosition = entry.Offset;
        instance.Transform.localRotation = Quaternion.identity;
        instance.Transform.localScale = entry.Scale;
        instance.GameObject.SetActive(true);
        instance.Play();
        activeMap[monster] = instance;
        activeInstances.Add(instance);
    }

    // 특정 위치에서 한 번 재생되는 스킬 이펙트를 실행하는 함수
    private void PlayAt(VfxEntry entry, Vector3 position, float duration)
    {
        if (entry.Prefab == null)
        {
            return;
        }

        VfxInstance instance = GetInstance(entry);

        if (instance == null)
        {
            return;
        }

        instance.OwnerMap = null;
        instance.FollowTarget = null;
        instance.MapKey = null;
        instance.TimeLeft = Mathf.Max(duration, entry.Duration);
        instance.Transform.SetParent(GetPoolRoot(), false);
        instance.Transform.position = position + entry.Offset;
        instance.Transform.rotation = Quaternion.identity;
        instance.Transform.localScale = entry.Scale;
        instance.GameObject.SetActive(true);
        instance.Play();
        activeInstances.Add(instance);
    }

    // 스킬 이펙트 풀을 미리 채워 런타임 생성 부담을 줄이는 함수
    private void Prewarm(VfxEntry entry)
    {
        if (entry.Prefab == null)
        {
            return;
        }

        EnsurePool(entry.Prefab);

        Queue<VfxInstance> pool = pools[entry.Prefab];

        while (pool.Count < entry.PrewarmCount)
        {
            pool.Enqueue(CreateInstance(entry.Prefab));
        }
    }

    private VfxInstance GetInstance(VfxEntry entry)
    {
        EnsurePool(entry.Prefab);

        Queue<VfxInstance> pool = pools[entry.Prefab];

        while (pool.Count > 0)
        {
            VfxInstance instance = pool.Dequeue();

            if (instance != null && instance.IsValid)
            {
                return instance;
            }
        }

        return CreateInstance(entry.Prefab);
    }

    private void EnsurePool(GameObject prefab)
    {
        if (prefab != null && pools.ContainsKey(prefab) == false)
        {
            pools.Add(prefab, new Queue<VfxInstance>());
        }
    }

    private VfxInstance CreateInstance(GameObject prefab)
    {
        GameObject instance = Instantiate(prefab, GetPoolRoot());
        instance.SetActive(false);
        return new VfxInstance(prefab, instance);
    }

    // 사용이 끝난 스킬 이펙트를 정리하고 풀로 돌려보내는 함수
    private void ReturnInstance(VfxInstance instance)
    {
        if (instance == null)
        {
            return;
        }

        if (shuttingDown)
        {
            ClearOwner(instance);
            return;
        }

        if (instance.IsValid == false)
        {
            ClearOwner(instance);
            return;
        }

        instance.Stop();

        ClearOwner(instance);

        instance.OwnerMap = null;
        instance.MapKey = null;
        instance.FollowTarget = null;
        instance.Transform.SetParent(GetPoolRoot(), false);
        instance.GameObject.SetActive(false);
        EnsurePool(instance.Prefab);
        pools[instance.Prefab].Enqueue(instance);
    }

    private void ClearRuntime()
    {
        shuttingDown = true;

        for (int i = 0; i < activeInstances.Count; i++)
        {
            ClearOwner(activeInstances[i]);
        }

        activeInstances.Clear();
        fireByMonster.Clear();
        iceByMonster.Clear();
        pools.Clear();
    }

    private void StopActiveVfx()
    {
        for (int i = activeInstances.Count - 1; i >= 0; i--)
        {
            VfxInstance instance = activeInstances[i];
            ClearOwner(instance);

            if (instance == null || instance.IsValid == false)
            {
                continue;
            }

            instance.Stop();
            instance.OwnerMap = null;
            instance.MapKey = null;
            instance.FollowTarget = null;
            instance.GameObject.SetActive(false);
        }

        activeInstances.Clear();
        fireByMonster.Clear();
        iceByMonster.Clear();
    }

    private void ClearOwner(VfxInstance instance)
    {
        if (instance != null && instance.OwnerMap != null && instance.MapKey != null)
        {
            instance.OwnerMap.Remove(instance.MapKey);
        }
    }

    private Transform GetPoolRoot()
    {
#if UNITY_EDITOR
        if (UnityEditor.EditorUtility.IsPersistent(transform))
        {
            return null;
        }
#endif

        return transform;
    }

    [System.Serializable]
    private class VfxEntry
    {
        [SerializeField] private GameObject vfxPrefab;
        [SerializeField] private int poolPrewarmCount = 4;
        [SerializeField] private float duration = 1f;
        [SerializeField] private Vector3 offset;
        [SerializeField] private Vector3 scale = Vector3.one;

        public GameObject Prefab => vfxPrefab;
        public int PrewarmCount => Mathf.Max(0, poolPrewarmCount);
        public float Duration => Mathf.Max(0.01f, duration);
        public Vector3 Offset => offset;
        public Vector3 Scale => scale;
    }

    private class VfxInstance
    {
        public readonly GameObject Prefab;
        public readonly GameObject GameObject;
        public readonly Transform Transform;
        public readonly ParticleSystem[] Particles;
        public Dictionary<MonsterController, VfxInstance> OwnerMap;
        public MonsterController MapKey;
        public Transform FollowTarget;
        public float TimeLeft;
        public bool IsValid => GameObject != null && Transform != null;

        public VfxInstance(GameObject prefab, GameObject gameObject)
        {
            Prefab = prefab;
            GameObject = gameObject;
            Transform = gameObject.transform;
            Particles = gameObject.GetComponentsInChildren<ParticleSystem>(true);
        }

        public void Play()
        {
            if (IsValid == false)
            {
                return;
            }

            for (int i = 0; i < Particles.Length; i++)
            {
                if (Particles[i] == null)
                {
                    continue;
                }

                try
                {
                    Particles[i].Clear(true);
                    Particles[i].Play(true);
                }
                catch (MissingReferenceException)
                {
                }
            }
        }

        public void Stop()
        {
            if (IsValid == false)
            {
                return;
            }

            for (int i = 0; i < Particles.Length; i++)
            {
                if (Particles[i] == null)
                {
                    continue;
                }

                try
                {
                    Particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                catch (MissingReferenceException)
                {
                }
            }
        }
    }
}





