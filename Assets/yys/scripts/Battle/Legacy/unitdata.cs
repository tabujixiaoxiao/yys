// 保存旧版单位名称、速度、阵营、技能与场景对象引用。

using UnityEngine;

public class unitdata
{
    // 用于标识或显示对象的名称。
    public string name;
    // 决定行动间隔的速度。
    public int speed;
    // 是否为我方单位，影响选敌和鬼火归属。
    public bool friend;
    // 攻击相关数据。
    public skill attack;
    // 旧单位数据中另行关联的技能。
    public skill external;
    // 可用技能集合。
    public skill skills;
    // 对象在场景中的位置、旋转和缩放组件。
    public UnityEngine.Transform transform;
    // 关联的数据模型或表现对象。
    public UnityEngine.GameObject model;
    public unitdata(string name,int speed,bool friend,skill skills, 
        UnityEngine.Transform transform, UnityEngine.GameObject model)
    {
        this.name = name;
        this.speed = speed; 
        this.friend = friend;
        this.skills = skills;
        this.transform = transform;
        this.model = model;
    }
}

