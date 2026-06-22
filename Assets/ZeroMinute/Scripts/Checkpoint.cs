using UnityEngine;

namespace ZeroMinute
{
    public sealed class Checkpoint : MonoBehaviour
    {
        [SerializeField] private string checkpointName = "Отпечаток";
        private bool activated;

        public void Configure(string title)
        {
            checkpointName = title;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (activated || !other.CompareTag("Player")) return;
            activated = true;
            SaveSystem.Instance?.SetCheckpoint(transform.position + transform.forward * 2.2f + Vector3.up * 0.2f);
            UIController.Instance?.ShowMessage($"Чекпоинт: {checkpointName}.", 2.3f);
            AudioSynth.Play(transform.position, AudioSynth.Tone.Checkpoint, 0.7f);
            Renderer renderer = GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = new Color(0.2f, 1f, 0.65f);
                renderer.material.EnableKeyword("_EMISSION");
                renderer.material.SetColor("_EmissionColor", new Color(0.1f, 0.8f, 0.4f) * 3f);
            }
        }
    }
}
