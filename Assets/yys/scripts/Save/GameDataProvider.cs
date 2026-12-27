// 通过 GameDataService 统一加载式神、灵印和图片，缓存数据并释放 Addressables 句柄。
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public interface IGameDataProvider
{
    // 是否已完成数据初始化。
    bool IsReady { get; }
    // 仍由资源系统持有的加载句柄数。
    int ActiveHandleCount { get; }
    Task InitializeAsync();
    bool InitializeSync();
    shikigamiDatas GetShiki(string id);
    IReadOnlyList<shikigamiDatas> GetAllShikis();
    EquipmentData GetEquipment(string id);
    IReadOnlyList<EquipmentData> GetAllEquipments();
    Sprite GetSprite(string addressOrName);
    // 根据资源地址异步获取图片。
    Task<Sprite> LoadSpriteAsync(string address);
    // 释放指定图片对应的加载引用。
    void ReleaseSprite(string address);
    void Release();
}

public sealed class AddressableGameDataProvider : IGameDataProvider
{
    // 加载允许等待的最长秒数。
    const int LoadTimeoutSeconds = 15;
    // Profiler 中标记初始化耗时。
    static readonly ProfilerMarker InitializeMarker = new ProfilerMarker("YYS.GameData.Initialize");
    // 可读取的角色配置集合。
    readonly Dictionary<string, shikigamiDatas> shikis = new Dictionary<string, shikigamiDatas>();
    // 已缓存的图片资源。
    readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
    // 可读取的装备配置集合。
    readonly Dictionary<string, EquipmentData> equipments = new Dictionary<string, EquipmentData>();
    // 按图片保存的加载句柄，释放时使用。
    readonly Dictionary<string, AsyncOperationHandle<Sprite>> spriteHandles =
        new Dictionary<string, AsyncOperationHandle<Sprite>>(StringComparer.OrdinalIgnoreCase);
    // 记录图片仍被多少处引用。
    readonly Dictionary<string, int> spriteReferences = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    // 加载角色数据的句柄。
    AsyncOperationHandle<IList<shikigamiDatas>> shikiHandle;
    // 加载装备数据的句柄。
    AsyncOperationHandle<IList<EquipmentData>> equipmentHandle;
    // 当前是否持有角色加载句柄。
    bool hasShikiHandle;
    // 当前是否持有装备加载句柄。
    bool hasEquipmentHandle;
    // 正在执行的初始化任务，供多个调用方等待。
    Task initializationTask;

    // 是否已完成数据初始化。
    public bool IsReady { get; private set; }
    // 仍由资源系统持有的加载句柄数。
    public int ActiveHandleCount => (hasShikiHandle ? 1 : 0) + (hasEquipmentHandle ? 1 : 0) + spriteHandles.Count;

    public Task InitializeAsync()
    {
        if (IsReady) return Task.CompletedTask;
        if (initializationTask == null) initializationTask = InitializeInternalAsync();
        return initializationTask;
    }

    public bool InitializeSync()
    {
        if (IsReady) return true;
        try
        {
            using (InitializeMarker.Auto())
            {
                StartOperations();
                // loadedShikis：这次加载得到的角色配置。
                IList<shikigamiDatas> loadedShikis = shikiHandle.WaitForCompletion();
                // loadedEquipments：这次加载得到的装备配置。
                IList<EquipmentData> loadedEquipments = equipmentHandle.WaitForCompletion();
                BuildCaches(loadedShikis, loadedEquipments);
            }
            return IsReady;
        }
        // exception：当前捕获的异常。
        catch (Exception exception)
        {
            Debug.LogError("Addressables synchronous initialization failed: " + exception.Message);
            return false;
        }
    }

    public shikigamiDatas GetShiki(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        // data：当前处理的配置或数据对象。
        shikis.TryGetValue(id, out shikigamiDatas data);
        return data;
    }

    public IReadOnlyList<shikigamiDatas> GetAllShikis()
    {
        return new List<shikigamiDatas>(shikis.Values);
    }

    public EquipmentData GetEquipment(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        // data：当前处理的配置或数据对象。
        equipments.TryGetValue(id, out EquipmentData data);
        return data;
    }

