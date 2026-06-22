using System.Collections;
using UnityEngine;

namespace ZeroMinute
{
    public sealed class Pickup : MonoBehaviour
    {
        public enum PickupType
        {
            TimeShard,
            ClockCore,
            Medkit
        }

        [SerializeField] private PickupType type;
        [SerializeField] private int value = 1;
        [SerializeField] private string persistentId;
        [SerializeField] private float rotateSpeed = 75f;

        private Vector3 startPosition;
        private bool collected;

        public void Configure(PickupType pickupType, int pickupValue, string id)
        {
            type = pickupType;
            value = pickupValue;
            persistentId = id;
        }

        private void Start()
        {
            startPosition = transform.position;
            if (!string.IsNullOrEmpty(persistentId) && SaveSystem.Instance != null &&
                SaveSystem.Instance.IsCollected(persistentId))
            {
                gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
            transform.position = startPosition + Vector3.up * (Mathf.Sin(Time.time * 2.2f + transform.GetInstanceID()) * 0.18f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (collected || !other.CompareTag("Player")) return;
            collected = true;

            if (!string.IsNullOrEmpty(persistentId))
            {
                SaveSystem.Instance?.MarkCollected(persistentId);
            }

            switch (type)
            {
                case PickupType.TimeShard:
                    ResourceManager.Instance?.AddShards(value);
                    UIController.Instance?.ShowFloating($"+{value} осколок", new Color(1f, 0.77f, 0.24f));
                    AudioSynth.Play(transform.position, AudioSynth.Tone.Pickup, 0.34f);
                    break;

                case PickupType.ClockCore:
                    ZeroMinuteGame.Instance?.CollectCore(persistentId);
                    UIController.Instance?.ShowFloating("ЯДРО ЧАСОВ ВОССТАНОВЛЕНО", new Color(0.25f, 0.95f, 1f));
                    AudioSynth.Play(transform.position, AudioSynth.Tone.Core, 0.85f);
                    CameraShake.Instance?.Shake(0.5f, 0.1f);
                    break;

                case PickupType.Medkit:
                    other.GetComponent<PlayerHealth>()?.Heal(value);
                    UIController.Instance?.ShowFloating($"+{value} здоровье", new Color(0.3f, 1f, 0.55f));
                    break;
            }

            StartCoroutine(CollectEffect());
        }

        private IEnumerator CollectEffect()
        {
            Collider ownCollider = GetComponent<Collider>();
            if (ownCollider != null) ownCollider.enabled = false;
            Vector3 initialScale = transform.localScale;
            float elapsed = 0f;
            while (elapsed < 0.28f)
            {
                elapsed += Time.deltaTime;
                transform.localScale = Vector3.Lerp(initialScale, Vector3.zero, elapsed / 0.28f);
                transform.position += Vector3.up * 2.5f * Time.deltaTime;
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
