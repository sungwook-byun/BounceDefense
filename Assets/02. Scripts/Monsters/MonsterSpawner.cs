using System.Collections.Generic;
using System.Collections;
using UnityEngine;

public class MonsterSpawner : MonoBehaviour
{
    [SerializeField] private StageWaves waveTable;
    [SerializeField] private PlayerLevel playerLevel;
    [SerializeField] private ClickSkillButton clickSkillButton;
    [SerializeField] private CloneSkill cloneSkill;
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private PlayerHp playerHealth;
    [SerializeField] private ResultHpBar victoryHealthBar;
    [SerializeField] private BallLauncher ballLauncher;
    [SerializeField] private WaveProgressBar waveProgressBar;
    private bool pauseOnVictory = true;
    private int progressTotalWaveCount = 20;
    private int gridWidth = 9;
    private int gridHeight = 7;
    private int maxSpawnBaseY = 5;
    [SerializeField] private Vector2 gridStartPosition = new Vector2(-2.98f, 0.38f);
    private Vector2 gridStep = new Vector2(0.75f, 0.75f);
    private float horizontalMultiCellPivotRatio = 0.5f;
    private float verticalMultiCellPivotRatio = 0.5f;
    private List<int> specialWaveNumbers = new() { 1, 5, 10, 15, 20 };
    private List<int> clearWaitWaveNumbers = new() { 4, 9, 14, 19 };
    [SerializeField] private List<MonsterData> randomMonsterPool = new();
    private int normalWaveSpawnCount = 5;
    private int normalWaveMaxLargeCount = 2;
    private int normalWaveLayoutRetryCount = 30;
    private int specialWaveMinSpawnCount = 14;
    private int specialWaveMaxSpawnCount = 22;
    private int maxBacktrackingSteps = 2000;
    private float waveInterval = 9f;
    private float monsterMoveSpeed = 0.16f;
    [SerializeField] private SpawnShadow shadow1x1Prefab;
    [SerializeField] private SpawnShadow shadow2x1Prefab;
    [SerializeField] private SpawnShadow shadow1x2Prefab;
    private int shadowPoolSize = 8;
    private float shadowPreviewDuration = 0.8f;
    private Vector2 shadowSpawnOffset;
    private Vector2 monsterSpawnOffset;
    private Vector2 attachedShadowOffset = new Vector2(0f, -0.05f);
    private float spawnDropHeight = 1.2f;
    private float spawnDropDuration = 0.25f;
    private int lastMatchLevel;

    private readonly Dictionary<MonsterData, Queue<MonsterController>> pools = new();
    private readonly Dictionary<SpawnShadow, Queue<SpawnShadow>> shadowPools = new();
    private readonly Dictionary<MonsterController, SpawnShadow> activeShadows = new();
    private readonly List<MonsterController> activeMonsters = new();
    private readonly List<MonsterPlacement> pendingPlacements = new();
    private readonly List<MonsterData> spawnBuffer = new();
    private readonly List<MonsterPlacement> placementBuffer = new();
    private readonly List<MonsterController> rowDamageTargets = new();
    private readonly List<MonsterData> generalSmallMonsterPool = new();
    private readonly List<MonsterData> generalLargeMonsterPool = new();
    private readonly List<List<MonsterController>> lastMatchTargetBuffers = new();
    private readonly List<List<Vector2Int>> backtrackingCandidateBuffers = new();
    private int[] blockedColumnCounts;
    private MonsterGrid grid;
    private int currentWaveIndex;
    private Coroutine waveRoutine;
    private Coroutine victoryRoutine;
    private int lastMatchDepth;
    private bool suppressLastMatchExplosion;
    private bool stageStarted;
    private bool victoryShown;
    private WaitForSeconds waveIntervalWait;
    private WaitForSeconds spawnWarningWait;
    private float cachedWaveInterval = -1f;
    private float cachedShadowPreviewDuration = -1f;
    private static readonly WaitForSeconds VictoryDelay = new(1f);

    private void Awake()
    {
        grid = new MonsterGrid(gridWidth, gridHeight);
        blockedColumnCounts = new int[gridWidth];
        RebuildNormalPools();
        PrewarmPools();
        PrewarmShadowPools();

        if (waveProgressBar != null)
        {
            waveProgressBar.SetProgress(0, GetTotalWaveCount());
        }
    }

    public void StartStage()
    {
        if (stageStarted)
        {
            return;
        }

        stageStarted = true;

        if (ballLauncher != null)
        {
            ballLauncher.SetLaunchLocked(true);
        }

        waveRoutine = StartCoroutine(SpawnWaveLoop());
    }

