// 记录运行时性能信息，跟踪场景切换与退出。
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class BattlePerformanceDiagnostics : MonoBehaviour
{
    static BattlePerformanceDiagnostics instance;
    ProfilerRecorder gcAllocatedRecorder;
    ProfilerRecorder totalMemoryRecorder;
    long frameCount;
    long totalGcBytes;
    long peakGcBytes;
    int sceneLoads;

    public static long PeakGcBytes => instance == null ? 0 : instance.peakGcBytes;
    public static int ObservedSceneLoads => instance == null ? 0 : instance.sceneLoads;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void EnsureCreated()
    {
        if ((!Application.isEditor && !Debug.isDebugBuild) || instance != null) return;
        GameObject root = new GameObject("BattlePerformanceDiagnostics");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<BattlePerformanceDiagnostics>();
    }

    void OnEnable()
    {
        gcAllocatedRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        totalMemoryRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    void Update()
    {
        if (!gcAllocatedRecorder.Valid) return;
        long value = gcAllocatedRecorder.LastValue;
        frameCount++;
        totalGcBytes += value;
        if (value > peakGcBytes) peakGcBytes = value;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        gcAllocatedRecorder.Dispose();
        totalMemoryRecorder.Dispose();
    }

    void OnApplicationQuit()
    {
        long memory = totalMemoryRecorder.Valid ? totalMemoryRecorder.LastValue : 0;
        long averageGc = frameCount == 0 ? 0 : totalGcBytes / frameCount;
        Debug.Log("[PerformanceSummary] scenes=" + sceneLoads +
            " averageGcBytes=" + averageGc +
            " peakGcBytes=" + peakGcBytes +
            " totalUsedMemory=" + memory +
            " addressableHandles=" + GameDataService.ActiveHandleCount +
            " pools=[" + FloatingCombatTextController.PoolStatistics + "; " +
            BuffStatusUIManager.PoolStatistics + "; " + BattleFeedbackController.PoolStatistics + "]");
    }

    void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        sceneLoads++;
        if (sceneLoads % 10 == 0)
        {
            Debug.Log("[PerformanceCheckpoint] sceneLoads=" + sceneLoads +
                " memory=" + (totalMemoryRecorder.Valid ? totalMemoryRecorder.LastValue : 0) +
                " addressableHandles=" + GameDataService.ActiveHandleCount);
        }
    }
}
