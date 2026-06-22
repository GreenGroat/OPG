using System.Collections;
using UnityEngine;

namespace ZeroMinute
{
    public sealed class CameraShake : MonoBehaviour
    {
        public static CameraShake Instance { get; private set; }

        private Vector3 basePosition;
        private Coroutine routine;
        private bool configured;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            ConfigureBasePosition();
        }

        public void ConfigureBasePosition()
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }

            basePosition = transform.localPosition;
            configured = true;
        }

        public void Shake(float duration, float magnitude)
        {
            if (!configured)
            {
                ConfigureBasePosition();
            }
            else if (routine != null)
            {
                StopCoroutine(routine);
                transform.localPosition = basePosition;
            }

            routine = StartCoroutine(ShakeRoutine(duration, magnitude));
        }

        private IEnumerator ShakeRoutine(float duration, float magnitude)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float fade = 1f - elapsed / duration;
                transform.localPosition = basePosition + UnityEngine.Random.insideUnitSphere * magnitude * fade;
                yield return null;
            }
            transform.localPosition = basePosition;
            routine = null;
        }

        private void OnDisable()
        {
            if (configured)
            {
                transform.localPosition = basePosition;
            }
        }
    }
}