    private void OnValidate()
    {
        gridWidth = Mathf.Max(1, gridWidth);
        gridHeight = Mathf.Max(1, gridHeight);
        maxSpawnBaseY = Mathf.Clamp(maxSpawnBaseY, 0, gridHeight - 1);
        gridStep.x = Mathf.Max(0.001f, gridStep.x);
        gridStep.y = Mathf.Max(0.001f, gridStep.y);
        horizontalMultiCellPivotRatio = Mathf.Clamp01(horizontalMultiCellPivotRatio);
        verticalMultiCellPivotRatio = Mathf.Clamp01(verticalMultiCellPivotRatio);
        normalWaveSpawnCount = Mathf.Max(1, normalWaveSpawnCount);
        normalWaveMaxLargeCount = Mathf.Max(0, normalWaveMaxLargeCount);
        normalWaveLayoutRetryCount = Mathf.Max(1, normalWaveLayoutRetryCount);
        specialWaveMinSpawnCount = Mathf.Max(1, specialWaveMinSpawnCount);
        specialWaveMaxSpawnCount = Mathf.Max(specialWaveMinSpawnCount, specialWaveMaxSpawnCount);
        maxBacktrackingSteps = Mathf.Max(1, maxBacktrackingSteps);
        progressTotalWaveCount = Mathf.Max(1, progressTotalWaveCount);
        waveInterval = Mathf.Max(0.1f, waveInterval);
        monsterMoveSpeed = Mathf.Max(0f, monsterMoveSpeed);
        shadowPoolSize = Mathf.Max(0, shadowPoolSize);
        shadowPreviewDuration = Mathf.Max(0f, shadowPreviewDuration);
        spawnDropHeight = Mathf.Max(0f, spawnDropHeight);
        spawnDropDuration = Mathf.Max(0.01f, spawnDropDuration);
        RebuildNormalPools();
    }

    private void OnDisable()
    {
        if (waveRoutine != null)
        {
            StopCoroutine(waveRoutine);
            waveRoutine = null;
        }
    }

    // 현재 웨이브 종류에 맞춰 몬스터 배치 후보를 만들고 실제 스폰을 시작하는 함수
    private bool SpawnNextWave()
    {
        RefreshGrid();
        int waveNumber = currentWaveIndex + 1;
        bool useFullGridRandom = IsSpecialWave(waveNumber);

        if (useFullGridRandom)
        {
            BuildSpecialList(waveNumber);

            if (TryBuildLayout(spawnBuffer, placementBuffer, true) == false)
            {
                Debug.LogWarning($"Wave {currentWaveIndex + 1} monster placement failed.", this);
                return false;
            }
        }
        else if (TryBuildNormalLayout(placementBuffer) == false)
        {
            Debug.LogWarning($"Wave {currentWaveIndex + 1} monster placement failed.", this);
            return false;
        }

        SpawnPlacedMonsters(placementBuffer);
        currentWaveIndex++;
        return true;
    }

    public void ReturnMonster(MonsterController monster)
    {
        ReturnMonster(monster, false);
    }

    // 몬스터 사망이나 공격 종료 시 풀로 돌리고 보상과 승리 조건을 처리하는 함수
    public void ReturnMonster(MonsterController monster, bool giveExp)
    {
        if (monster == null || monster.Data == null)
        {
            return;
        }

        Vector2Int deadPosition = monster.GridPosition;
        Vector2Int deadSize = monster.GridSize;

        if (giveExp && playerLevel != null)
        {
            playerLevel.AddExp(monster.Data.ExpReward);
        }

        if (giveExp && clickSkillButton != null && IsClickSkillGaugeEnabled())
        {
            clickSkillButton.AddKill();
        }

        if (giveExp && suppressLastMatchExplosion == false)
        {
            ExplodeMatch(monster, deadPosition, deadSize);
        }

        RemoveColumnBlock(monster);
        grid.Release(monster.GridPosition, monster.GridSize);
        activeMonsters.Remove(monster);
        ReleaseShadowOf(monster);
        monster.Despawn();

        if (pools.TryGetValue(monster.Data, out Queue<MonsterController> pool))
        {
            pool.Enqueue(monster);
        }

        TryShowVictory();
    }

    public void SetLastMatchLevel(int level)
    {
        lastMatchLevel = Mathf.Clamp(level, 0, 3);
    }

    private bool IsClickSkillGaugeEnabled()
    {
        return cloneSkill == null || cloneSkill.IsActive == false;
    }

    // 레이저 볼이 맞은 몬스터와 같은 행에 있는 적들에게 추가 피해를 주는 함수
    public void DamageRow(MonsterController source, int damage)
    {
        if (source == null || damage <= 0)
        {
            return;
        }

        int row = source.GridPosition.y;
        rowDamageTargets.Clear();

        for (int i = activeMonsters.Count - 1; i >= 0; i--)
        {
            MonsterController target = activeMonsters[i];

            if (target == null || target == source || target.IsAlive == false)
            {
                continue;
            }

            if (IsSameRow(target, row))
            {
                rowDamageTargets.Add(target);
            }
        }

        for (int i = 0; i < rowDamageTargets.Count; i++)
        {
            MonsterController target = rowDamageTargets[i];

            if (target != null && target.IsAlive)
            {
                target.TakeDamage(damage);
            }
        }

        rowDamageTargets.Clear();
    }

