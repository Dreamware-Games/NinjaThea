using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NinjaThea.UI
{
    // Loops a UI Image through sprite frames on unscaled time (works while paused)
    [RequireComponent(typeof(Image))]
    public class UISpriteAnimator : MonoBehaviour
    {
        [SerializeField] private List<Sprite> sprites;
        [SerializeField] private float frameDuration = 0.08f;

        private Image image;
        private float timer;
        private int frame;

        private void Awake()
        {
            image = GetComponent<Image>();
        }

        private void OnEnable()
        {
            timer = 0f;
            frame = 0;
            if (sprites != null && sprites.Count > 0) image.sprite = sprites[0];
        }

        private void Update()
        {
            if (sprites == null || sprites.Count < 2 || frameDuration <= 0f) return;

            timer += Time.unscaledDeltaTime;
            while (timer >= frameDuration)
            {
                timer -= frameDuration;
                frame = (frame + 1) % sprites.Count;
            }
            image.sprite = sprites[frame];
        }
    }
}
