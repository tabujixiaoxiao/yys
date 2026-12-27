// 为旧版界面保留 Cur_Turn_Id，记录行动单位编号及进度。
public class Cur_Turn_Id
{
    // 兼容旧界面的行动单位编号。
    public int turn_id;
    // 旧界面显示的行动进度。
    public float cur_percent;

    public Cur_Turn_Id(int turnId, float progress)
    {
        turn_id = turnId;
        cur_percent = progress;
    }
}
