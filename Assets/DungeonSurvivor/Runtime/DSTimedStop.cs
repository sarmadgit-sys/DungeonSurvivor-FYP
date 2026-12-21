using System.Collections.Generic;
using UnityEngine;

public class DSTimedStop : MonoBehaviour
{
    public float seconds = 3f;
    void Update()
    {
        seconds -= Time.deltaTime;
        if (seconds <= 0f) { DSFx.Stop(gameObject); Destroy(this); }
    }
}