    public bool CanMonsterMove(MonsterController monster)
    {
        if (monster == null || monster.IsColumnBlocking)
        {
            return false;
        }

        EnsureColumnCounts();
        Vector2Int position = monster.GridPosition;
        Vector2Int size = monster.GridSize;

        for (int x = position.x; x < position.x + size.x; x++)
        {
            if (x >= 0 && x < blockedColumnCounts.Length && blockedColumnCounts[x] > 0)
            {
                return false;
            }
        }

        return true;
    }

    // 데드존에서 공격 중인 몬스터가 있는 열의 뒤쪽 몬스터 이동을 막는 함수
    public void AddColumnBlock(MonsterController monster)
    {
        if (monster == null || monster.IsColumnBlocking)
        {
            return;
        }

        EnsureColumnCounts();
        Vector2Int position = monster.GridPosition;
        Vector2Int size = monster.GridSize;

        for (int x = position.x; x < position.x + size.x; x++)
        {
            if (x >= 0 && x < blockedColumnCounts.Length)
            {
                blockedColumnCounts[x]++;
            }
        }

        monster.BlockColumn(true);
    }

    // 열 막힘 상태가 끝난 몬스터를 기준으로 해당 열의 이동 제한을 해제하는 함수
    public void RemoveColumnBlock(MonsterController monster)
    {
        if (monster == null || monster.IsColumnBlocking == false)
        {
            return;
        }

        EnsureColumnCounts();
        Vector2Int position = monster.GridPosition;
        Vector2Int size = monster.GridSize;

        for (int x = position.x; x < position.x + size.x; x++)
        {
            if (x >= 0 && x < blockedColumnCounts.Length)
            {
                blockedColumnCounts[x] = Mathf.Max(0, blockedColumnCounts[x] - 1);
            }
        }

        monster.BlockColumn(false);
    }

    // 스폰에 사용할 몬스터 프리팹을 미리 만들어 런타임 생성 부담을 줄이는 함수
    private void PrewarmPools()
    {
        HashSet<MonsterData> uniqueMonsters = new();

        if (waveTable != null)
        {
            for (int i = 0; i < waveTable.WaveCount; i++)
            {
                WaveConfig wave = waveTable.GetWaveByIndex(i);

                if (wave == null)
                {
                    continue;
                }

                foreach (MonsterSpawnCount spawnCount in wave.Monsters)
                {
                    if (spawnCount.MonsterData != null)
                    {
                        uniqueMonsters.Add(spawnCount.MonsterData);
                    }
                }
            }
        }

        for (int i = 0; i < randomMonsterPool.Count; i++)
        {
            if (randomMonsterPool[i] != null)
            {
                uniqueMonsters.Add(randomMonsterPool[i]);
            }
        }

        foreach (MonsterData data in uniqueMonsters)
        {
            EnsurePool(data, data.PrewarmCount);
        }
    }

    private void PrewarmShadowPools()
    {
        EnsureShadowPool(shadow1x1Prefab, shadowPoolSize);
        EnsureShadowPool(shadow2x1Prefab, shadowPoolSize);
        EnsureShadowPool(shadow1x2Prefab, shadowPoolSize);
    }

    // 몬스터 데이터를 기준으로 필요한 수만큼 풀을 채우는 함수
    private void EnsurePool(MonsterData data, int count)
    {
        if (data == null || data.Prefab == null)
        {
            return;
        }

        if (pools.ContainsKey(data) == false)
        {
            pools.Add(data, new Queue<MonsterController>());
        }

        Queue<MonsterController> pool = pools[data];

        while (pool.Count < count)
        {
            MonsterController monster = Instantiate(data.Prefab, GetPoolRoot());
            monster.name = $"{data.Prefab.name}_{pool.Count + 1:00}";
            monster.Despawn();
            pool.Enqueue(monster);
        }
    }

    private MonsterController GetMonster(MonsterData data)
    {
        EnsurePool(data, 1);

        if (pools.TryGetValue(data, out Queue<MonsterController> pool) && pool.Count > 0)
        {
            return pool.Dequeue();
        }

        return null;
    }

    private void EnsureShadowPool(SpawnShadow prefab, int count)
    {
        if (prefab == null)
        {
            return;
        }

        if (shadowPools.ContainsKey(prefab) == false)
        {
            shadowPools.Add(prefab, new Queue<SpawnShadow>());
        }

        Queue<SpawnShadow> pool = shadowPools[prefab];

        while (pool.Count < count)
        {
            SpawnShadow shadow = Instantiate(prefab, GetShadowPoolRoot());
            shadow.Hide();
            pool.Enqueue(shadow);
        }
    }

