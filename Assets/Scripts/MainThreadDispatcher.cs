using System;
using System.Collections.Generic;
using UnityEngine;

public class MainThreadDispatcher : MonoBehaviour
{
    private static readonly Queue<Action> actions = new Queue<Action>();

    void Update()
    {
        lock (actions)
        {
            while (actions.Count > 0)
                actions.Dequeue().Invoke();
        }
    }

    public static void Enqueue(Action action)
    {
        if (action == null) return;
        lock (actions)
        {
            actions.Enqueue(action);
        }
    }
}
