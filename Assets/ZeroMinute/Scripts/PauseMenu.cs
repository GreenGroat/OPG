using UnityEngine;
using UnityEngine.SceneManagement;

namespace ZeroMinute
{
    public sealed class PauseMenu : MonoBehaviour
    {
        private bool paused;

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (UIController.Instance != null && UIController.Instance.ShopOpen)
            {
                UIController.Instance.HideShop();
                return;
            }

            if (paused) Resume();
            else Pause();
        }

        public void Pause()
        {
            if (paused) return;
            paused = true;
            Time.timeScale = 0f;
            UIController.Instance?.ShowPause();
            ZeroMinuteGame.Instance?.SetInputLocked(true);
            PlayerController.LockCursor(false);
        }

        public void Resume()
        {
            paused = false;
            Time.timeScale = 1f;
            UIController.Instance?.HidePause();
            ZeroMinuteGame.Instance?.SetInputLocked(false);
            PlayerController.LockCursor(true);
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void MainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }
    }
}
