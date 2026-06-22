using UnityEngine;

namespace ZeroMinute
{
    public sealed class Goal : MonoBehaviour
    {
        public void TryFinish()
        {
            ZeroMinuteGame.Instance?.TryWin();
        }
    }
}
