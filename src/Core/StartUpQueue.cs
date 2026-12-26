using System.Reflection;
using UnityEngine;
using HarmonyLib;

using UIUITitleController = UI.Title.UITitleController;

namespace DeviceOfHermes;

/// <summary>A queue the iterates tasks when continue game</summary>
public static class StartUpQueue
{
    static StartUpQueue()
    {
        var harmony = new Harmony("DeviceOfHermes.StartUpQueue");

        harmony.CreateClassProcessor(typeof(PatchOnContinue)).Patch();
    }

    /// <summary>Task delegate with callback</summary>
    public delegate void StartUpTask(Action callback);

    /// <summary>Enqueue task</summary>
    public static void Enqueue(StartUpTask task) => Tasks.Enqueue(task);

    static readonly Queue<StartUpTask> Tasks = new();

    [HarmonyPatch]
    class PatchOnContinue
    {
        static MethodInfo TargetMethod() => typeof(UIUITitleController).GetNestedType("<>c", AccessTools.all).Method("<Continue>b__44_0");

        static Exception Finalizer(Exception __exception)
        {
            new GameObject("StartUpQueue").AddComponent<StartUpQueue>();

            return __exception;
        }

        class StartUpQueue : MonoBehaviour
        {
            void Awake()
            {
                _tasks = Tasks;

                CallBack();
            }

            void Update()
            {
                if (_await)
                {
                    return;
                }

                if (_curTask != null)
                {
                    _await = true;

                    _curTask(CallBack);

                    return;
                }

                Destroy(gameObject);
            }

            void CallBack()
            {
                _tasks.TryDequeue(out _curTask);

                _await = false;
            }

            StartUpTask? _curTask;

            bool _await;

            Queue<StartUpTask> _tasks = new();
        }
    }
}
