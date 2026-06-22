using System;
using UnityEngine;

namespace ZeroMinute
{
    public sealed class ResourceManager : MonoBehaviour
    {
        public static ResourceManager Instance { get; private set; }
        public event Action<int> ShardsChanged;

        public int Shards { get; private set; }

        private void Awake()
        {
            Instance = this;
        }

        public void AddShards(int amount)
        {
            Shards = Mathf.Max(0, Shards + amount);
            ShardsChanged?.Invoke(Shards);
            UIController.Instance?.SetResources(Shards, ZeroMinuteGame.Instance?.CoreCount ?? 0);
        }

        public bool SpendShards(int amount)
        {
            if (amount < 0 || Shards < amount) return false;
            Shards -= amount;
            ShardsChanged?.Invoke(Shards);
            UIController.Instance?.SetResources(Shards, ZeroMinuteGame.Instance?.CoreCount ?? 0);
            return true;
        }

        public void Restore(int amount)
        {
            Shards = Mathf.Max(0, amount);
            ShardsChanged?.Invoke(Shards);
            UIController.Instance?.SetResources(Shards, ZeroMinuteGame.Instance?.CoreCount ?? 0);
        }
    }
}