    private SpawnShadow GetShadow(Vector2Int size)
    {
        SpawnShadow prefab = GetShadowPrefab(size);

        if (prefab == null)
        {
            return null;
        }

        EnsureShadowPool(prefab, 1);

        if (shadowPools.TryGetValue(prefab, out Queue<SpawnShadow> pool) && pool.Count > 0)
        {
            return pool.Dequeue();
        }

        return null;
    }

    private void ReleaseShadow(SpawnShadow shadow, Vector2Int size)
    {
        if (shadow == null)
        {
            return;
        }

        SpawnShadow prefab = GetShadowPrefab(size);
        shadow.transform.SetParent(GetShadowPoolRoot(), true);
        shadow.Hide();

        if (prefab == null)
        {
            return;
        }

        EnsureShadowPool(prefab, 0);
        shadowPools[prefab].Enqueue(shadow);
    }

    // 현재 살아있는 몬스터와 스폰 대기 몬스터를 기준으로 그리드 점유 상태를 다시 만드는 함수
    private void RefreshGrid()
    {
        grid.Clear();

        for (int i = 0; i < pendingPlacements.Count; i++)
        {
            MonsterPlacement placement = pendingPlacements[i];

            if (grid.CanOccupy(placement.GridPosition, placement.Data.GridSize))
            {
                grid.Occupy(placement.GridPosition, placement.Data.GridSize);
            }
        }

        for (int i = activeMonsters.Count - 1; i >= 0; i--)
        {
            MonsterController monster = activeMonsters[i];

            if (monster == null || monster.IsAlive == false)
            {
                activeMonsters.RemoveAt(i);
                continue;
            }

            if (TryWorldToCell(monster, out Vector2Int currentPosition) == false)
            {
                continue;
            }

            monster.SetGridPosition(currentPosition);

            if (grid.CanOccupy(currentPosition, monster.GridSize))
            {
                grid.Occupy(currentPosition, monster.GridSize);
            }
        }
    }

    // 라운드 규칙에 따라 첫 스폰과 다음 스폰 시점을 계속 관리하는 함수
    private IEnumerator SpawnWaveLoop()
    {
        if (SpawnNextWave())
        {
            yield return UnlockAfterFirstWave();
        }
        else if (ballLauncher != null)
        {
            ballLauncher.SetLaunchLocked(false);
        }

        while (currentWaveIndex < GetTotalWaveCount())
        {
            if (currentWaveIndex <= 0)
            {
                yield return null;
            }
            else if (IsClearWaitWave(currentWaveIndex))
            {
                yield return WaitUntilNoMonsters();
            }
            else
            {
                yield return WaitUntilRowStepPassed();
            }

            yield return WaitUntilWaveCanSpawn();
        }

        waveRoutine = null;
    }

    // 첫 웨이브 몬스터 낙하가 끝난 뒤 공 발사를 허용하는 함수
    private IEnumerator UnlockAfterFirstWave()
    {
        while (pendingPlacements.Count > 0)
        {
            yield return null;
        }

        if (ballLauncher != null)
        {
            ballLauncher.SetLaunchLocked(false);
        }
    }

    // 배치가 실패하면 다음 한 칸 이동 시점까지 기다렸다가 다시 스폰을 시도하는 함수
    private IEnumerator WaitUntilWaveCanSpawn()
    {
        while (currentWaveIndex < GetTotalWaveCount() && SpawnNextWave() == false)
        {
            yield return WaitUntilRowStepPassed();
        }
    }

