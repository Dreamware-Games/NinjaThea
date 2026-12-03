using NinjaThea.Managers;
using NinjaThea.Player;
using NinjaThea.Steamworks.NET;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NinjaThea.UI
{
    public class PauseMenu : MonoBehaviour
    {
        public static bool Paused;

        [SerializeField] private GameObject pauseMenu;

        private PlayerLife playerLife;

        private void Start()
        {
            playerLife = FindAnyObjectByType<PlayerLife>();
        }

        // No pausing once the player is dead: the death animation must reach its Restart event
        private bool CanPause => GameManager.Instance.GamePlaying && !StageLoader.Instance.IsLoading && (playerLife == null || !playerLife.IsDead());

        private void OnEnable()
        {
            SteamOverlayMonitor.OnOverlayActiveChanged += HandleOverlayActiveChanged;
        }

        private void OnDisable()
        {
            SteamOverlayMonitor.OnOverlayActiveChanged -= HandleOverlayActiveChanged;
        }

        public void OnPause(InputAction.CallbackContext context)
        {
            // Toggle once per press (started/canceled would toggle again)
            if (!context.performed) return;
            // Unpausing mid-transition would let the run carry on behind the crossfade
            if (StageLoader.Instance.IsLoading) return;
            if (Paused)
            {
                Resume();
                return;
            }
            if (!CanPause) return;
            Pause();
        }

        private void HandleOverlayActiveChanged(bool steamOverlayActive)
        {
            // Only mid-run: pausing during the countdown or stage-end would freeze their coroutines
            if (!Paused && steamOverlayActive && CanPause)
            {
                Pause();
            }
        }

        public void Resume()
        {
            Cursor.visible = false;
            pauseMenu.SetActive(false);
            Time.timeScale = 1f;
            Paused = false;
        }

        private void Pause()
        {
            Cursor.visible = true;
            pauseMenu.SetActive(true);
            Time.timeScale = 0f;
            Paused = true;
        }

        public void MainMenu()
        {
            StageLoader.Instance.LoadStageByIndex(0);
        }

        public void Retry()
        {
            StageLoader.Instance.ReloadCurrentStage();
        }
    }
}