    public IReadOnlyList<EquipmentData> GetAllEquipments() => new List<EquipmentData>(equipments.Values);

    public Sprite GetSprite(string addressOrName)
    {
        if (string.IsNullOrEmpty(addressOrName)) return null;
        // key：查询或去重时使用的键。
        string key = addressOrName.Replace('\\', '/');
        // slash：路径分隔符所在的位置。
        int slash = key.LastIndexOf('/');
        if (slash >= 0) key = key.Substring(slash + 1);
        // sprite：本次加载或显示的图片资源。
        sprites.TryGetValue(key, out Sprite sprite);
        return sprite;
    }

    // 根据资源地址异步获取图片。
    // 涉及的调用：Addressables.LoadAssetAsync()、Addressables.Release()。
    public async Task<Sprite> LoadSpriteAsync(string address)
    {
        // key：查询或去重时使用的键。
        string key = NormalizeAddress(address);
        if (string.IsNullOrEmpty(key)) return null;
        // cached：上次加载后保留的结果，供后续复用。
        if (sprites.TryGetValue(key, out Sprite cached))
        {
            // count：缓存中该图片当前的引用次数。
            spriteReferences[key] = spriteReferences.TryGetValue(key, out int count) ? count + 1 : 1;
            return cached;
        }

        // handle：异步加载图片的 Addressables 句柄，后续通过它读取结果或释放资源。
        AsyncOperationHandle<Sprite> handle = Addressables.LoadAssetAsync<Sprite>(key);
        spriteHandles[key] = handle;
        try
        {
            // sprite：本次加载或显示的图片资源。
            Sprite sprite = await AwaitWithTimeout(handle.Task, "Sprite " + key);
            if (handle.Status != AsyncOperationStatus.Succeeded || sprite == null)
                throw new InvalidOperationException("Sprite address failed to load: " + key);
            sprites[key] = sprite;
            spriteReferences[key] = 1;
            return sprite;
        }
        // exception：当前捕获的异常。
        catch (Exception exception)
        {
            if (handle.IsValid()) Addressables.Release(handle);
            spriteHandles.Remove(key);
            Debug.LogError(exception.Message);
            return null;
        }
    }

    // 释放指定图片对应的加载引用。
    // 涉及的调用：Addressables.Release()。
    public void ReleaseSprite(string address)
    {
        // key：查询或去重时使用的键。
        string key = NormalizeAddress(address);
        // count：缓存中该图片当前的引用次数。
        if (!spriteReferences.TryGetValue(key, out int count)) return;
        count--;
        if (count > 0)
        {
            spriteReferences[key] = count;
            return;
        }
        spriteReferences.Remove(key);
        sprites.Remove(key);
        // handle：异步加载图片的 Addressables 句柄，后续通过它读取结果或释放资源。
        if (spriteHandles.TryGetValue(key, out AsyncOperationHandle<Sprite> handle) && handle.IsValid())
            Addressables.Release(handle);
        spriteHandles.Remove(key);
    }

    // 主要调用：Addressables.Release()。
    public void Release()
    {
        if (hasShikiHandle && shikiHandle.IsValid()) Addressables.Release(shikiHandle);
        if (hasEquipmentHandle && equipmentHandle.IsValid()) Addressables.Release(equipmentHandle);
        // handle：异步加载图片的 Addressables 句柄，后续通过它读取结果或释放资源。
        foreach (AsyncOperationHandle<Sprite> handle in spriteHandles.Values)
            if (handle.IsValid()) Addressables.Release(handle);
        hasShikiHandle = false;
        hasEquipmentHandle = false;
        initializationTask = null;
        IsReady = false;
        shikis.Clear();
        equipments.Clear();
        sprites.Clear();
        spriteHandles.Clear();
        spriteReferences.Clear();
    }

