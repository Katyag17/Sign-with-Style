using System.Collections.Generic;
using Common;
using Engine;
using UnityEngine;

public class SLRtest : MonoBehaviour
{
    public SimpleExecutionEngine engine;

    private bool init;
    private int frame;

    private readonly List<string> levelSigns = new List<string>
    {
        "yellow",
        "dance"
    };

    void Update()
    {
        if (engine == null || engine.recognizer == null ||
            engine.buffer == null) return;

        if (!init)
        {
            engine.recognizer.outputFilters.Insert(
                0, new FocusSublistFilter<string>(levelSigns));

            engine.recognizer.AddCallback(
                "print", sign => Debug.Log("Got sign: " + sign));

            init = true;
        }

        if (++frame >= 60)
        {
            frame = 0;
            engine.buffer.TriggerCallbacks();
        }
    }

    void OnDestroy()
    {
        if (init && engine != null && engine.recognizer != null)
            engine.recognizer.RemoveCallback("print");
    }
}