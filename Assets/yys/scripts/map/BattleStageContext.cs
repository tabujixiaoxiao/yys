// 保存地图选择的关卡，让选择结果能经过过场场景传到战斗场景。
public static class BattleStageContext
{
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
