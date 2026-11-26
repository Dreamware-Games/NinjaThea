using NinjaThea.Managers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NinjaThea.UI
{
    // Self-bootstrapping UI audio: highlight sound when selection moves between buttons, submit sound on click.
    public class UISfx : PersistentSingleton<UISfx>
    {
        private const string HighlightClipPath = "UI/UI Highlight";
        private const string SubmitClipPath = "UI/UI Submit";

        private AudioSource source;
        private AudioClip highlightClip;
        private AudioClip submitClip;

        private GameObject currentSelected;
        private GameObject lastSelected;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            new GameObject("UI Sfx").AddComponent<UISfx>();
        }

        protected override void OnSingletonAwake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.ignoreListenerPause = true;
            source.volume = 0.35f;
            highlightClip = Resources.Load<AudioClip>(HighlightClipPath);
            submitClip = Resources.Load<AudioClip>(SubmitClipPath);
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this) SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var button in root.GetComponentsInChildren<Button>(true))
                    button.onClick.AddListener(Instance.PlaySubmit);
            }
        }

        private void Update()
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null) return;

            var selected = eventSystem.currentSelectedGameObject;
            if (selected == currentSelected) return;

            // Only when moving from one visible button to another: skips default selection
            // on panel/scene switches and the periodic reselect in DefaultButtonHighlighter
            if (selected != null && selected != lastSelected
                && lastSelected != null && lastSelected.activeInHierarchy
                && selected.TryGetComponent(out Selectable selectable) && selectable.IsInteractable())
            {
                PlayHighlight();
            }

            if (selected != null) lastSelected = selected;
            currentSelected = selected;
        }

        public void PlayHighlight() => Play(highlightClip, 0.6f);

        public void PlaySubmit() => Play(submitClip, 1f);

        private void Play(AudioClip clip, float volumeScale)
        {
            if (clip != null) source.PlayOneShot(clip, volumeScale);
        }
    }
}
