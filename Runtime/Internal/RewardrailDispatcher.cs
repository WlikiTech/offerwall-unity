using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace RewardrailOfferwall.Internal
{
    /// <summary>
    /// Brings native callbacks onto Unity's main thread. Android callbacks arrive on the Java UI thread and are queued
    /// here; iOS callbacks arrive through UnitySendMessage on this GameObject, already on the main thread.
    /// </summary>
    [AddComponentMenu("")]
    [Preserve]
    internal sealed class RewardrailDispatcher : MonoBehaviour
    {
        /// <summary>UnitySendMessage target name; Plugins/iOS/RewardrailUnityBridge.mm uses the same string.</summary>
        internal const string GameObjectName = "RewardrailCallbacks";

        private static readonly object Gate = new object();
        private static readonly Queue<Action> Pending = new Queue<Action>();
        private static RewardrailDispatcher instance;
        private readonly List<Action> batch = new List<Action>();

        /// <summary>Creates the dispatcher once. Main thread only.</summary>
        internal static void Ensure()
        {
            if (instance != null) return;
            GameObject go = new GameObject(GameObjectName);
            DontDestroyOnLoad(go);
            instance = go.AddComponent<RewardrailDispatcher>();
        }

        /// <summary>Runs <paramref name="action"/> on the main thread at the next frame. Any thread.</summary>
        internal static void Post(Action action)
        {
            lock (Gate)
            {
                Pending.Enqueue(action);
            }
        }

        private void Update()
        {
            lock (Gate)
            {
                if (Pending.Count == 0) return;
                while (Pending.Count > 0) batch.Add(Pending.Dequeue());
            }

            for (int i = 0; i < batch.Count; i++)
            {
                try
                {
                    batch[i]();
                }
                catch (Exception e)
                {
                    Debug.LogException(e);   // a game's handler threw: keep delivering the rest
                }
            }
            batch.Clear();
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            lock (Gate)
            {
                Pending.Clear();
            }
        }

        // ── UnitySendMessage targets (iOS bridge). Names are used by RewardrailUnityBridge.swift. ──────────────

        [Preserve]
        private void OnNativeShowed(string unused)
        {
            Rewardrail.RaiseShowed();
        }

        [Preserve]
        private void OnNativeOfferStarted(string offerId)
        {
            Rewardrail.RaiseOfferStarted(offerId);
        }

        [Preserve]
        private void OnNativeClosed(string unused)
        {
            Rewardrail.RaiseClosed();
        }

        [Preserve]
        private void OnNativeFailed(string payload)
        {
            Rewardrail.RaiseFailed(RewardrailError.FromPayload(payload));
        }
    }
}