    // 몬스터가 한 칸 거리만큼 내려올 때까지 기다리는 함수
    private IEnumerator WaitUntilRowStepPassed()
    {
        if (monsterMoveSpeed <= 0f)
        {
            yield return GetWaveIntervalWait();
            yield break;
        }

        float elapsed = 0f;
        float rowDistance = gridStep.y;

        while (elapsed * monsterMoveSpeed < rowDistance)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    // 클리어 필수 라운드에서 모든 몬스터가 사라질 때까지 기다리는 함수
    private IEnumerator WaitUntilNoMonsters()
    {
        while (HasActiveMonster())
        {
            yield return null;
        }
    }

    private bool HasActiveMonster()
    {
        if (pendingPlacements.Count > 0)
        {
            return true;
        }

        for (int i = activeMonsters.Count - 1; i >= 0; i--)
        {
            MonsterController monster = activeMonsters[i];

            if (monster == null || monster.IsAlive == false)
            {
                activeMonsters.RemoveAt(i);
                continue;
            }

            return true;
        }

        return false;
    }

    // 모든 웨이브가 끝나고 남은 몬스터가 없으면 승리 연출을 시작하는 함수
    private void TryShowVictory()
    {
        if (victoryShown || victoryRoutine != null)
        {
            return;
        }

        if (currentWaveIndex < GetTotalWaveCount())
        {
            return;
        }

        if (HasActiveMonster())
        {
            return;
        }

        victoryRoutine = StartCoroutine(ShowVictoryAfterDelay());
    }

    // 승리 패널과 남은 체력 표시를 준비하고 게임을 멈추는 함수
    private IEnumerator ShowVictoryAfterDelay()
    {
        yield return VictoryDelay;

        if (victoryHealthBar != null && playerHealth != null)
        {
            victoryHealthBar.SetHealth(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        }

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
        }

        if (ballLauncher != null)
        {
            ballLauncher.StopAllBallsAndLock();
        }

        if (pauseOnVictory)
        {
            Time.timeScale = 0f;
        }

        victoryShown = true;
        victoryRoutine = null;
    }

    private void BuildSpecialList(int waveNumber)
    {
        WaveConfig wave = waveTable != null ? waveTable.GetWaveByNumber(waveNumber) : null;

        if (wave != null)
        {
            BuildWaveList(wave);
            return;
        }

        BuildRandomList(Random.Range(specialWaveMinSpawnCount, specialWaveMaxSpawnCount + 1));
    }

    // 웨이브 데이터에 설정된 몬스터 수량을 실제 배치 목록으로 펼치는 함수
    private void BuildWaveList(WaveConfig wave)
    {
        spawnBuffer.Clear();

        foreach (MonsterSpawnCount spawnCount in wave.Monsters)
        {
            if (spawnCount.MonsterData == null || spawnCount.Count <= 0)
            {
                continue;
            }

            for (int i = 0; i < spawnCount.Count; i++)
            {
                spawnBuffer.Add(spawnCount.MonsterData);
            }
        }

        spawnBuffer.Sort(CompareAreaDesc);
    }

    private void BuildRandomList(int count)
    {
        spawnBuffer.Clear();

        for (int i = 0; i < count; i++)
        {
            MonsterData data = GetRandomMonsterData();

            if (data != null)
            {
                spawnBuffer.Add(data);
            }
        }

        spawnBuffer.Sort(CompareAreaDesc);
    }

    // 일반 라운드에서 대형 몬스터 수를 먼저 정하고 남은 칸은 소형 몬스터로 채우는 함수
    private bool TryBuildNormalLayout(List<MonsterPlacement> placements)
    {
        placements.Clear();
        int targetCount = normalWaveSpawnCount;
        int maxLargeCount = Mathf.Min(normalWaveMaxLargeCount, targetCount);
        int largeCount = Random.Range(0, maxLargeCount + 1);

        for (int attempt = 0; attempt < normalWaveLayoutRetryCount; attempt++)
        {
            if (BuildNormalList(largeCount, targetCount) == false)
            {
                return false;
            }

            if (TryBuildLayout(spawnBuffer, placements, false))
            {
                return true;
            }
        }

        return false;
    }

    private bool BuildNormalList(int largeCount, int targetCount)
    {
        spawnBuffer.Clear();

        for (int i = 0; i < largeCount; i++)
        {
            if (AddRandomNormalMonster(true) == false)
            {
                return false;
            }
        }

        while (spawnBuffer.Count < targetCount)
        {
            if (AddRandomNormalMonster(false) == false)
            {
                return false;
            }
        }

        spawnBuffer.Sort(CompareAreaDesc);
        return true;
    }

    private bool AddRandomNormalMonster(bool largeOnly)
    {
        List<MonsterData> sourcePool = largeOnly ? generalLargeMonsterPool : generalSmallMonsterPool;

        if (sourcePool.Count <= 0)
        {
            return false;
        }

        spawnBuffer.Add(sourcePool[Random.Range(0, sourcePool.Count)]);
        return true;
    }

    // 일반 라운드 랜덤 선택을 빠르게 하기 위해 소형 몬스터와 대형 몬스터 목록을 나누는 함수
    private void RebuildNormalPools()
    {
        generalSmallMonsterPool.Clear();
        generalLargeMonsterPool.Clear();

        for (int i = 0; i < randomMonsterPool.Count; i++)
        {
            MonsterData data = randomMonsterPool[i];

            if (data == null)
            {
                continue;
            }

            if (IsLargeMonster(data))
            {
                generalLargeMonsterPool.Add(data);
                continue;
            }

            generalSmallMonsterPool.Add(data);
        }
    }

    private bool IsLargeMonster(MonsterData data)
    {
        return data != null && (data.GridSize.x > 1 || data.GridSize.y > 1);
    }

    private MonsterData GetRandomMonsterData()
    {
        if (randomMonsterPool.Count <= 0)
        {
            return null;
        }

        return randomMonsterPool[Random.Range(0, randomMonsterPool.Count)];
    }

    // 백트래킹 배치 알고리즘을 시작하고 성공한 좌표 목록을 만드는 함수
    private bool TryBuildLayout(List<MonsterData> spawnList, List<MonsterPlacement> placements, bool useFullGridRandom)
    {
        placements.Clear();
        MonsterGrid tempGrid = new MonsterGrid(grid);
        int remainingSteps = maxBacktrackingSteps;

        if (TryPlaceByBacktracking(spawnList, 0, tempGrid, placements, useFullGridRandom, ref remainingSteps))
        {
            return true;
        }

        placements.Clear();
        return false;
    }

    // 후보 좌표를 하나씩 점유해 보고 실패하면 되돌리면서 모든 몬스터 배치를 찾는 함수
    private bool TryPlaceByBacktracking(List<MonsterData> spawnList, int index, MonsterGrid targetGrid, List<MonsterPlacement> placements, bool useFullGridRandom, ref int remainingSteps)
    {
        if (index >= spawnList.Count)
        {
            return true;
        }

        if (remainingSteps <= 0)
        {
            return false;
        }

        remainingSteps--;
        MonsterData data = spawnList[index];
        List<Vector2Int> candidates = GetBacktrackingCandidateBuffer(index);
        BuildCandidates(targetGrid, data.GridSize, useFullGridRandom, candidates);
        ShuffleCells(candidates);

        for (int i = 0; i < candidates.Count; i++)
        {
            Vector2Int candidate = candidates[i];

            if (targetGrid.CanOccupy(candidate, data.GridSize) == false)
            {
                continue;
            }

            targetGrid.Occupy(candidate, data.GridSize);
            placements.Add(new MonsterPlacement(data, candidate));

            if (TryPlaceByBacktracking(spawnList, index + 1, targetGrid, placements, useFullGridRandom, ref remainingSteps))
            {
                return true;
            }

            placements.RemoveAt(placements.Count - 1);
            targetGrid.Release(candidate, data.GridSize);
        }

        return false;
    }

    // 몬스터 크기와 라운드 종류에 맞춰 점유 가능한 후보 좌표를 만드는 함수
    private void BuildCandidates(MonsterGrid targetGrid, Vector2Int size, bool useFullGridRandom, List<Vector2Int> candidates)
    {
        candidates.Clear();

        for (int x = 0; x <= targetGrid.Width - size.x; x++)
        {
            if (useFullGridRandom)
            {
                int maxY = GetMaxSpawnY(targetGrid, size);

                for (int y = 0; y <= maxY; y++)
                {
                    AddCellIfFree(targetGrid, candidates, new Vector2Int(x, y), size);
                }

                continue;
            }

            int topSpawnY = GetMaxSpawnY(targetGrid, size);
            AddCellIfFree(targetGrid, candidates, new Vector2Int(x, topSpawnY), size);
        }
    }

    private List<Vector2Int> GetBacktrackingCandidateBuffer(int depth)
    {
        while (backtrackingCandidateBuffers.Count <= depth)
        {
            backtrackingCandidateBuffers.Add(new List<Vector2Int>());
        }

        return backtrackingCandidateBuffers[depth];
    }

    // 후보 좌표 순서를 섞어 매판 다른 배치가 나오게 하는 함수
    private void ShuffleCells(List<Vector2Int> candidates)
    {
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            (candidates[i], candidates[randomIndex]) = (candidates[randomIndex], candidates[i]);
        }
    }

