using UnityEngine;

public class click2 : MonoBehaviour
{
    public StageData stageData;

    public void OnClick()
    {
        StageSelectionService.EnterTeamSelection(stageData, gameObject.name);
    }

    public void Onclick()
    {
        OnClick();
    }
}
