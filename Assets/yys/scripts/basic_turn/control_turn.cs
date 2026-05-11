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
    {
        if (whole_speed.arrobjes_pub == null ||
            whole_speed.arrobjes_pub.Length == 0 ||
            whole_speed.curturn < 0 ||
            whole_speed.curturn >= whole_speed.arrobjes_pub.Length ||
            whole_speed.arrobjes_pub[whole_speed.curturn] == null)
        {
            return;
        }

        Vector3 v = whole_speed.arrobjes_pub[whole_speed.curturn].transform.position;
        transform.position = new Vector3(v.x, v.y, v.z - 0.05f);
        Vector3 e = transform.localEulerAngles;
        e.z += speed * Time.deltaTime;
        transform.localEulerAngles = e;
    }
}
