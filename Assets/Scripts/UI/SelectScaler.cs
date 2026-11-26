using UnityEngine;
using UnityEngine.EventSystems;

namespace NinjaThea.UI
{
    // Smoothly grows the element while it is selected (mouse hover selects via ButtonSelector)
    public class SelectScaler : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private float selectedScale = 1.1f;
        [SerializeField] private float duration = 0.12f;

        private Vector3 baseScale;
        private float target = 1f;
        private float current = 1f;

        private void Awake()
        {
            baseScale = transform.localScale;
        }

        private void OnDisable()
        {
            target = current = 1f;
            transform.localScale = baseScale;
        }

        public void OnSelect(BaseEventData eventData) => target = selectedScale;

        public void OnDeselect(BaseEventData eventData) => target = 1f;

        private void Update()
        {
            if (Mathf.Approximately(current, target)) return;

            float speed = Mathf.Abs(selectedScale - 1f) / Mathf.Max(duration, 0.0001f);
            current = Mathf.MoveTowards(current, target, speed * Time.unscaledDeltaTime);
            transform.localScale = baseScale * current;
        }
    }
}
