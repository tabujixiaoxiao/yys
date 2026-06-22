using UnityEngine;
using UnityEngine.SceneManagement;

public class click : MonoBehaviour
{
    public StageData stageData;

    // 地图按钮点击后先进入过场场景，过场结束后再进入战斗场景。
    public void Onclick()
    {
        if (stageData == null)
        {
            Debug.LogWarning(gameObject.name + " 没有绑定 StageData，无法进入战斗。");
            return;
        }

        BattleStageContext.Select(stageData);
        curvalue.nextSceneName = "basic_scenes";
        SceneManager.LoadScene("qiehuan_scenes");
    }
}
