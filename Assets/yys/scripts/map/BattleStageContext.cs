// 暂存选中的 StageData，让关卡选择跨场景传到战斗加载器。
public static class BattleStageContext
{
    // 地图选定并跨场景保留的关卡，战斗从中读取敌人。
    public static StageData SelectedStage { get; private set; }

    public static void Select(StageData stageData)
    {
        SelectedStage = stageData;
    }

    public static void Clear()
    {
        SelectedStage = null;
    }
}
