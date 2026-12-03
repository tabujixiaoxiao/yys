using UnityEngine;
using UnityEngine.SceneManagement;

public static class StageSelectionService
{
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
