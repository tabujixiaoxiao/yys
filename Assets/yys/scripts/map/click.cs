// 把地图按钮绑定的关卡交给编队入口。
using UnityEngine;

public class click : MonoBehaviour
{
    // 地图按钮绑定的关卡配置。
    public StageData stageData;

    // 主要调用：StageSelectionService.EnterTeamSelection()。
    public void OnClick()
    {
        StageSelectionService.EnterTeamSelection(stageData, gameObject.name);
    }

    public void Onclick()
    {
        OnClick();
    }
}
