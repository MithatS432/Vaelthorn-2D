using System.Collections;
using UnityEngine;

namespace Vaelthorn.Game.UI
{
    public sealed class ScreenShake : MonoBehaviour
    {
        [SerializeField] RectTransform[] shaken;
        [SerializeField, Min(0f)] float strength = 15f;
        [SerializeField, Min(0.1f)] float duration = 0.6f;

        public void Play(float power = 1f)
        {
            if (!GameSettings.VisualEffects)
                return;

            StopAllCoroutines();
            StartCoroutine(Shake(strength * power));
        }

        IEnumerator Shake(float distance)
        {
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                float fade = 1f - time / duration;
                MoveTo(Random.insideUnitCircle * (distance * fade * fade));
                yield return null;
            }
            MoveTo(Vector2.zero);
        }

        void MoveTo(Vector2 offset)
        {
            for (int i = 0; i < shaken.Length; i++)
                shaken[i].anchoredPosition = offset;
        }
    }
}
