using System.Collections;
using NinjaThea.Managers;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NinjaThea.UI
{
    public class StageLoader : Singleton<StageLoader>
    {
        private static readonly int CrossfadeHash = Animator.StringToHash("Crossfade");

        [SerializeField] private Animator crossfadeAnimator;
        [SerializeField] private float transitionTime = 2f;

        public bool IsLoading { get; private set; }

        private void Start()
        {
            Time.timeScale = 1f;
            PauseMenu.Paused = false;
        }

        public void LoadNextStage()
        {
            StartCoroutine(LoadByIndex(SceneManager.GetActiveScene().buildIndex + 1));
        }

        public void ReloadCurrentStage()
        {
            StartCoroutine(LoadByIndex(SceneManager.GetActiveScene().buildIndex));
        }

        public void LoadStageByIndex(int sceneIndex)
        {
            StartCoroutine(LoadByIndex(sceneIndex));
        }

        private IEnumerator LoadByIndex(int sceneIndex)
        {
            // One load at a time (e.g. Retry clicked twice, or Retry during the death restart)
            if (IsLoading) yield break;
            IsLoading = true;
            crossfadeAnimator.SetTrigger(CrossfadeHash);
            yield return new WaitForSecondsRealtime(transitionTime);
            SceneManager.LoadScene(sceneIndex);
        }
    }
}
