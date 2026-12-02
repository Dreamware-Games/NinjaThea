using System.Collections;
using NinjaThea.Util;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NinjaThea.GameElements
{
    public class Tutorial : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI tutorialText;
        [Tooltip("Optional, e.g. \"Player/Jump\". The text's {0} is replaced with the action's input icons.")]
        [SerializeField] private string actionName;

        private const string NarrowSpace = "<size=40%> </size>";

        private bool shown;
        private string textTemplate;
        private InputAction action;

        private void Awake()
        {
            tutorialText.gameObject.SetActive(false);
            textTemplate = tutorialText.text;
        }

        private void Start()
        {
            if (string.IsNullOrEmpty(actionName)) return;
            PlayerInput playerInput = FindAnyObjectByType<PlayerInput>();
            action = playerInput != null ? playerInput.actions.FindAction(actionName) : null;
            if (action == null)
                Debug.LogWarning($"Tutorial: action '{actionName}' not found", this);
            else
                InputIcons.OnInputDeviceChanged += RefreshText;
            RefreshText();
        }

        private void RefreshText()
        {
            if (tutorialText == null) return;
            // Default when nothing resolves: the action's name, e.g. "Player/Jump" -> "Jump"
            string fallback = InputIcons.Bold(actionName.Substring(actionName.LastIndexOf('/') + 1));
            string icons = InputIcons.GetActionText(action, fallback);
            // Narrower (still breakable) spaces around the icons
            tutorialText.text = textTemplate
                .Replace(" {0}", NarrowSpace + "{0}")
                .Replace("{0} ", "{0}" + NarrowSpace)
                .Replace("{0}", icons);
        }

        private void OnTriggerEnter2D(Collider2D coll)
        {
            if (shown || !coll.gameObject.CompareTag("Player")) return;
            shown = true;
            tutorialText.gameObject.SetActive(true);
            StartCoroutine(CountDownAndDestroy());
        }

        IEnumerator CountDownAndDestroy()
        {
            yield return new WaitForSeconds(3f);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            InputIcons.OnInputDeviceChanged -= RefreshText;
        }

    }
}
