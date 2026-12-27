// 把另一组地图按钮绑定的关卡交给同一个编队入口。
using UnityEngine;

public class click2 : MonoBehaviour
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
