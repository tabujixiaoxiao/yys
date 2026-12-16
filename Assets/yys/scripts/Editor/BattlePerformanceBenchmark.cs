// 测量对象池操作的开销，供编辑器内对照测试使用。
using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

public static class BattlePerformanceBenchmark
{
    const int Iterations = 1000;

    // 主要调用：ComponentPool.Get()、ComponentPool.Release()。
    [MenuItem("YYS/Validation/Run Pool Benchmark %&b")]
    public static void Run()
    {
        GameObject root = new GameObject("PoolBenchmarkRoot") { hideFlags = HideFlags.HideAndDontSave };
        GameObject templateObject = new GameObject("PoolBenchmarkTemplate",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        templateObject.hideFlags = HideFlags.HideAndDontSave;
        templateObject.transform.SetParent(root.transform, false);
        Image template = templateObject.GetComponent<Image>();
        templateObject.SetActive(false);

        try
        {
            GC.Collect();
            long unpooledBefore = GC.GetAllocatedBytesForCurrentThread();
            Stopwatch unpooledWatch = Stopwatch.StartNew();
            for (int i = 0; i < Iterations; i++)
            {
                Image image = Object.Instantiate(template, root.transform);
                Object.DestroyImmediate(image.gameObject);
            }
            unpooledWatch.Stop();
            long unpooledBytes = GC.GetAllocatedBytesForCurrentThread() - unpooledBefore;

            ComponentPool<Image> pool = new ComponentPool<Image>(template, root.transform, 32);
            GC.Collect();
            long pooledBefore = GC.GetAllocatedBytesForCurrentThread();
            Stopwatch pooledWatch = Stopwatch.StartNew();
            for (int i = 0; i < Iterations; i++)
            {
                Image image = pool.Get(root.transform);
                pool.Release(image);
            }
            pooledWatch.Stop();
            long pooledBytes = GC.GetAllocatedBytesForCurrentThread() - pooledBefore;

            string report = "# Battle Object Pool Benchmark\n\n" +
                "Generated: " + DateTime.UtcNow.ToString("O") + " UTC\n\n" +
                "Unity Editor benchmark, " + Iterations + " repeated temporary UI operations. " +
                "Managed allocation values use `GC.GetAllocatedBytesForCurrentThread`; " +
                "Unity native allocations must still be checked with the Profiler.\n\n" +
                "| Mode | Time (ms) | Managed bytes | Created | Reused |\n" +
                "|---|---:|---:|---:|---:|\n" +
                "| Instantiate/DestroyImmediate | " + unpooledWatch.Elapsed.TotalMilliseconds.ToString("F3") +
                " | " + unpooledBytes + " | " + Iterations + " | 0 |\n" +
                "| Prewarmed ComponentPool | " + pooledWatch.Elapsed.TotalMilliseconds.ToString("F3") +
                " | " + pooledBytes + " | " + pool.CreatedCount + " | " + pool.ReuseCount + " |\n\n" +
                "Pool snapshot: `" + pool.GetStatistics("BenchmarkUI") + "`\n\n" +
                "Runtime acceptance remains: inspect `YYS.UI.FloatingText.Update`, " +
                "`YYS.UI.BuffStatus.Refresh`, and `YYS.Battle.Effect.Resolve` in Unity Profiler, " +
                "then enter and exit battle 10 times and verify Addressables handles return to zero.\n";

            string directory = Path.Combine(Application.dataPath, "yys", "Docs");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "BattlePerformanceReport.md");
            File.WriteAllText(path, report);
            AssetDatabase.Refresh();
            Debug.Log("Pool benchmark completed. Report: " + path + "\n" + report);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
