using UnityEngine;

namespace ZeroMinute
{
    public sealed class Shop : MonoBehaviour
    {
        public static Shop Instance { get; private set; }

        private PlayerStats stats;

        private void Awake()
        {
            Instance = this;
        }

        public void SetCustomer(PlayerStats playerStats)
        {
            stats = playerStats;
        }

        public bool BuyHealth()
        {
            if (stats == null || ResourceManager.Instance == null) return false;
            int cost = stats.HealthCost;
            int before = stats.MaxHealth;
            if (!ResourceManager.Instance.SpendShards(cost)) return FailedPurchase(cost);
            stats.UpgradeHealth();
            SuccessfulPurchase($"ПОКУПКА УСПЕШНА: здоровье {before} → {stats.MaxHealth}.");
            return true;
        }

        public bool BuySpeed()
        {
            if (stats == null || ResourceManager.Instance == null) return false;
            int cost = stats.SpeedCost;
            float beforeWalk = stats.WalkSpeed;
            float beforeSprint = stats.SprintSpeed;
            if (!ResourceManager.Instance.SpendShards(cost)) return FailedPurchase(cost);
            stats.UpgradeSpeed();
            SuccessfulPurchase(
                $"ПОКУПКА УСПЕШНА: скорость {beforeWalk:0.0}/{beforeSprint:0.0} → " +
                $"{stats.WalkSpeed:0.0}/{stats.SprintSpeed:0.0}.");
            return true;
        }

        public bool BuyPhase()
        {
            if (stats == null || ResourceManager.Instance == null) return false;
            int cost = stats.PhaseCost;
            float beforeCapacity = stats.PhaseCapacity;
            float beforeRecharge = stats.PhaseRecharge;
            if (!ResourceManager.Instance.SpendShards(cost)) return FailedPurchase(cost);
            stats.UpgradePhase();
            SuccessfulPurchase(
                $"ПОКУПКА УСПЕШНА: ЭХО {beforeCapacity:0}/+{beforeRecharge:0}/с → " +
                $"{stats.PhaseCapacity:0}/+{stats.PhaseRecharge:0}/с.");
            return true;
        }

        private static bool FailedPurchase(int cost)
        {
            int available = ResourceManager.Instance?.Shards ?? 0;
            UIController.Instance?.ShowShopResult(
                $"ПОКУПКА НЕ ВЫПОЛНЕНА: нужно {cost} осколков, у вас {available}.", false);
            AudioSynth.Play(Vector3.zero, AudioSynth.Tone.Error, 0.35f);
            return false;
        }

        private static void SuccessfulPurchase(string message)
        {
            UIController.Instance?.ShowShopResult(message, true);
            AudioSynth.Play(Vector3.zero, AudioSynth.Tone.Buy, 0.5f);
            SaveSystem.Instance?.SaveCurrentState();
        }
    }
}
