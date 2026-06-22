using UnityEngine;

namespace ZeroMinute
{
    public sealed class PlayerStats : MonoBehaviour
    {
        public int HealthLevel { get; private set; }
        public int SpeedLevel { get; private set; }
        public int PhaseLevel { get; private set; }

        public float WalkSpeed => 4.3f + SpeedLevel * 0.8f;
        public float SprintSpeed => 6.6f + SpeedLevel * 1.0f;
        public int MaxHealth => 100 + HealthLevel * 25;
        public float PhaseCapacity => 100f + PhaseLevel * 30f;
        public float PhaseRecharge => 13f + PhaseLevel * 5f;

        public int HealthCost => 6 + HealthLevel * 8;
        public int SpeedCost => 5 + SpeedLevel * 7;
        public int PhaseCost => 7 + PhaseLevel * 7;

        public void UpgradeHealth()
        {
            HealthLevel++;
            GetComponent<PlayerHealth>()?.ApplyStats(true);
        }

        public void UpgradeSpeed()
        {
            SpeedLevel++;
        }

        public void UpgradePhase()
        {
            PhaseLevel++;
            GetComponent<PhaseShiftSystem>()?.ApplyStats(true);
        }

        public void RestoreLevels(int health, int speed, int phase)
        {
            HealthLevel = Mathf.Max(0, health);
            SpeedLevel = Mathf.Max(0, speed);
            PhaseLevel = Mathf.Max(0, phase);
            GetComponent<PlayerHealth>()?.ApplyStats(false);
            GetComponent<PhaseShiftSystem>()?.ApplyStats(false);
        }
    }
}
