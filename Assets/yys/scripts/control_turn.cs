using System.Collections;
using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;

public class myturn0 : MonoBehaviour
{
    public float speed = 120f;
    public bool flag = true;
    // Update is called once per frame
    void Update()
    {   Vector3 v= whole_speed.arrobjes_pub[whole_speed.curturn].transform.position;
        transform.position =v+new Vector3(0,-1.482f,-0.5f);
        Vector3 e = transform.localEulerAngles;
        e.y += speed * Time.deltaTime;
        transform.localEulerAngles = e;
    }
}
