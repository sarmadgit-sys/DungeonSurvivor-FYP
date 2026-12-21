using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class EnemyAnimEvents : MonoBehaviour
{
    [Serializable] public class AnimEventString : UnityEvent<string> { }

    public AnimEventString onAnimEvent = new AnimEventString();
    public event Action<string> AnimEvent;

    readonly Dictionary<string, Transform> sockets = new Dictionary<string, Transform>();

    void Awake()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("VFX_") && !sockets.ContainsKey(t.name)) sockets.Add(t.name, t);
    }

    public Transform Socket(string socketName)
    {
        Transform t;
        sockets.TryGetValue(socketName, out t);
        return t;
    }

    public void OnAnimEvent(string evt)
    {
        if (AnimEvent != null) AnimEvent(evt);
        onAnimEvent.Invoke(evt);
    }
}
