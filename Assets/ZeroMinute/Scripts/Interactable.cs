using UnityEngine;

namespace ZeroMinute
{
    public sealed class Interactable : MonoBehaviour
    {
        public enum InteractionType
        {
            UnlockPhase,
            Anchor,
            Shop,
            Goal,
            Lore
        }

        [SerializeField] private InteractionType type;
        [SerializeField] private string prompt = "взаимодействовать";
        [SerializeField] private string id;
        [SerializeField] private ZeroMinuteGame.District district;
        [TextArea] [SerializeField] private string loreText;

        private Renderer targetRenderer;

        public bool Enabled { get; private set; } = true;
        public string Prompt => prompt;

        public void Configure(InteractionType interactionType, string interactionPrompt, string interactionId = "",
            ZeroMinuteGame.District targetDistrict = ZeroMinuteGame.District.Hub, string text = "")
        {
            type = interactionType;
            prompt = interactionPrompt;
            id = interactionId;
            district = targetDistrict;
            loreText = text;
        }

        private void Start()
        {
            targetRenderer = GetComponent<Renderer>();
            if (type == InteractionType.Anchor && ZeroMinuteGame.Instance != null &&
                ZeroMinuteGame.Instance.IsAnchorActive(district, id))
            {
                SetActivatedVisual();
            }
        }

        public void Interact(PlayerController player)
        {
            if (!Enabled) return;

            switch (type)
            {
                case InteractionType.UnlockPhase:
                    player.GetComponent<PhaseShiftSystem>()?.Unlock();
                    SetActivatedVisual();
                    break;

                case InteractionType.Anchor:
                    if (ZeroMinuteGame.Instance != null && ZeroMinuteGame.Instance.ActivateAnchor(district, id))
                    {
                        SetActivatedVisual();
                        AudioSynth.Play(transform.position, AudioSynth.Tone.Anchor, 0.62f);
                    }
                    break;

                case InteractionType.Shop:
                    UIController.Instance?.ShowShop(player.GetComponent<PlayerStats>());
                    break;

                case InteractionType.Goal:
                    GetComponent<Goal>()?.TryFinish();
                    break;

                case InteractionType.Lore:
                    UIController.Instance?.ShowMessage(loreText, 6f);
                    AudioSynth.Play(transform.position, AudioSynth.Tone.Lore, 0.3f);
                    break;
            }
        }

        private void SetActivatedVisual()
        {
            Enabled = type == InteractionType.Shop || type == InteractionType.Goal || type == InteractionType.Lore;
            if (targetRenderer != null && targetRenderer.material != null)
            {
                targetRenderer.material.color = new Color(0.22f, 1f, 0.76f);
                targetRenderer.material.EnableKeyword("_EMISSION");
                targetRenderer.material.SetColor("_EmissionColor", new Color(0.1f, 0.75f, 0.6f) * 2.5f);
            }
        }
    }
}