    private void AddCellIfFree(MonsterGrid targetGrid, List<Vector2Int> candidates, Vector2Int candidate, Vector2Int size)
    {
        if (targetGrid.CanOccupy(candidate, size))
        {
            candidates.Add(candidate);
        }
    }

    private int GetMaxSpawnY(MonsterGrid targetGrid, Vector2Int size)
    {
        int maxOccupiedY = maxSpawnBaseY - (size.y - 1);
        return Mathf.Min(targetGrid.Height - size.y, maxOccupiedY);
    }

    // 확정된 배치 목록을 실제 몬스터 스폰 코루틴으로 넘기는 함수
    private void SpawnPlacedMonsters(List<MonsterPlacement> placements)
    {
        for (int i = 0; i < placements.Count; i++)
        {
            MonsterPlacement placement = placements[i];
            grid.Occupy(placement.GridPosition, placement.Data.GridSize);
            pendingPlacements.Add(placement);
            StartCoroutine(SpawnMonsterRoutine(placement));
        }
    }

    // 그림자 예고 후 몬스터를 위에서 떨어뜨리고 활성 몬스터 목록에 등록하는 함수
    private IEnumerator SpawnMonsterRoutine(MonsterPlacement placement)
    {
        Vector3 gridPosition = CellToWorld(placement.GridPosition, placement.Data.GridSize);
        Vector3 targetPosition = gridPosition + (Vector3)monsterSpawnOffset;
        SpawnShadow shadow = GetShadow(placement.Data.GridSize);

        if (shadow != null)
        {
            shadow.Show(gridPosition + (Vector3)shadowSpawnOffset);
        }

        if (shadowPreviewDuration > 0f)
        {
            yield return GetShadowWait();
        }

        MonsterController monster = GetMonster(placement.Data);

        if (monster == null)
        {
            pendingPlacements.Remove(placement);
            grid.Release(placement.GridPosition, placement.Data.GridSize);
            ReleaseShadow(shadow, placement.Data.GridSize);
            UpdateWaveAfterSpawn();
            yield break;
        }

        Vector3 startPosition = targetPosition + Vector3.up * spawnDropHeight;
        monster.Init(placement.Data, this, placement.GridPosition, startPosition);
        monster.StartFall(startPosition);

        float elapsed = 0f;

        while (elapsed < spawnDropDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / spawnDropDuration);
            monster.transform.position = Vector3.Lerp(startPosition, targetPosition, progress);
            yield return null;
        }

