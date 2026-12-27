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
    // 基准测试重复执行的次数。
    const int Iterations = 1000;

    // 主要调用：ComponentPool.Get()、ComponentPool.Release()。
    [MenuItem("YYS/Validation/Run Pool Benchmark %&b")]
    public static void Run()
    {
        // root：本组对象的根节点。
        GameObject root = new GameObject("PoolBenchmarkRoot") { hideFlags = HideFlags.HideAndDontSave };
        // templateObject：供后续复制的模板节点。
        GameObject templateObject = new GameObject("PoolBenchmarkTemplate",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        templateObject.hideFlags = HideFlags.HideAndDontSave;
        templateObject.transform.SetParent(root.transform, false);
        // template：创建新对象时复制的模板。
        Image template = templateObject.GetComponent<Image>();
        templateObject.SetActive(false);

        try
        {
            GC.Collect();
            // unpooledBefore：直接创建对象前的分配基准。
            long unpooledBefore = GC.GetAllocatedBytesForCurrentThread();
            // unpooledWatch：统计直接创建对象耗时的计时器。
            Stopwatch unpooledWatch = Stopwatch.StartNew();
            // i：本轮遍历的下标。
            for (int i = 0; i < Iterations; i++)
            {
                // image：当前操作的图片组件。
                Image image = Object.Instantiate(template, root.transform);
                Object.DestroyImmediate(image.gameObject);
            }
            unpooledWatch.Stop();
            // unpooledBytes：直接创建对象的分配字节数。
            long unpooledBytes = GC.GetAllocatedBytesForCurrentThread() - unpooledBefore;

            // pool：负责借出和回收对象的对象池。
            ComponentPool<Image> pool = new ComponentPool<Image>(template, root.transform, 32);
            GC.Collect();
            // pooledBefore：池化测试前的分配基准。
            long pooledBefore = GC.GetAllocatedBytesForCurrentThread();
            // pooledWatch：统计复用对象耗时的计时器。
            Stopwatch pooledWatch = Stopwatch.StartNew();
            // i：本轮遍历的下标。
            for (int i = 0; i < Iterations; i++)
            {
                // image：当前操作的图片组件。
                Image image = pool.Get(root.transform);
                pool.Release(image);
            }
            pooledWatch.Stop();
            // pooledBytes：池化方案的分配字节数。
            long pooledBytes = GC.GetAllocatedBytesForCurrentThread() - pooledBefore;

            // report：本次验证收集的报告。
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

            // directory：报告所在的文件夹。
            string directory = Path.Combine(Application.dataPath, "yys", "Docs");
            Directory.CreateDirectory(directory);
            // path：读取或保存对象的位置。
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
