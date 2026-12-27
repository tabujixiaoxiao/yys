// 记录运行时性能信息，跟踪场景切换与退出。
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class BattlePerformanceDiagnostics : MonoBehaviour
{
    // 供静态入口定位当前组件的引用，使用前注意场景切换可能使对象失效。
    static BattlePerformanceDiagnostics instance;
    // 采样托管内存分配的性能计数器。
    ProfilerRecorder gcAllocatedRecorder;
    // 采样总内存的性能计数器。
    ProfilerRecorder totalMemoryRecorder;
    // 统计时已采集的帧数。
    long frameCount;
    // 采样期间累计分配的字节数。
    long totalGcBytes;
    // 采样期间单帧分配的最大字节数。
    long peakGcBytes;
    // 记录场景加载情况。
    int sceneLoads;

    // 采样期间单帧分配的最大字节数。
    public static long PeakGcBytes => instance == null ? 0 : instance.peakGcBytes;
    // 对外提供观测到的场景加载记录。
    public static int ObservedSceneLoads => instance == null ? 0 : instance.sceneLoads;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void EnsureCreated()
    {
        if ((!Application.isEditor && !Debug.isDebugBuild) || instance != null) return;
        // root：本组对象的根节点。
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
        // value：本次操作携带的数值，含义由所属事件或配置决定。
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
        // memory：本轮采样的内存使用量。
        long memory = totalMemoryRecorder.Valid ? totalMemoryRecorder.LastValue : 0;
        // averageGc：平均每帧的托管内存分配。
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
