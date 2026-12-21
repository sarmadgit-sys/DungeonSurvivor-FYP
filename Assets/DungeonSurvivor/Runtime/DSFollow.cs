using System.Collections.Generic;
using UnityEngine;

public class DSFollow : MonoBehaviour
{
    public Transform target;
    public bool aimAtCamera;
    public float sweepFrom, sweepTo, sweepSeconds;
    public float aimHeightOffset = -0.3f;
    float t;
    void LateUpdate()
    {
        if (target != null) transform.position = target.position;
        if (aimAtCamera && Camera.main != null)
        {
            t += Time.deltaTime;
            Transform cam = Camera.main.transform;
            float k = sweepSeconds > 0f ? Mathf.Clamp01(t / sweepSeconds) : 0f;
            Vector3 aim = cam.position + cam.right * Mathf.Lerp(sweepFrom, sweepTo, k) + Vector3.up * aimHeightOffset;
            Vector3 dir = aim - transform.position;
            if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir);
        }
    }
}
