using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace VFlame.Utility
{
    /// <summary>
    /// Utility class for subscribing callbacks through scripts or via scene
    /// </summary>
    public class UnityEventCallbacks : MonoBehaviour
    {
        public UnityEvent onStart = null;
        public UnityEvent onEnable = null;
        public UnityEvent onDisable = null;
        public UnityEvent onDestroy = null;

        private void Start() => onStart?.Invoke();
        private void OnEnable() => onEnable?.Invoke();
        private void OnDisable() => onDisable?.Invoke();
        private void OnDestroy() => onDestroy?.Invoke();
    }
}