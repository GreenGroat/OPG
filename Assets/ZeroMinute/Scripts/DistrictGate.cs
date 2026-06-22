using UnityEngine;

namespace ZeroMinute
{
    public sealed class DistrictGate : MonoBehaviour
    {
        [SerializeField] private ZeroMinuteGame.District district;
        [SerializeField] private int requiredAnchors = 2;
        [SerializeField] private bool requireCores;
        [SerializeField] private int requiredCores = 3;

        private bool opened;
        private Vector3 closedScale;

        public bool IsOpen => opened;
        public bool RequiresCores => requireCores;

        public void Configure(ZeroMinuteGame.District targetDistrict, int anchors = 2)
        {
            district = targetDistrict;
            requiredAnchors = anchors;
            requireCores = false;
        }

        public void ConfigureCoreGate(int cores)
        {
            requireCores = true;
            requiredCores = cores;
        }

        private void Start()
        {
            closedScale = transform.localScale;
        }

        private void Update()
        {
            if (opened || ZeroMinuteGame.Instance == null) return;
            bool shouldOpen = requireCores
                ? ZeroMinuteGame.Instance.CoreCount >= requiredCores
                : ZeroMinuteGame.Instance.GetAnchorCount(district) >= requiredAnchors;
            if (!shouldOpen) return;

            opened = true;
            Collider collider = GetComponent<Collider>();
            if (collider != null) collider.enabled = false;
            AudioSynth.Play(transform.position, AudioSynth.Tone.Gate, 0.6f);
        }

        private void LateUpdate()
        {
            if (!opened) return;
            transform.localScale = Vector3.Lerp(transform.localScale,
                new Vector3(closedScale.x, 0.03f, closedScale.z), Time.deltaTime * 2.8f);
        }
    }
}
