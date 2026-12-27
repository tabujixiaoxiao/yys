// 跨场景传递灵印页要展示的式神和返回位置。
public readonly struct LingyinSceneRequest
{
    // 进入灵印页时要定位的角色实例 ID。
    public readonly string SelectedShikiInstanceId;
    // 是否限制切换到其他角色。
    public readonly bool LockCharacter;
    // 关闭当前页面后应回到的场景。
    public readonly string ReturnSceneName;

    public LingyinSceneRequest(string selectedShikiInstanceId, bool lockCharacter, string returnSceneName)
    {
        SelectedShikiInstanceId = selectedShikiInstanceId;
        LockCharacter = lockCharacter;
        ReturnSceneName = string.IsNullOrEmpty(returnSceneName) ? "main_scenes" : returnSceneName;
    }
}

public static class LingyinSceneContext
{
    // 是否有尚未读取的跨场景参数。
    static bool hasPendingRequest;
    // 等待灵印页面接收的角色和返回场景信息。
    static LingyinSceneRequest pendingRequest;

    public static void OpenFromShikis(string shikiInstanceId)
    {
        pendingRequest = new LingyinSceneRequest(shikiInstanceId, true, "Shikis");
        hasPendingRequest = true;
    }

    public static void OpenFromMain()
    {
        pendingRequest = new LingyinSceneRequest("", false, "main_scenes");
        hasPendingRequest = true;
    }

    public static LingyinSceneRequest Consume()
    {
        // request：本次操作携带的请求数据。
        LingyinSceneRequest request = hasPendingRequest
            ? pendingRequest
            : new LingyinSceneRequest("", false, "main_scenes");
        hasPendingRequest = false;
        pendingRequest = default;
        return request;
    }
}
