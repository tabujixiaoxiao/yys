
using UnityEngine;

public class skill
{
    public string name;
    public int obje;//0为自己，1为敌人，2为全体,3为友方
    public skill(string name, int obje, bool range_a, bool range_s)
    {
        this.name = name;
        this.obje = obje;
    }
}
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

