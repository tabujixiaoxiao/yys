// 跨场景传递灵印页要展示的式神和返回位置。
public readonly struct LingyinSceneRequest
{
    public readonly string SelectedShikiInstanceId;
    public readonly bool LockCharacter;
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
    static bool hasPendingRequest;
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
        LingyinSceneRequest request = hasPendingRequest
            ? pendingRequest
            : new LingyinSceneRequest("", false, "main_scenes");
        hasPendingRequest = false;
        pendingRequest = default;
        return request;
    }
}
