// Assets/Scripts/Core/GameStateService.cs
using System.Collections.Generic;
using UnityEngine;

namespace RPG.Core
{
    public class GameStateService : MonoBehaviour
    {
        public static GameStateService Instance { get; private set; }

        private Dictionary<string, bool> _flags = new();
        private Dictionary<string, int> _ints = new();

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        public bool GetFlag(string key) =>
            _flags.TryGetValue(key, out var v) && v;

        public void SetFlag(string key, bool value) =>
            _flags[key] = value;

        public int GetInt(string key) =>
            _ints.TryGetValue(key, out var v) ? v : 0;

        public void SetInt(string key, int value) =>
            _ints[key] = value;
    }
}