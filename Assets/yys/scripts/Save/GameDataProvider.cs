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
    bool IsReady { get; }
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
    const int LoadTimeoutSeconds = 15;
    static readonly ProfilerMarker InitializeMarker = new ProfilerMarker("YYS.GameData.Initialize");
    readonly Dictionary<string, shikigamiDatas> shikis = new Dictionary<string, shikigamiDatas>();
    readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, EquipmentData> equipments = new Dictionary<string, EquipmentData>();
    readonly Dictionary<string, AsyncOperationHandle<Sprite>> spriteHandles =
        new Dictionary<string, AsyncOperationHandle<Sprite>>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, int> spriteReferences = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    AsyncOperationHandle<IList<shikigamiDatas>> shikiHandle;
    AsyncOperationHandle<IList<EquipmentData>> equipmentHandle;
    bool hasShikiHandle;
    bool hasEquipmentHandle;
    Task initializationTask;

    public bool IsReady { get; private set; }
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
                IList<shikigamiDatas> loadedShikis = shikiHandle.WaitForCompletion();
                IList<EquipmentData> loadedEquipments = equipmentHandle.WaitForCompletion();
                BuildCaches(loadedShikis, loadedEquipments);
            }
            return IsReady;
        }
        catch (Exception exception)
        {
            Debug.LogError("Addressables synchronous initialization failed: " + exception.Message);
            return false;
        }
    }

    public shikigamiDatas GetShiki(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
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
        equipments.TryGetValue(id, out EquipmentData data);
        return data;
    }

    public IReadOnlyList<EquipmentData> GetAllEquipments() => new List<EquipmentData>(equipments.Values);

    public Sprite GetSprite(string addressOrName)
    {
        if (string.IsNullOrEmpty(addressOrName)) return null;
        string key = addressOrName.Replace('\\', '/');
        int slash = key.LastIndexOf('/');
        if (slash >= 0) key = key.Substring(slash + 1);
        sprites.TryGetValue(key, out Sprite sprite);
        return sprite;
    }

    // 根据资源地址异步获取图片。
    // 涉及的调用：Addressables.LoadAssetAsync()、Addressables.Release()。
    public async Task<Sprite> LoadSpriteAsync(string address)
    {
        string key = NormalizeAddress(address);
        if (string.IsNullOrEmpty(key)) return null;
        if (sprites.TryGetValue(key, out Sprite cached))
        {
            spriteReferences[key] = spriteReferences.TryGetValue(key, out int count) ? count + 1 : 1;
            return cached;
        }

        AsyncOperationHandle<Sprite> handle = Addressables.LoadAssetAsync<Sprite>(key);
        spriteHandles[key] = handle;
        try
        {
            Sprite sprite = await AwaitWithTimeout(handle.Task, "Sprite " + key);
            if (handle.Status != AsyncOperationStatus.Succeeded || sprite == null)
                throw new InvalidOperationException("Sprite address failed to load: " + key);
            sprites[key] = sprite;
            spriteReferences[key] = 1;
            return sprite;
        }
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
        string key = NormalizeAddress(address);
        if (!spriteReferences.TryGetValue(key, out int count)) return;
        count--;
        if (count > 0)
        {
            spriteReferences[key] = count;
            return;
        }
        spriteReferences.Remove(key);
        sprites.Remove(key);
        if (spriteHandles.TryGetValue(key, out AsyncOperationHandle<Sprite> handle) && handle.IsValid())
            Addressables.Release(handle);
        spriteHandles.Remove(key);
    }

    // 主要调用：Addressables.Release()。
    public void Release()
    {
        if (hasShikiHandle && shikiHandle.IsValid()) Addressables.Release(shikiHandle);
        if (hasEquipmentHandle && equipmentHandle.IsValid()) Addressables.Release(equipmentHandle);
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
            for (int i = 0; i < loadedShikis.Count; i++)
            {
                shikigamiDatas data = loadedShikis[i];
                if (data != null && !string.IsNullOrEmpty(data.shikigamiId)) shikis[data.shikigamiId] = data;
            }
        }

        equipments.Clear();
        if (loadedEquipments != null)
        {
            for (int i = 0; i < loadedEquipments.Count; i++)
            {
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
    static IGameDataProvider provider = new AddressableGameDataProvider();
    public static bool IsReady => provider.IsReady;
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
