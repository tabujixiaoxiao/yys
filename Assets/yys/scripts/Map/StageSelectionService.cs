// 检查地图选择，保存关卡并通过过场页进入编队。
using UnityEngine;
using UnityEngine.SceneManagement;

public static class StageSelectionService
{
    // 拒绝没有关卡配置的点击，将有效关卡存入跨场景上下文。
    // 涉及的调用：BattleStageContext.Select()、SceneManager.LoadScene()。
    public static bool EnterTeamSelection(StageData stageData, string sourceName)
    {
        if (stageData == null)
        {
            Debug.LogWarning(sourceName + " has no StageData, cannot enter battle.");
            return false;
        }

        BattleStageContext.Select(stageData);
        curvalue.nextSceneName = "team_select_scenes";
        SceneManager.LoadScene("qiehuan_scenes");
        return true;
    }
}
