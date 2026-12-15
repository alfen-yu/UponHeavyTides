using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace UponHeavyTides.Notebook
{
    public class SketchView : MonoBehaviour
    {
        [SerializeField] private Image[] layers;
        [SerializeField] private float drawDuration = 1.2f;

        private Coroutine[] running;

        private void Awake() { running = new Coroutine[layers.Length]; }

        public void ShowLayer(int index, Clue clue, bool collected, int views, float delay)
        {
            if (index < 0 || index >= layers.Length) return;

            var layer = layers[index];
            if (running[index] != null) StopCoroutine(running[index]);

            var sprite = clue != null ? clue.SketchPiece : null;
            if (!collected || sprite == null)
            {
                layer.enabled = false;
                return;
            }

            layer.sprite = sprite;
            layer.enabled = true;

            if (views == 0)
            {
                layer.fillAmount = 0f;
                running[index] = StartCoroutine(Draw(layer, delay));
            }
            else
            {
                layer.fillAmount = 1f;
            }
        }

        private IEnumerator Draw(Image layer, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);

            float t = 0f;
            while (t < drawDuration)
            {
                t += Time.unscaledDeltaTime;
                layer.fillAmount = Mathf.Clamp01(t / drawDuration);
                yield return null;
            }
            layer.fillAmount = 1f;
        }
    }
}
