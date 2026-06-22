using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ZeroMinute
{
    public sealed class ZeroMinuteGame : MonoBehaviour
    {
        public enum District
        {
            Hub,
            Market,
            Archive,
            Foundry,
            Tower
        }

        public static ZeroMinuteGame Instance { get; private set; }

        private readonly Dictionary<District, HashSet<string>> anchors =
            new Dictionary<District, HashSet<string>>();
        private readonly HashSet<string> collectedCores = new HashSet<string>();

        private float elapsedTime;
        private bool ended;
        private bool inputLocked;
        private bool phaseUnlocked;

        public GameObject Player { get; private set; }
        public int CoreCount { get; private set; }
        public Vector3 StartPosition { get; private set; } = new Vector3(0f, 1.1f, -8f);
        public bool InputLocked => inputLocked || ended;
        public float ElapsedTime => elapsedTime;
        public bool PhaseUnlocked => phaseUnlocked;

        private void Awake()
        {
            Instance = this;
            anchors[District.Market] = new HashSet<string>();
            anchors[District.Archive] = new HashSet<string>();
            anchors[District.Foundry] = new HashSet<string>();
        }

        public void Initialize(GameObject player, Vector3 startPosition)
        {
            Player = player;
            StartPosition = startPosition;
            UIController.Instance?.SetResources(ResourceManager.Instance?.Shards ?? 0, CoreCount);
            UpdateObjective();
        }

        private void Update()
        {
            if (!ended && Time.timeScale > 0f)
            {
                elapsedTime += Time.deltaTime;
                UIController.Instance?.SetTimer(elapsedTime);
            }
        }

        public bool ActivateAnchor(District district, string id)
        {
            if (!anchors.TryGetValue(district, out HashSet<string> set) || string.IsNullOrEmpty(id))
                return false;
            if (!set.Add(id)) return false;

            int count = set.Count;
            UIController.Instance?.ShowMessage($"Якорь «{DistrictName(district)}» синхронизирован ({count}/2).", 2.5f);
            if (count >= 2)
            {
                UIController.Instance?.ShowMessage($"Хранилище района «{DistrictName(district)}» открыто.", 4f);
                CameraShake.Instance?.Shake(0.45f, 0.08f);
            }
            SaveSystem.Instance?.SaveCurrentState();
            UpdateObjective();
            return true;
        }

        public bool IsAnchorActive(District district, string id)
        {
            return anchors.TryGetValue(district, out HashSet<string> set) && set.Contains(id);
        }

        public int GetAnchorCount(District district)
        {
            return anchors.TryGetValue(district, out HashSet<string> set) ? set.Count : 0;
        }

        public int GetAnchorMask(District district)
        {
            if (!anchors.TryGetValue(district, out HashSet<string> set)) return 0;
            int mask = 0;
            if (set.Contains("A")) mask |= 1;
            if (set.Contains("B")) mask |= 2;
            return mask;
        }

        public void CollectCore(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !collectedCores.Add(id)) return;

            CoreCount = Mathf.Clamp(collectedCores.Count, 0, 3);
            UIController.Instance?.SetResources(ResourceManager.Instance?.Shards ?? 0, CoreCount);
            UIController.Instance?.ShowMessage(
                CoreCount < 3
                    ? $"Ядро часов получено ({CoreCount}/3). Квартал вспоминает себя."
                    : "Все ядра собраны. Путь к Башне Нулевой Минуты открыт.", 5f);
            UpdateObjective();
            SaveSystem.Instance?.SaveCurrentState();
        }

        public bool IsCoreCollected(string id)
        {
            return !string.IsNullOrWhiteSpace(id) && collectedCores.Contains(id);
        }

        public void NotifyPhaseUnlocked(bool announce = true)
        {
            phaseUnlocked = true;
            UpdateObjective();

            if (announce)
            {
                UIController.Instance?.ShowMessage(
                    "ЭХО доступно. Теперь активируйте по ДВА якоря в Рынке, Архиве и Литейной. " +
                    "После этого заберите ядра районов.",
                    7f);
            }
        }

        public void RestoreProgress(int cores, int marketMask, int archiveMask, int foundryMask)
        {
            collectedCores.Clear();
            if (SaveSystem.Instance != null)
            {
                if (SaveSystem.Instance.IsCollected("core_market")) collectedCores.Add("core_market");
                if (SaveSystem.Instance.IsCollected("core_archive")) collectedCores.Add("core_archive");
                if (SaveSystem.Instance.IsCollected("core_foundry")) collectedCores.Add("core_foundry");
            }
            CoreCount = Mathf.Clamp(Mathf.Max(cores, collectedCores.Count), 0, 3);
            RestoreAnchorMask(District.Market, marketMask);
            RestoreAnchorMask(District.Archive, archiveMask);
            RestoreAnchorMask(District.Foundry, foundryMask);
            UIController.Instance?.SetResources(ResourceManager.Instance?.Shards ?? 0, CoreCount);
            UpdateObjective();
        }

        private void RestoreAnchorMask(District district, int mask)
        {
            if (!anchors.TryGetValue(district, out HashSet<string> set)) return;
            set.Clear();
            if ((mask & 1) != 0) set.Add("A");
            if ((mask & 2) != 0) set.Add("B");
        }

        public void HandlePlayerDeath()
        {
            if (ended) return;
            inputLocked = true;
            StartCoroutine(DeathRoutine());
        }

        private IEnumerator DeathRoutine()
        {
            UIController.Instance?.ShowGameOver();
            PlayerController.LockCursor(false);
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(1.2f);
        }

        public void Respawn()
        {
            Time.timeScale = 1f;
            UIController.Instance?.HideGameOver();
            SaveSystem.Instance?.RespawnPlayer();
            inputLocked = false;
            PlayerController.LockCursor(true);
        }

        public void SetInputLocked(bool locked)
        {
            inputLocked = locked;
        }

        public void TryWin()
        {
            if (CoreCount < 3)
            {
                UIController.Instance?.ShowMessage($"Башне не хватает ядер: {CoreCount}/3.", 2.5f);
                return;
            }

            ended = true;
            inputLocked = true;
            Time.timeScale = 0f;
            PlayerController.LockCursor(false);
            UIController.Instance?.ShowWin(elapsedTime, ResourceManager.Instance?.Shards ?? 0);
            PlayerPrefs.SetInt("ZM_Completed", 1);
            PlayerPrefs.Save();
        }

        private void UpdateObjective()
        {
            if (UIController.Instance == null) return;

            if (!phaseUnlocked)
            {
                UIController.Instance.SetObjective(
                    "ШАГ 1: идите к вертикальному голубому маяку на площади и нажмите E у терминала\n" +
                    "H — открыть памятку");
                return;
            }

            if (CoreCount >= 3)
            {
                UIController.Instance.SetObjective(
                    "ФИНАЛ: северная печать открыта — идите по центральной дороге на СЕВЕР\n" +
                    "В конце пути войдите в Башню Нулевой Минуты и нажмите E у Сердца башни");
                return;
            }

            string objective =
                "ШАГ 2: следуйте за вертикальными маяками — в каждом районе включите 2 якоря и заберите ядро";
            List<string> status = new List<string>();
            foreach (District district in new[] { District.Market, District.Archive, District.Foundry })
            {
                int count = GetAnchorCount(district);
                string coreId = district switch
                {
                    District.Market => "core_market",
                    District.Archive => "core_archive",
                    _ => "core_foundry"
                };
                status.Add(count >= 2 && !IsCoreCollected(coreId)
                    ? $"{DistrictName(district)}: ЯДРО ОТКРЫТО"
                    : $"{DistrictName(district)} {count}/2");
            }
            UIController.Instance.SetObjective(
                $"{objective}\n{string.Join("  •  ", status)}  •  ядра {CoreCount}/3\n" +
                "Башня — финал: до сбора 3 ядер идти к её метке не нужно");
        }

        public static string DistrictName(District district)
        {
            return district switch
            {
                District.Market => "Рынок",
                District.Archive => "Архив",
                District.Foundry => "Литейная",
                District.Tower => "Башня",
                _ => "Площадь"
            };
        }
    }
}
