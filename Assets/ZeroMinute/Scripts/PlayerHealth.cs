using System.Collections;
using UnityEngine;

namespace ZeroMinute
{
    [RequireComponent(typeof(PlayerStats))]
    public sealed class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private float invincibilityDuration = 1.15f;

        private PlayerStats stats;
        private bool invincible;
        private Renderer[] renderers;

        public int CurrentHealth { get; private set; }
        public int MaxHealth => stats != null ? stats.MaxHealth : 100;
        public bool IsDead { get; private set; }

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            renderers = GetComponentsInChildren<Renderer>();
            CurrentHealth = MaxHealth;
        }

        private void Start()
        {
            ApplyStats(false);
        }

        public void ApplyStats(bool healByDifference)
        {
            if (CurrentHealth <= 0) CurrentHealth = MaxHealth;
            else if (healByDifference) CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + 25);
            else CurrentHealth = Mathf.Min(CurrentHealth, MaxHealth);
            UIController.Instance?.SetHealth(CurrentHealth, MaxHealth);
        }

        public void TakeDamage(int amount, Vector3 source)
        {
            if (invincible || IsDead || amount <= 0) return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            UIController.Instance?.SetHealth(CurrentHealth, MaxHealth);
            UIController.Instance?.FlashDamage();
            CameraShake.Instance?.Shake(0.22f, 0.16f);
            AudioSynth.Play(transform.position, AudioSynth.Tone.Damage, 0.55f);

            if (CurrentHealth <= 0)
            {
                Die();
            }
            else
            {
                StartCoroutine(InvincibilityFrames());
            }
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0) return;
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
            UIController.Instance?.SetHealth(CurrentHealth, MaxHealth);
            AudioSynth.Play(transform.position, AudioSynth.Tone.Heal, 0.38f);
        }

        public void Restore(int health)
        {
            IsDead = false;
            invincible = false;
            CurrentHealth = Mathf.Clamp(health, 1, MaxHealth);
            UIController.Instance?.SetHealth(CurrentHealth, MaxHealth);
        }

        private void Die()
        {
            IsDead = true;
            GetComponent<PlayerController>()?.SetMovementEnabled(false);
            ZeroMinuteGame.Instance?.HandlePlayerDeath();
        }

        public void Respawn(Vector3 position, int health)
        {
            IsDead = false;
            StopAllCoroutines();
            invincible = false;
            Restore(health);
            GetComponent<PlayerController>()?.Teleport(position, Quaternion.identity);
            GetComponent<PlayerController>()?.SetMovementEnabled(true);
            StartCoroutine(InvincibilityFrames());
        }

        private IEnumerator InvincibilityFrames()
        {
            invincible = true;
            float end = Time.time + invincibilityDuration;
            while (Time.time < end)
            {
                foreach (Renderer renderer in renderers)
                {
                    if (renderer != null) renderer.enabled = !renderer.enabled;
                }
                yield return new WaitForSeconds(0.08f);
            }

            foreach (Renderer renderer in renderers)
            {
                if (renderer != null) renderer.enabled = true;
            }
            invincible = false;
        }
    }
}
