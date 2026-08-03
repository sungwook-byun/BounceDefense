using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShooterFireFeedback : MonoBehaviour
{
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Transform vfxSpawnPoint;
    [SerializeField] private GameObject vfxPrefab;
    private bool mirrorVfxSpawnPoint = true;
    private int vfxPoolCount = 8;
    private float vfxLifetime = 1f;
    private float shakeDistance = 0.06f;
    private float shakeDuration = 0.08f;

    private readonly Queue<GameObject> vfxPool = new();
    private readonly List<ActiveVfx> activeVfx = new();
    private readonly Dictionary<GameObject, ParticleSystem[]> particleCache = new();
    private Coroutine shakeRoutine;
    private Vector3 visualRootBaseLocalPosition;
    private bool hasBasePosition;

    private void Awake()
    {
        if (visualRoot == null)
        {
            visualRoot = transform;
        }

        CacheStartPosition(false);
        PrewarmVfx();
    }

    private void OnDisable()
    {
        StopRecoil();
        ReturnVfxAll();
    }

    private void Update()
    {
        UpdateVfxTime();
    }

    public void Play(Vector2 direction)
    {
        PlayRecoil(direction);
        PlayVfx(direction);
    }

    public void RefreshStartPosition()
    {
        CacheStartPosition(true);
    }

    private void PlayRecoil(Vector2 direction)
    {
        if (visualRoot == null || shakeDistance <= 0f || shakeDuration <= 0f)
        {
            return;
        }

        CacheStartPosition(false);

        if (shakeRoutine != null)
        {
            StopCoroutine(shakeRoutine);
            visualRoot.localPosition = visualRootBaseLocalPosition;
        }

        shakeRoutine = StartCoroutine(RecoilRoutine(direction));
    }

    private IEnumerator RecoilRoutine(Vector2 direction)
    {
        Vector3 recoilDirection = direction.sqrMagnitude > 0.0001f ? -(Vector3)direction.normalized : Vector3.down;
        Vector3 targetOffset = recoilDirection * shakeDistance;
        float halfDuration = Mathf.Max(0.01f, shakeDuration * 0.5f);

        float time = 0f;

        while (time < halfDuration)
        {
            time += Time.deltaTime;
            float ratio = Mathf.Clamp01(time / halfDuration);
            visualRoot.localPosition = visualRootBaseLocalPosition + Vector3.Lerp(Vector3.zero, targetOffset, ratio);
            yield return null;
        }

        time = 0f;

        while (time < halfDuration)
        {
            time += Time.deltaTime;
            float ratio = Mathf.Clamp01(time / halfDuration);
            visualRoot.localPosition = visualRootBaseLocalPosition + Vector3.Lerp(targetOffset, Vector3.zero, ratio);
            yield return null;
        }

        visualRoot.localPosition = visualRootBaseLocalPosition;
        shakeRoutine = null;
    }

    private void StopRecoil()
    {
        if (shakeRoutine != null)
        {
            StopCoroutine(shakeRoutine);
            shakeRoutine = null;
        }

        if (visualRoot != null && hasBasePosition)
        {
            visualRoot.localPosition = visualRootBaseLocalPosition;
        }
    }

    private void CacheStartPosition(bool force)
    {
        if (visualRoot == null || hasBasePosition && force == false)
        {
            return;
        }

        visualRootBaseLocalPosition = visualRoot.localPosition;
        hasBasePosition = true;
    }

    private void PlayVfx(Vector2 direction)
    {
        if (vfxPrefab == null)
        {
            return;
        }

        GameObject instance = GetVfx();

        if (instance == null)
        {
            return;
        }

        instance.transform.SetPositionAndRotation(GetVfxPosition(direction), GetVfxRotation(direction));
        instance.SetActive(true);
        RestartParticles(instance);
        activeVfx.Add(new ActiveVfx(instance, Mathf.Max(0.01f, vfxLifetime)));
    }

    private Vector3 GetVfxPosition(Vector2 direction)
    {
        Transform spawnPoint = vfxSpawnPoint != null ? vfxSpawnPoint : transform;

        if (mirrorVfxSpawnPoint == false || visualRoot == null || spawnPoint == null || spawnPoint.IsChildOf(visualRoot) == false)
        {
            return spawnPoint.position;
        }

        bool faceRight = direction.x > 0f;

        if (faceRight == false)
        {
            return spawnPoint.position;
        }

        Vector3 localPosition = visualRoot.InverseTransformPoint(spawnPoint.position);
        localPosition.x *= -1f;
        return visualRoot.TransformPoint(localPosition);
    }

    private Quaternion GetVfxRotation(Vector2 direction)
    {
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return Quaternion.identity;
        }

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        return Quaternion.Euler(0f, 0f, angle);
    }

    private void PrewarmVfx()
    {
        if (vfxPrefab == null)
        {
            return;
        }

        int count = Mathf.Max(0, vfxPoolCount);

        for (int i = 0; i < count; i++)
        {
            ReturnVfx(CreateVfx());
        }
    }

    private GameObject GetVfx()
    {
        while (vfxPool.Count > 0)
        {
            GameObject instance = vfxPool.Dequeue();

            if (instance != null)
            {
                return instance;
            }
        }

        return CreateVfx();
    }

    private GameObject CreateVfx()
    {
        if (vfxPrefab == null)
        {
            return null;
        }

        GameObject instance = Instantiate(vfxPrefab, transform);
        particleCache[instance] = instance.GetComponentsInChildren<ParticleSystem>(true);
        instance.SetActive(false);
        return instance;
    }

    private void ReturnVfx(GameObject instance)
    {
        if (instance == null)
        {
            return;
        }

        instance.SetActive(false);
        instance.transform.SetParent(transform, false);
        vfxPool.Enqueue(instance);
    }

    private void UpdateVfxTime()
    {
        for (int i = activeVfx.Count - 1; i >= 0; i--)
        {
            ActiveVfx vfx = activeVfx[i];
            vfx.TimeLeft -= Time.deltaTime;

            if (vfx.TimeLeft > 0f)
            {
                activeVfx[i] = vfx;
                continue;
            }

            ReturnVfx(vfx.Instance);
            activeVfx.RemoveAt(i);
        }
    }

    private void ReturnVfxAll()
    {
        for (int i = activeVfx.Count - 1; i >= 0; i--)
        {
            ReturnVfx(activeVfx[i].Instance);
        }

        activeVfx.Clear();
    }

    private void RestartParticles(GameObject instance)
    {
        if (instance == null || particleCache.TryGetValue(instance, out ParticleSystem[] particles) == false)
        {
            return;
        }

        for (int i = 0; i < particles.Length; i++)
        {
            particles[i].Clear(true);
            particles[i].Play(true);
        }
    }

    private void OnValidate()
    {
        vfxPoolCount = Mathf.Max(0, vfxPoolCount);
        vfxLifetime = Mathf.Max(0.01f, vfxLifetime);
        shakeDistance = Mathf.Max(0f, shakeDistance);
        shakeDuration = Mathf.Max(0f, shakeDuration);
    }

    private struct ActiveVfx
    {
        public readonly GameObject Instance;
        public float TimeLeft;

        public ActiveVfx(GameObject instance, float timeLeft)
        {
            Instance = instance;
            TimeLeft = timeLeft;
        }
    }
}


