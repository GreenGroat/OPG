using UnityEngine;

namespace ZeroMinute
{
    public sealed class StoryTrigger : MonoBehaviour
    {
        [TextArea] [SerializeField] private string message;
        [SerializeField] private float duration = 4f;
        [SerializeField] private bool oneShot = true;
        private bool shown;

        public void Configure(string text, float showDuration = 4f)
        {
            message = text;
            duration = showDuration;
        }

        private void OnTriggerEnter(Collider other)
        {
            if ((shown && oneShot) || !other.CompareTag("Player")) return;
            shown = true;
            UIController.Instance?.ShowMessage(message, duration);
        }
    }
}
