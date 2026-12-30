using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vaelthorn.Game.UI
{
    public sealed class ScoreCounter : MonoBehaviour
    {
        const float RiseTime = 0.26f;
        const float HoldTime = 0.5f;
        const float DropTime = 0.2f;
        const float RollTime = 0.45f;
        const float ImpactTime = HoldTime + DropTime;
        const float FlashTime = 0.55f;
        const int SparkCount = 18;

        static readonly Color GainColor = new(1f, 0.86f, 0.4f);
        static readonly Color LossColor = new(1f, 0.38f, 0.32f);

        [Header("Parts")]
        [SerializeField] TMP_Text value;
        [SerializeField] UiMotion valueMotion;
        [Tooltip("The change, such as +5. It rises over the score and then drops onto it.")]
        [SerializeField] TMP_Text change;
        [SerializeField] UiMotion changeMotion;
        [SerializeField] UiMotion flash;
        [SerializeField] Image flashImage;

        [Header("Feel")]
        [Tooltip("Where the change hangs before it drops, from the middle of the score.")]
        [SerializeField] Vector2 changeOffset = new(0f, 58f);
        [Tooltip("Lets the total wait for the row that feeds it.")]
        [SerializeField, Min(0f)] float delay;

        [Header("Effects")]
        [SerializeField] ParticleSystem sparks;
        [SerializeField] AudioSource sound;
        [SerializeField] AudioClip gainSound;
        [SerializeField] AudioClip lossSound;

        int shown = int.MinValue;
        int from;
        int target;
        float time;
        bool dropped;
        bool struck;

        void Awake() => enabled = false;

        public void Snap(int score)
        {
            enabled = false;
            target = score;
            Write(score);
            valueMotion.Snap(Vector2.zero, 1f, 1f);
            changeMotion.Snap(changeOffset, 1f, 0f);
            flash.Snap(Vector2.zero, 1f, 0f);
        }

        public void CountTo(int score)
        {
            if (score == target)
                return;

            target = score;
            from = shown;
            time = -delay;
            dropped = false;
            struck = false;
            enabled = true;

            bool gained = target > from;
            change.color = gained ? GainColor : LossColor;
            change.SetText(gained ? "+{0}" : "{0}", target - from);
            changeMotion.Snap(changeOffset * 0.5f, 0.5f, 0f);
            changeMotion.To(changeOffset, 1.2f, 1f, RiseTime, delay, Ease.OutBack);
        }

        void Update()
        {
            time += Time.deltaTime;
            if (!dropped && time >= HoldTime)
            {
                dropped = true;
                changeMotion.To(Vector2.zero, 0.75f, 0f, DropTime, 0f, Ease.InCubic);
            }

            if (time < ImpactTime)
                return;
            if (!struck)
                Strike();

            float roll = Mathf.Min(1f, (time - ImpactTime) / RollTime);
            Write(Mathf.RoundToInt(Mathf.Lerp(from, target, Ease.OutCubic(roll))));
            if (roll >= 1f)
                enabled = false;
        }

        void Strike()
        {
            struck = true;
            bool gained = target > from;
            Color color = gained ? GainColor : LossColor;

            sound.PlayOneShot(gained ? gainSound : lossSound);
            valueMotion.Snap(Vector2.zero, 1.45f, 1f);
            valueMotion.To(Vector2.zero, 1f, 1f, RollTime);
            flashImage.color = color;
            flash.Snap(Vector2.zero, 0.7f, 1f);
            flash.To(Vector2.zero, 1.6f, 0f, FlashTime);

            if (!GameSettings.VisualEffects)
                return;

            sparks.transform.position = transform.position;
            ParticleSystem.MainModule main = sparks.main;
            main.startColor = color;
            sparks.Emit(SparkCount);
        }

        void Write(int score)
        {
            if (score == shown)
                return;

            shown = score;
            value.SetText("{0}", score);
        }
    }
}
