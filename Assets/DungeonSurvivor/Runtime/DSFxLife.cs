using System.Collections.Generic;
using UnityEngine;

public class DSFxLife : MonoBehaviour
{
    public float life = 3f;
    float t;
    void Update()
    {
        t += Time.deltaTime;
        if (t >= life) Destroy(gameObject);
    }
}
