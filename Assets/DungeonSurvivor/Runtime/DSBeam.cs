using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class DSBeam : MonoBehaviour
{
    public float width = 0.4f;
    public float life = 0.5f;
    public Transform fromT, toT;
    public Vector3 fromP, toP;
    LineRenderer lr;
    float t;
    void Awake()
    {
        lr = GetComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.useWorldSpace = true;
    }
    void LateUpdate()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / Mathf.Max(0.001f, life));
        float env = Mathf.Clamp01(Mathf.Min(k * 8f, (1f - k) * 3f));
        lr.widthMultiplier = width * env;
        lr.SetPosition(0, fromT != null ? fromT.position : fromP);
        lr.SetPosition(1, toT != null ? toT.position : toP);
        if (t >= life) Destroy(gameObject);
    }
}