    async Task InitializeInternalAsync()
    {
        using (InitializeMarker.Auto())
        {
            StartOperations();
            await AwaitWithTimeout(
                Task.WhenAll(shikiHandle.Task, equipmentHandle.Task),
                "Game data");
            if (shikiHandle.Status != AsyncOperationStatus.Succeeded)
                throw new InvalidOperationException("game-data label failed to load.");
            if (equipmentHandle.Status != AsyncOperationStatus.Succeeded)
                throw new InvalidOperationException("equipment game-data failed to load.");
            BuildCaches(shikiHandle.Result, equipmentHandle.Result);
        }
    }

    // 启动批量资源加载，后续按编号构建查询缓存。
    // 涉及的调用：Addressables.LoadAssetsAsync()。
    void StartOperations()
    {
        if (!hasShikiHandle)
        {
            shikiHandle = Addressables.LoadAssetsAsync<shikigamiDatas>("game-data", null);
            hasShikiHandle = true;
        }
        if (!hasEquipmentHandle)
        {
            equipmentHandle = Addressables.LoadAssetsAsync<EquipmentData>("game-data", null);
            hasEquipmentHandle = true;
        }
    }

    // 将加载完成的模板按编号建索引，减少后续重复查找。
    void BuildCaches(IList<shikigamiDatas> loadedShikis, IList<EquipmentData> loadedEquipments)
    {
        shikis.Clear();
        if (loadedShikis != null)
        {
            // i：遍历 loadedShikis 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < loadedShikis.Count; i++)
            {
                // data：当前处理的配置或数据对象。
                shikigamiDatas data = loadedShikis[i];
                if (data != null && !string.IsNullOrEmpty(data.shikigamiId)) shikis[data.shikigamiId] = data;
            }
        }

        equipments.Clear();
        if (loadedEquipments != null)
        {
            // i：遍历 loadedEquipments 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < loadedEquipments.Count; i++)
            {
                // data：当前处理的配置或数据对象。
                EquipmentData data = loadedEquipments[i];
                if (data != null && !string.IsNullOrEmpty(data.equipmentId)) equipments[data.equipmentId] = data;
            }
        }

        IsReady = shikis.Count > 0;
    }

    static string NormalizeAddress(string address)
    {
        return string.IsNullOrWhiteSpace(address) ? string.Empty : address.Replace('\\', '/').Trim();
    }

    static async Task AwaitWithTimeout(Task operation, string operationName)
    {
        // completed：当前等待到的完成结果。
        Task completed = await Task.WhenAny(operation, Task.Delay(TimeSpan.FromSeconds(LoadTimeoutSeconds)));
        if (completed != operation)
            throw new TimeoutException(operationName + " loading timed out after " + LoadTimeoutSeconds + " seconds.");
        await operation;
    }

    static async Task<T> AwaitWithTimeout<T>(Task<T> operation, string operationName)
    {
        await AwaitWithTimeout((Task)operation, operationName);
        return await operation;
    }
}

public static class GameDataService
{
    // 当前负责提供游戏数据的实现。
    static IGameDataProvider provider = new AddressableGameDataProvider();
    // 是否已完成数据初始化。
    public static bool IsReady => provider.IsReady;
    // 仍由资源系统持有的加载句柄数。
    public static int ActiveHandleCount => provider.ActiveHandleCount;
    public static Task InitializeAsync() => provider.InitializeAsync();
    public static bool EnsureInitializedSync() => provider.InitializeSync();
    public static shikigamiDatas GetShiki(string id) => provider.GetShiki(id);
    public static IReadOnlyList<shikigamiDatas> GetAllShikis() => provider.GetAllShikis();
    public static EquipmentData GetEquipment(string id) => provider.GetEquipment(id);
    public static IReadOnlyList<EquipmentData> GetAllEquipments() => provider.GetAllEquipments();
    public static Sprite GetSprite(string addressOrName) => provider.GetSprite(addressOrName);
    // 根据资源地址异步获取图片。
    public static Task<Sprite> LoadSpriteAsync(string address) => provider.LoadSpriteAsync(address);
    // 释放指定图片对应的加载引用。
    public static void ReleaseSprite(string address) => provider.ReleaseSprite(address);
    public static void Release() => provider.Release();

    public static void SetProviderForTests(IGameDataProvider replacement)
    {
        provider.Release();
        provider = replacement ?? new AddressableGameDataProvider();
    }
}
