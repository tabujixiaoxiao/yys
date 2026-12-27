// 保存旧版 skill 的名称和目标标记，供旧数据结构使用。
public class skill
{
    // 用于标识或显示对象的名称。
    public string name;
    // 旧技能保存的整型目标参数。
    public int obje;

    public skill(string name, int obje)
    {
        this.name = name;
        this.obje = obje;
    }
}
