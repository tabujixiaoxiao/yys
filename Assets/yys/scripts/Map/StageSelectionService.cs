// 检查地图选择，保存关卡并通过过场页进入编队。
using UnityEngine;
using UnityEngine.SceneManagement;

public static class StageSelectionService
{
    // 拒绝没有关卡配置的点击，将有效关卡存入跨场景上下文。
    // 涉及的调用：BattleStageContext.Select()、SceneManager.LoadScene()。
    // 参数 stageData 是按钮传入的关卡，sourceName 用于在配置缺失时定位哪个入口发起了点击。
    public static bool EnterTeamSelection(StageData stageData, string sourceName)
    {
        if (stageData == null)
        {
            Debug.LogWarning(sourceName + " has no StageData, cannot enter battle.");
            return false;
        }

        // 【主线 3 · 确定关卡】这里分开保存两件事。SelectedStage 决定战斗中生成哪组敌人，nextSceneName 决定下一屏显示什么。
        // 过渡页先进入编队界面，关卡配置会保留到 BattleTeamLoader.LoadSelectedStageEnemies 读取它，胜利时还要用其中的 stageId。
        BattleStageContext.Select(stageData);
        curvalue.nextSceneName = "team_select_scenes";
        SceneManager.LoadScene("qiehuan_scenes");
        return true;
    }
}
