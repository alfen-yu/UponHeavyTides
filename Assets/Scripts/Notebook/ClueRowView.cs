using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UponHeavyTides.Notebook
{
    public class ClueRowView : MonoBehaviour
    {
        [SerializeField] private Image box;
        [SerializeField] private Image cross;
        [SerializeField] private Image strike;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text description;
        [SerializeField] private Sprite emptyBox;
        [SerializeField] private Sprite lockedBox;
        [SerializeField] private float titleCharsPerSecond = 22f;
        [SerializeField] private float descriptionCharsPerSecond = 60f;

        private const string LockedText = "? ? ? ? ? ? ?";
        private const float DoneAlpha = 0.6f;

        public void Show(Clue clue, bool collected, int views, float delay)
        {
            StopAllCoroutines();

            if (!collected)
            {
                ShowLocked();
                return;
            }

            box.sprite = emptyBox;
            title.text = clue.Title;
            description.text = clue.Description;
            description.gameObject.SetActive(true);
            title.ForceMeshUpdate();
            FitStrike();

            if (views == 0) StartCoroutine(WriteIn(delay));
            else if (views == 1) StartCoroutine(CrossOff(delay));
            else ShowDone();
        }

        private void ShowLocked()
        {
            box.sprite = lockedBox;
            cross.enabled = false;
            strike.enabled = false;
            title.text = LockedText;
            title.maxVisibleCharacters = 9999;
            title.alpha = 0.4f;
            description.gameObject.SetActive(false);
        }

        private void ShowDone()
        {
            title.maxVisibleCharacters = 9999;
            description.maxVisibleCharacters = 9999;
            title.alpha = DoneAlpha;
            description.alpha = DoneAlpha;
            SetFill(cross, 1f);
            SetFill(strike, 1f);
        }

        private IEnumerator WriteIn(float delay)
        {
            SetFill(cross, 0f);
            SetFill(strike, 0f);
            title.alpha = 1f;
            description.alpha = 1f;
            title.maxVisibleCharacters = 0;
            description.maxVisibleCharacters = 0;

            yield return new WaitForSecondsRealtime(delay);

            yield return Type(title, titleCharsPerSecond);
            yield return Type(description, descriptionCharsPerSecond);
        }

        private IEnumerator CrossOff(float delay)
        {
            title.maxVisibleCharacters = 9999;
            description.maxVisibleCharacters = 9999;
            title.alpha = 1f;
            description.alpha = 1f;
            SetFill(cross, 0f);
            SetFill(strike, 0f);

            yield return new WaitForSecondsRealtime(delay);

            yield return Fill(cross, 0.35f);
            yield return Fill(strike, 0.5f);
            title.alpha = DoneAlpha;
            description.alpha = DoneAlpha;
        }

        private IEnumerator Type(TMP_Text text, float charsPerSecond)
        {
            text.ForceMeshUpdate();
            int total = text.textInfo.characterCount;
            float elapsed = 0f;
            while (text.maxVisibleCharacters < total)
            {
                elapsed += Time.unscaledDeltaTime;
                text.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(elapsed * charsPerSecond));
                yield return null;
            }
            text.maxVisibleCharacters = 9999;
        }

        private IEnumerator Fill(Image image, float duration)
        {
            image.enabled = true;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                image.fillAmount = Mathf.Clamp01(t / duration);
                yield return null;
            }
            image.fillAmount = 1f;
        }

        private void SetFill(Image image, float amount)
        {
            image.enabled = amount > 0f;
            image.fillAmount = amount;
        }

        private void FitStrike()
        {
            var rt = strike.rectTransform;
            rt.sizeDelta = new Vector2(title.preferredWidth + 12f, rt.sizeDelta.y);
        }
    }
}
