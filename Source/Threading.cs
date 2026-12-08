using System;
using System.Collections.Generic;
using ICities;
using ColossalFramework;
using UnityEngine;

namespace Autobudget
{
    public class Threading: ThreadingExtensionBase
    {
        // Runs on the simulation thread
        public override void OnAfterSimulationFrame()
        {
            Singleton<AutobudgetManager>.instance.SetAutobudgetAll();
        }

        // Runs on the main (Unity) thread
        public override void OnUpdate(float realTimeDelta, float simulationTimeDelta)
        {
            MainThread.RunQueued();
        }
    }

    /// <summary>
    /// Unity UI may only be touched from the main thread. Code that runs on the
    /// simulation thread (or during loading) queues its UI work here; it is run
    /// from Threading.OnUpdate.
    /// </summary>
    public static class MainThread
    {
        private static readonly object queueLock = new object();
        private static List<Action> queue = new List<Action>();

        public static void Enqueue(Action action)
        {
            if (action == null) return;

            lock (queueLock)
            {
                queue.Add(action);
            }
        }

        public static void Clear()
        {
            lock (queueLock)
            {
                queue.Clear();
            }
        }

        public static void RunQueued()
        {
            List<Action> actions;
            lock (queueLock)
            {
                if (queue.Count == 0) return;
                actions = queue;
                queue = new List<Action>();
            }

            foreach (Action action in actions)
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    Debug.Log(Mod.LogMsgPrefix + "UI update error: " + ex);
                }
            }
        }
    }
}
