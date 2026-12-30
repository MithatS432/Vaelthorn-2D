using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Vaelthorn.Game.UI
{
    /// <summary>
    /// Black cover that survives a scene change, so the fade and the last sound are not cut off.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class SceneFader : MonoBehaviour
    {
        [Header("Sound")]
        [Tooltip("Lives on the cover, so the last sound is not cut off by a scene change.")]
        [SerializeField] AudioSource sound;

        CanvasGroup cover;

        void Awake()
        {
            cover = GetComponent<CanvasGroup>();
            cover.alpha = 1f;
        }

        public void PlaySound(AudioClip clip, float volume = 1f) => sound.PlayOneShot(clip, volume);

        public void FadeIn(float duration) => StartCoroutine(Fade(0f, duration));

        public void LoadScene(string sceneName) => StartCoroutine(Load(sceneName));

        IEnumerator Load(string sceneName)
        {
            DontDestroyOnLoad(gameObject);
            cover.blocksRaycasts = true;
            yield return Fade(1f, 0.7f);
            yield return SceneManager.LoadSceneAsync(sceneName);
            cover.blocksRaycasts = false;
            yield return Fade(0f, 0.8f);
            yield return new WaitWhile(() => sound.isPlaying);
            Destroy(gameObject);
        }

        IEnumerator Fade(float target, float duration)
        {
            float from = cover.alpha;
            for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                cover.alpha = Mathf.Lerp(from, target, Ease.InOut(time / duration));
                yield return null;
            }
            cover.alpha = target;
        }
    }
}
