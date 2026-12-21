using System.Collections.Generic;
using UnityEngine;

public class DSProjectile : MonoBehaviour
{
    public Vector3 target;
    public float speed = 35f;
    public string impactFx = "Hit_Red";
    void Update()
    {
        Vector3 d = target - transform.position;
        float step = speed * Time.deltaTime;
        if (d.magnitude <= step)
        {
            transform.position = target;
            DSFx.Spawn(impactFx, target, Quaternion.identity, 1.2f);
            DSScreenFx.Tint(new Color(1f, 0.1f, 0.1f), 0.25f, 0.03f, 0.05f, 0.35f);
            DSShake.Add(0.05f, 0.25f);
            Destroy(gameObject, 0.4f);
            enabled = false;
            return;
        }
        transform.rotation = Quaternion.LookRotation(d);
        transform.position += d.normalized * step;
    }
}
