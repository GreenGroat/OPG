using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ZeroMinute
{
    public sealed class SaveSystem : MonoBehaviour
    {
        private const string Prefix = "ZM_";
        public static SaveSystem Instance { get; private set; }

        private readonly HashSet<string> collected = new HashSet<string>();
        private Vector3 checkpoint;
        private bool hasCheckpoint;

        public bool HasSave => PlayerPrefs.GetInt(Prefix + "HasSave", 0) == 1;
        public Vector3 Checkpoint => hasCheckpoint ? checkpoint : ZeroMinuteGame.Instance.StartPosition;

        private void Awake()
        {
            Instance = this;
            LoadCollectedSet();
        }

        public void MarkCollected(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return;
            collected.Add(id);
        }

        public bool IsCollected(string id) => !string.IsNullOrEmpty(id) && collected.Contains(id);

        public void SetCheckpoint(Vector3 position)
        {
            checkpoint = position;
            hasCheckpoint = true;
            SaveCurrentState();
        }

        public void SaveCurrentState()
        {
            ZeroMinuteGame game = ZeroMinuteGame.Instance;
            if (game == null || game.Player == null) return;

            if (!hasCheckpoint)
            {
                checkpoint = game.Player.transform.position;
                hasCheckpoint = true;
            }

            PlayerHealth health = game.Player.GetComponent<PlayerHealth>();
            PlayerStats stats = game.Player.GetComponent<PlayerStats>();
            PhaseShiftSystem phase = game.Player.GetComponent<PhaseShiftSystem>();

            PlayerPrefs.SetInt(Prefix + "HasSave", 1);
            PlayerPrefs.SetFloat(Prefix + "X", checkpoint.x);
            PlayerPrefs.SetFloat(Prefix + "Y", checkpoint.y);
            PlayerPrefs.SetFloat(Prefix + "Z", checkpoint.z);
            PlayerPrefs.SetInt(Prefix + "Health", health.CurrentHealth);
            PlayerPrefs.SetInt(Prefix + "Shards", ResourceManager.Instance?.Shards ?? 0);
            PlayerPrefs.SetInt(Prefix + "Cores", game.CoreCount);
            PlayerPrefs.SetInt(Prefix + "AnchorMarket", game.GetAnchorMask(ZeroMinuteGame.District.Market));
            PlayerPrefs.SetInt(Prefix + "AnchorArchive", game.GetAnchorMask(ZeroMinuteGame.District.Archive));
            PlayerPrefs.SetInt(Prefix + "AnchorFoundry", game.GetAnchorMask(ZeroMinuteGame.District.Foundry));
            PlayerPrefs.SetInt(Prefix + "HealthLevel", stats.HealthLevel);
            PlayerPrefs.SetInt(Prefix + "SpeedLevel", stats.SpeedLevel);
            PlayerPrefs.SetInt(Prefix + "PhaseLevel", stats.PhaseLevel);
            PlayerPrefs.SetInt(Prefix + "PhaseUnlocked", phase.Unlocked ? 1 : 0);
            PlayerPrefs.SetFloat(Prefix + "PhaseEnergy", phase.Energy);
            PlayerPrefs.SetString(Prefix + "Collected", string.Join(";", collected));
            PlayerPrefs.Save();
            UIController.Instance?.ShowMessage("Состояние квартала сохранено.", 1.5f);
        }

        public bool LoadGame()
        {
            if (!HasSave || ZeroMinuteGame.Instance?.Player == null) return false;

            checkpoint = new Vector3(
                PlayerPrefs.GetFloat(Prefix + "X"),
                PlayerPrefs.GetFloat(Prefix + "Y"),
                PlayerPrefs.GetFloat(Prefix + "Z"));
            hasCheckpoint = true;

            ZeroMinuteGame game = ZeroMinuteGame.Instance;
            PlayerStats stats = game.Player.GetComponent<PlayerStats>();
            stats.RestoreLevels(
                PlayerPrefs.GetInt(Prefix + "HealthLevel", 0),
                PlayerPrefs.GetInt(Prefix + "SpeedLevel", 0),
                PlayerPrefs.GetInt(Prefix + "PhaseLevel", 0));

            game.RestoreProgress(
                PlayerPrefs.GetInt(Prefix + "Cores", 0),
                PlayerPrefs.GetInt(Prefix + "AnchorMarket", 0),
                PlayerPrefs.GetInt(Prefix + "AnchorArchive", 0),
                PlayerPrefs.GetInt(Prefix + "AnchorFoundry", 0));
            ResourceManager.Instance?.Restore(PlayerPrefs.GetInt(Prefix + "Shards", 0));

            PlayerHealth health = game.Player.GetComponent<PlayerHealth>();
            health.Restore(PlayerPrefs.GetInt(Prefix + "Health", health.MaxHealth));
            game.Player.GetComponent<PhaseShiftSystem>()?.Restore(
                PlayerPrefs.GetInt(Prefix + "PhaseUnlocked", 0) == 1,
                PlayerPrefs.GetFloat(Prefix + "PhaseEnergy", 100f));
            game.Player.GetComponent<PlayerController>()?.Teleport(checkpoint, Quaternion.identity);
            UIController.Instance?.ShowMessage("Продолжение: последний устойчивый отпечаток загружен.", 3f);
            return true;
        }

        public void RespawnPlayer()
        {
            ZeroMinuteGame game = ZeroMinuteGame.Instance;
            if (game?.Player == null) return;
            int health = Mathf.Max(50, PlayerPrefs.GetInt(Prefix + "Health", 70));
            game.Player.GetComponent<PlayerHealth>()?.Respawn(Checkpoint + Vector3.up * 0.1f, health);
        }

        private void LoadCollectedSet()
        {
            collected.Clear();
            string data = PlayerPrefs.GetString(Prefix + "Collected", string.Empty);
            foreach (string id in data.Split(';'))
            {
                if (!string.IsNullOrWhiteSpace(id)) collected.Add(id);
            }
        }

        public static void ResetProgress()
        {
            string[] keys =
            {
                "HasSave", "X", "Y", "Z", "Health", "Shards", "Cores",
                "AnchorMarket", "AnchorArchive", "AnchorFoundry",
                "HealthLevel", "SpeedLevel", "PhaseLevel",
                "PhaseUnlocked", "PhaseEnergy", "Collected", "LoadRequested"
            };
            foreach (string key in keys) PlayerPrefs.DeleteKey(Prefix + key);
            PlayerPrefs.Save();
        }
    }
}
