using UnityEngine;
using UnityEngine.SceneManagement;

public class click : MonoBehaviour
{
    public StageData stageData;

    public void Onclick()
    {
        if (stageData == null)
        {
            Debug.LogWarning(gameObject.name + " has no StageData, cannot enter battle.");
            return;
        }

        BattleStageContext.Select(stageData);
        curvalue.nextSceneName = "team_select_scenes";
        SceneManager.LoadScene("qiehuan_scenes");
    }
}
