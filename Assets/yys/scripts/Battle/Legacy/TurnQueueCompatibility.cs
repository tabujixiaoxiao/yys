// 为旧版界面保留 Cur_Turn_Id，记录行动单位编号及进度。
public class Cur_Turn_Id
{
    public int turn_id;
    public float cur_percent;

    public Cur_Turn_Id(int turnId, float progress)
    {
        turn_id = turnId;
        cur_percent = progress;
    }
}
