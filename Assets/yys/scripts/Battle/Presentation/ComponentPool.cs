// 维护可复用组件的空闲集合，记录获取、归还与创建统计。
using System.Collections.Generic;
using UnityEngine;

public sealed class ComponentPool<T> where T : Component
{
    readonly T template;
    readonly Transform defaultParent;
    readonly Stack<T> available;

    public int CreatedCount { get; private set; }
    public int GetCount { get; private set; }
    public int ReuseCount { get; private set; }
    public int ReleaseCount { get; private set; }
    public int ActiveCount { get; private set; }
    public int PeakActiveCount { get; private set; }
    public int AvailableCount => available.Count;

    public ComponentPool(T template, Transform defaultParent, int prewarmCount)
    {
        this.template = template;
        this.defaultParent = defaultParent;
        available = new Stack<T>(Mathf.Max(1, prewarmCount));
        for (int i = 0; i < prewarmCount; i++)
        {
            T item = Create();
            Release(item);
        }
    }

    // 优先取出已归还的组件，空闲不足时再创建。
    public T Get(Transform parent = null)
    {
        bool reused = available.Count > 0;
        T item = reused ? available.Pop() : Create();
        GetCount++;
        if (reused) ReuseCount++;
        ActiveCount++;
        PeakActiveCount = Mathf.Max(PeakActiveCount, ActiveCount);
        item.transform.SetParent(parent == null ? defaultParent : parent, false);
        item.gameObject.SetActive(true);
        return item;
    }

    // 归还已使用的组件，供后续显示复用。
    public void Release(T item)
    {
        if (item == null) return;
        if (item.gameObject.activeSelf)
        {
            ReleaseCount++;
            ActiveCount = Mathf.Max(0, ActiveCount - 1);
        }
        item.gameObject.SetActive(false);
        item.transform.SetParent(defaultParent, false);
        available.Push(item);
    }

    public string GetStatistics(string poolName)
    {
        return poolName + ": created=" + CreatedCount + ", gets=" + GetCount +
            ", reused=" + ReuseCount + ", released=" + ReleaseCount +
            ", active=" + ActiveCount + ", peak=" + PeakActiveCount +
            ", available=" + AvailableCount;
    }

    T Create()
    {
        T item = Object.Instantiate(template, defaultParent);
        item.gameObject.name = template.gameObject.name + "_Pooled";
        item.gameObject.SetActive(false);
        CreatedCount++;
        return item;
    }
}
