using System;
using UnityEngine;

namespace ZeroMinute
{
    [RequireComponent(typeof(PlayerStats))]
    public sealed class PhaseShiftSystem : MonoBehaviour
    {
        public static event Action<bool> PhaseChanged;

        private PlayerStats stats;
        private float energy;
        private float pulseCooldown;
        private bool explainedFirstShift;

        public bool EchoPhase { get; private set; }
        public bool Unlocked { get; private set; }
        public float Energy => energy;
        public float Capacity => stats != null ? stats.PhaseCapacity : 100f;

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            energy = Capacity;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || ZeroMinuteGame.Instance == null || ZeroMinuteGame.Instance.InputLocked)
                return;

            pulseCooldown -= Time.deltaTime;

            if (Unlocked && Input.GetKeyDown(KeyCode.Q))
            {
                TogglePhase();
            }

            if (Unlocked && Input.GetKeyDown(KeyCode.F))
            {
                TemporalPulse();
            }

            if (EchoPhase)
            {
                energy -= 8.5f * Time.deltaTime;
                if (energy <= 0f)
                {
                    energy = 0f;
                    SetPhase(false);
                    UIController.Instance?.ShowMessage("Эхо рассеялось. Дайте контуру восстановиться.", 2.4f);
                }
            }
            else
            {
                energy = Mathf.Min(Capacity, energy + stats.PhaseRecharge * Time.deltaTime);
            }

            UIController.Instance?.SetPhase(energy, Capacity, EchoPhase, Unlocked);
        }

        public void Unlock()
        {
            if (Unlocked) return;
            Unlocked = true;
            energy = Capacity;
            ZeroMinuteGame.Instance?.NotifyPhaseUnlocked(false);
            UIController.Instance?.ShowMessage(
                "Контур ЭХО восстановлен. Q меняет слой, F оглушает Смотрителей. " +
                "Теперь активируйте по ДВА якоря в каждом из трёх районов.",
                7f);
            AudioSynth.Play(transform.position, AudioSynth.Tone.Unlock, 0.7f);
        }

        public void ApplyStats(bool refill)
        {
            energy = refill ? Capacity : Mathf.Min(energy <= 0f ? Capacity : energy, Capacity);
            UIController.Instance?.SetPhase(energy, Capacity, EchoPhase, Unlocked);
        }

        public void Restore(bool unlocked, float savedEnergy)
        {
            Unlocked = unlocked;
            energy = Mathf.Clamp(savedEnergy, 0f, Capacity);
            SetPhase(false);
            if (unlocked)
            {
                ZeroMinuteGame.Instance?.NotifyPhaseUnlocked(false);
            }
        }

        public void ForcePhaseForTesting(bool echo)
        {
            if (!Unlocked) Unlock();
            SetPhase(echo);
        }

        private void TogglePhase()
        {
            if (!EchoPhase && energy < 12f)
            {
                UIController.Instance?.ShowMessage("Недостаточно энергии ЭХО.", 1.5f);
                return;
            }
            SetPhase(!EchoPhase);
        }

        private void SetPhase(bool echo)
        {
            EchoPhase = echo;
            PhaseChanged?.Invoke(EchoPhase);
            RenderSettings.fogColor = EchoPhase
                ? new Color(0.02f, 0.08f, 0.13f)
                : new Color(0.08f, 0.055f, 0.075f);
            AudioSynth.Play(transform.position, EchoPhase ? AudioSynth.Tone.PhaseIn : AudioSynth.Tone.PhaseOut, 0.5f);
            CameraShake.Instance?.Shake(0.12f, 0.08f);

            UIController.Instance?.ShowMessage(
                EchoPhase
                    ? "СЛОЙ ЭХО: голубые объекты теперь МАТЕРИАЛЬНЫ. Белые преграды исчезли."
                    : "НАСТОЯЩЕЕ: белые объекты МАТЕРИАЛЬНЫ. Голубые преграды исчезли.",
                explainedFirstShift ? 2.5f : 5f);
            explainedFirstShift = true;
        }

        private void TemporalPulse()
        {
            if (pulseCooldown > 0f || energy < 24f) return;
            pulseCooldown = 3.5f;
            energy -= 24f;
            Collider[] hits = Physics.OverlapSphere(transform.position, 8f);
            int stunned = 0;
            foreach (Collider hit in hits)
            {
                if (hit.TryGetComponent(out EnemyAI enemy))
                {
                    enemy.Stun(4.5f);
                    stunned++;
                }
            }
            AudioSynth.Play(transform.position, AudioSynth.Tone.Pulse, 0.75f);
            CameraShake.Instance?.Shake(0.3f, 0.12f);
            UIController.Instance?.ShowMessage(stunned > 0
                ? $"Импульс: остановлено Смотрителей — {stunned}."
                : "Импульс ушёл в пустоту.", 1.7f);
        }
    }
}