        monster.EndFall(targetPosition, monsterMoveSpeed);

        if (ballLauncher != null)
        {
            ballLauncher.ResolveSpawnOverlap(monster.HitColliders);
        }

        AttachShadow(monster, shadow);
        activeMonsters.Add(monster);
        pendingPlacements.Remove(placement);
        UpdateWaveAfterSpawn();
    }

    private void UpdateWaveAfterSpawn()
    {
        if (pendingPlacements.Count <= 0)
        {
            UpdateWaveProgress();
        }
    }

    private void AttachShadow(MonsterController monster, SpawnShadow shadow)
    {
        if (monster == null || shadow == null)
        {
            return;
        }

        shadow.AttachTo(monster.transform, attachedShadowOffset);
        activeShadows[monster] = shadow;
    }

    private void ReleaseShadowOf(MonsterController monster)
    {
        if (monster == null || activeShadows.TryGetValue(monster, out SpawnShadow shadow) == false)
        {
            return;
        }

        activeShadows.Remove(monster);
        ReleaseShadow(shadow, monster.GridSize);
    }

    // 그리드 좌표와 몬스터 크기를 실제 월드 좌표로 바꾸는 함수
    private Vector3 CellToWorld(Vector2Int gridPosition, Vector2Int size)
    {
        float offsetX = (size.x - 1) * gridStep.x * horizontalMultiCellPivotRatio;
        float offsetY = (size.y - 1) * gridStep.y * verticalMultiCellPivotRatio;
        float x = gridStartPosition.x + gridPosition.x * gridStep.x + offsetX;
        float y = gridStartPosition.y + gridPosition.y * gridStep.y + offsetY;
        return new Vector3(x, y, 0f);
    }

    private bool TryWorldToCell(MonsterController monster, out Vector2Int gridPosition)
    {
        Vector2Int size = monster.GridSize;
        Vector3 worldPosition = monster.transform.position - (Vector3)monsterSpawnOffset;
        float offsetX = (size.x - 1) * gridStep.x * horizontalMultiCellPivotRatio;
        float offsetY = (size.y - 1) * gridStep.y * verticalMultiCellPivotRatio;
        int x = Mathf.RoundToInt((worldPosition.x - gridStartPosition.x - offsetX) / gridStep.x);
        int y = Mathf.RoundToInt((worldPosition.y - gridStartPosition.y - offsetY) / gridStep.y);
        gridPosition = new Vector2Int(x, y);

        if (x < 0 || x + size.x > gridWidth)
        {
            return false;
        }

        if (y < 0 || y + size.y > gridHeight)
        {
            return false;
        }

        return true;
    }

    private static int CompareAreaDesc(MonsterData a, MonsterData b)
    {
        return GetArea(b).CompareTo(GetArea(a));
    }

    private static int GetArea(MonsterData data)
    {
        return data.GridSize.x * data.GridSize.y;
    }

    // 마지막 성냥 효과로 죽은 몬스터 주변 테두리 칸의 적에게 피해를 주는 함수
    private void ExplodeMatch(MonsterController source, Vector2Int deadPosition, Vector2Int deadSize)
    {
        int damage = BallSkillStats.GetLastMatchDamage(lastMatchLevel);

        if (damage <= 0)
        {
            return;
        }

        List<MonsterController> targets = GetLastMatchTargetBuffer();

        for (int i = activeMonsters.Count - 1; i >= 0; i--)
        {
            MonsterController target = activeMonsters[i];

            if (target == null || target == source || target.IsAlive == false)
            {
                continue;
            }

            if (IsNearEdge(deadPosition, deadSize, target.GridPosition, target.GridSize))
            {
                targets.Add(target);
            }
        }

        for (int i = 0; i < targets.Count; i++)
        {
            MonsterController target = targets[i];

            if (target != null && target.IsAlive)
            {
                bool previousSuppressState = suppressLastMatchExplosion;

                try
                {
                    suppressLastMatchExplosion = true;
                    target.TakeDamage(damage);
                }
                finally
                {
                    suppressLastMatchExplosion = previousSuppressState;
                }
            }
        }

        targets.Clear();
        lastMatchDepth--;
    }

    private List<MonsterController> GetLastMatchTargetBuffer()
    {
        while (lastMatchTargetBuffers.Count <= lastMatchDepth)
        {
            lastMatchTargetBuffers.Add(new List<MonsterController>());
        }

        List<MonsterController> buffer = lastMatchTargetBuffers[lastMatchDepth];
        buffer.Clear();
        lastMatchDepth++;
        return buffer;
    }

    private bool IsSameRow(MonsterController monster, int row)
    {
        Vector2Int position = monster.GridPosition;
        Vector2Int size = monster.GridSize;
        return row >= position.y && row < position.y + size.y;
    }

    private bool IsNearEdge(Vector2Int sourcePosition, Vector2Int sourceSize, Vector2Int targetPosition, Vector2Int targetSize)
    {
        int sourceMinX = sourcePosition.x - 1;
        int sourceMaxX = sourcePosition.x + sourceSize.x;
        int sourceMinY = sourcePosition.y - 1;
        int sourceMaxY = sourcePosition.y + sourceSize.y;

        int targetMinX = targetPosition.x;
        int targetMaxX = targetPosition.x + targetSize.x - 1;
        int targetMinY = targetPosition.y;
        int targetMaxY = targetPosition.y + targetSize.y - 1;

        bool overlapX = targetMinX <= sourceMaxX && targetMaxX >= sourceMinX;
        bool overlapY = targetMinY <= sourceMaxY && targetMaxY >= sourceMinY;
        bool insideOriginal = targetMinX <= sourcePosition.x + sourceSize.x - 1
            && targetMaxX >= sourcePosition.x
            && targetMinY <= sourcePosition.y + sourceSize.y - 1
            && targetMaxY >= sourcePosition.y;

        return overlapX && overlapY && insideOriginal == false;
    }

    private void UpdateWaveProgress()
    {
        if (waveProgressBar != null)
        {
            waveProgressBar.SetProgress(currentWaveIndex, GetTotalWaveCount());
        }
    }

    private int GetTotalWaveCount()
    {
        return Mathf.Max(1, progressTotalWaveCount);
    }

    private Transform GetPoolRoot()
    {
        return transform;
    }

    private Transform GetShadowPoolRoot()
    {
        return GetPoolRoot();
    }

    private WaitForSeconds GetWaveIntervalWait()
    {
        if (waveIntervalWait == null || Mathf.Approximately(cachedWaveInterval, waveInterval) == false)
        {
            cachedWaveInterval = waveInterval;
            waveIntervalWait = new WaitForSeconds(waveInterval);
        }

        return waveIntervalWait;
    }

    private WaitForSeconds GetShadowWait()
    {
        if (spawnWarningWait == null || Mathf.Approximately(cachedShadowPreviewDuration, shadowPreviewDuration) == false)
        {
            cachedShadowPreviewDuration = shadowPreviewDuration;
            spawnWarningWait = new WaitForSeconds(shadowPreviewDuration);
        }

        return spawnWarningWait;
    }

    private SpawnShadow GetShadowPrefab(Vector2Int size)
    {
        if (size.x > 1 && size.y == 1)
        {
            return shadow2x1Prefab;
        }

        if (size.x == 1 && size.y > 1)
        {
            return shadow1x2Prefab;
        }

        return shadow1x1Prefab;
    }

    private bool IsFullGridWave(int waveNumber)
    {
        for (int i = 0; i < specialWaveNumbers.Count; i++)
        {
            if (specialWaveNumbers[i] == waveNumber)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsSpecialWave(int waveNumber)
    {
        if (waveTable != null && waveTable.HasWaveNumber(waveNumber))
        {
            return true;
        }

        return IsFullGridWave(waveNumber);
    }

    private bool IsClearWaitWave(int waveNumber)
    {
        for (int i = 0; i < clearWaitWaveNumbers.Count; i++)
        {
            if (clearWaitWaveNumbers[i] == waveNumber)
            {
                return true;
            }
        }

        return false;
    }

    private void EnsureColumnCounts()
    {
        if (blockedColumnCounts == null || blockedColumnCounts.Length != gridWidth)
        {
            blockedColumnCounts = new int[gridWidth];
        }
    }
}

public readonly struct MonsterPlacement
{
    public readonly MonsterData Data;
    public readonly Vector2Int GridPosition;

    public MonsterPlacement(MonsterData data, Vector2Int gridPosition)
    {
        Data = data;
        GridPosition = gridPosition;
    }
}








