using UnityEngine;

namespace ZeroMinute
{
    public sealed class PhaseObject : MonoBehaviour
    {
        [SerializeField] private bool existsInEcho = true;

        private Renderer[] renderers;
        private Collider[] colliders;

        public bool ExistsInEcho => existsInEcho;
        public bool IsMaterial
        {
            get
            {
                if (colliders == null) return false;
                foreach (Collider collider in colliders)
                {
                    if (collider != null && !collider.isTrigger && collider.enabled) return true;
                }
                return false;
            }
        }

        public void Configure(bool echo)
        {
            existsInEcho = echo;
            PhaseShiftSystem system = FindFirstObjectByType<PhaseShiftSystem>();
            ApplyPhase(system != null && system.EchoPhase);
        }

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            colliders = GetComponentsInChildren<Collider>();
        }

        private void OnEnable()
        {
            PhaseShiftSystem.PhaseChanged += ApplyPhase;
            ApplyPhase(false);
        }

        private void OnDisable()
        {
            PhaseShiftSystem.PhaseChanged -= ApplyPhase;
        }

        private void ApplyPhase(bool echo)
        {
            bool active = echo == existsInEcho;
            foreach (Renderer renderer in renderers)
            {
                if (renderer != null) renderer.enabled = active;
            }
            foreach (Collider collider in colliders)
            {
                if (collider != null && !collider.isTrigger) collider.enabled = active;
            }
        }
    }
}
