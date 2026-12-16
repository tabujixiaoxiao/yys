// 保存旧版单位名称、速度、阵营、技能与场景对象引用。

using UnityEngine;

public class unitdata
{
    public string name;
    public int speed;
    public bool friend;
    public skill attack;
    public skill external;
    public skill skills;
    public UnityEngine.Transform transform;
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

