// 维护可复用组件的空闲集合，记录获取、归还与创建统计。
using System.Collections.Generic;
using UnityEngine;

public sealed class ComponentPool<T> where T : Component
{
    // 创建新对象时复制的模板。
    readonly T template;
    // 没有指定父节点时使用的容器。
    readonly Transform defaultParent;
    // 已经归还、可再次取用的对象。
    readonly Stack<T> available;

    // 实际创建过的对象总数。
    public int CreatedCount { get; private set; }
    // 从池中请求对象的累计次数。
    public int GetCount { get; private set; }
    // 其中直接使用已有对象的次数。
    public int ReuseCount { get; private set; }
    // 对象归还到池中的累计次数。
    public int ReleaseCount { get; private set; }
    // 目前借出的对象数。
    public int ActiveCount { get; private set; }
    // 同时借出的对象数达到过的最大值。
    public int PeakActiveCount { get; private set; }
    // 当前可直接复用的空闲对象数。
    public int AvailableCount => available.Count;

    public ComponentPool(T template, Transform defaultParent, int prewarmCount)
    {
        this.template = template;
        this.defaultParent = defaultParent;
        available = new Stack<T>(Mathf.Max(1, prewarmCount));
        // i：本轮遍历的下标。
        for (int i = 0; i < prewarmCount; i++)
        {
            // item：当前循环或池操作处理的对象。
            T item = Create();
            Release(item);
        }
    }

    // 优先取出已归还的组件，空闲不足时再创建。
    public T Get(Transform parent = null)
    {
        // reused：是否从已有对象中复用。
        bool reused = available.Count > 0;
        // item：当前循环或池操作处理的对象。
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
        // item：当前循环或池操作处理的对象。
        T item = Object.Instantiate(template, defaultParent);
        item.gameObject.name = template.gameObject.name + "_Pooled";
        item.gameObject.SetActive(false);
        CreatedCount++;
        return item;
    }
}
