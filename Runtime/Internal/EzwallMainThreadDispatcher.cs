using System;
using System.Collections.Generic;
using UnityEngine;

namespace EzwallSdk.Internal
{
    /// <summary>
    /// Marshals callbacks arriving from the Android UI thread onto Unity's main thread.
    /// Call EnsureInitialized() from the Unity main thread before launching native Android UI.
    /// </summary>
    internal sealed class EzwallMainThreadDispatcher : MonoBehaviour
    {
        private static readonly object QueueLock = new object();
        private static readonly Queue<Action> Pending = new Queue<Action>();
        private static EzwallMainThreadDispatcher _instance;

        internal static void EnsureInitialized()
        {
            if (_instance != null)
            {
                return;
            }
            GameObject host = new GameObject("EzwallMainThreadDispatcher");
            host.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<EzwallMainThreadDispatcher>();
        }

        internal static void Enqueue(Action action)
        {
            if (action == null)
            {
                return;
            }
            lock (QueueLock)
            {
                Pending.Enqueue(action);
            }
        }

        internal static int FlushPending()
        {
            List<Action> batch = null;
            lock (QueueLock)
            {
                if (Pending.Count > 0)
                {
                    batch = new List<Action>(Pending.Count);
                    while (Pending.Count > 0)
                    {
                        batch.Add(Pending.Dequeue());
                    }
                }
            }

            if (batch == null)
            {
                return 0;
            }

            for (int i = 0; i < batch.Count; i++)
            {
                try
                {
                    batch[i]();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
            return batch.Count;
        }

        internal static void ResetForTests()
        {
            lock (QueueLock)
            {
                Pending.Clear();
            }
            _instance = null;
        }

        private void Update()
        {
            FlushPending();
        }
    }
}
