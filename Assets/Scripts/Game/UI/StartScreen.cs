using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Vaelthorn.Rules;

namespace Vaelthorn.Game.UI
{
    public sealed class StartScreen : MonoBehaviour
    {
        enum Step { Kingdom, Rival, Difficulty }

        [Serializable]
        struct DifficultyChoice
        {
            public Difficulty value;
            public Sprite medallion;
            [TextArea] public string description;
        }

        const float BannerStagger = 0.09f;
        const float ClashDelay = 0.45f;
        const float ClashFall = 0.22f;
        const float CompactBannerScale = 0.66f;
        const float HoverVolume = 0.35f;
        const float DoubleClickGuard = 0.35f;

        static readonly Vector2 AboveScreen = new(0f, 900f);
        static readonly Vector2 CompactBannerOffset = new(0f, -55f);
        static readonly Color ReadyText = new(1f, 0.93f, 0.78f);
        static readonly Color WaitingText = new(0.62f, 0.61f, 0.66f);

        [Header("Content")]
        [Tooltip("In the order of the banners, from left to right.")]
        [SerializeField] KingdomData[] kingdoms;
        [SerializeField] DifficultyChoice[] difficulties;
        [Tooltip("Has to be in the build scene list.")]
        [SerializeField] string matchScene = "GameScene";

        [Header("Titles")]
        [SerializeField] UiMotion gameName;
        [SerializeField] UiMotion titlePlate;
        [SerializeField] TMP_Text title;

        [Header("Kingdoms")]
        [SerializeField] UiMotion bannerRow;
        [SerializeField] ChoiceButton[] banners;
        [SerializeField] UiMotion playstyleRow;
        [SerializeField] TMP_Text[] playstyles;

        [Header("Rulers")]
        [SerializeField] RulerPanel playerPanel;
        [SerializeField] RulerPanel rivalPanel;
        [SerializeField] Button changeKingdom;
        [SerializeField] Button changeRival;

        [Header("Difficulty")]
        [SerializeField] UiMotion versus;
        [SerializeField] ChoiceButton[] medallions;
        [SerializeField] UiMotion difficultyRow;
        [SerializeField] TMP_Text difficultyText;

        [Header("Start Button")]
        [SerializeField] UiMotion startMotion;
        [SerializeField] Button startButton;
        [SerializeField] TMP_Text startLabel;

        [Header("Effects")]
        [Tooltip("Moved by the screen shake.")]
        [SerializeField] RectTransform shakeRoot;
        [SerializeField] UiMotion clashFlash;
        [SerializeField] ParticleSystem embers;
        [SerializeField] ParticleSystem sparks;

        [Header("Scene")]
        [SerializeField] SceneFader fader;
        [SerializeField] InputSystemUIInputModule input;

        [Header("Sound")]
        [SerializeField] AudioSource music;
        [SerializeField, Range(0f, 1f)] float musicVolume = 0.5f;
        [SerializeField] AudioClip hoverSound;
        [SerializeField] AudioClip chooseSound;
        [SerializeField] AudioClip bannerSound;
        [SerializeField] AudioClip clashSound;
        [SerializeField] AudioClip startSound;

        readonly List<Coroutine> cues = new();
        Step step;
        int kingdom = -1;
        int rival = -1;
        int difficulty = -1;
        int describedDifficulty = -1;
        bool starting;
        float acceptChoicesAt;

        void OnEnable()
        {
            GameSettings.Changed += ApplyVisualEffects;
            ApplyVisualEffects();
        }

        void OnDisable() => GameSettings.Changed -= ApplyVisualEffects;

        void ApplyVisualEffects() => embers.gameObject.SetActive(GameSettings.VisualEffects);

        void Start()
        {
            for (int i = 0; i < banners.Length; i++)
            {
                int index = i;
                KingdomData data = kingdoms[i];
                banners[i].Bind(data.Banner, data.ShortName, data.Accent);
                banners[i].HoverChanged += _ => OnBannerHoverChanged(index);
                banners[i].Chosen += _ => OnBannerChosen(index);
                banners[i].Motion.Snap(AboveScreen, 1f, 0f);
                playstyles[i].text = data.Playstyle;
            }

            for (int i = 0; i < medallions.Length; i++)
            {
                int index = i;
                medallions[i].Bind(difficulties[i].medallion, difficulties[i].value.ToString(), ReadyText);
                medallions[i].HoverChanged += _ => OnMedallionHoverChanged(index);
                medallions[i].Chosen += _ => OnMedallionChosen(index);
                medallions[i].Motion.Snap(new Vector2(0f, -140f), 0.8f, 0f);
            }

            changeKingdom.onClick.AddListener(() => ReturnTo(Step.Kingdom));
            changeRival.onClick.AddListener(() => ReturnTo(Step.Rival));
            startButton.onClick.AddListener(StartBattle);

            titlePlate.Snap(new Vector2(0f, 260f), 1f, 0f);
            startMotion.Snap(new Vector2(0f, -220f), 1f, 0f);
            playstyleRow.Snap(new Vector2(0f, -30f), 1f, 0f);
            difficultyRow.Snap(Vector2.zero, 1f, 0f);
            versus.Snap(Vector2.zero, 1f, 0f);
            clashFlash.Snap(Vector2.zero, 1f, 0f);
            playerPanel.HideNow();
            rivalPanel.HideNow();
            difficultyText.canvasRenderer.SetAlpha(0f);
            SetReady(false);

            StartCoroutine(Open());
        }

        IEnumerator Open()
        {
            gameName.Snap(Vector2.zero, 1.12f, 0f);
            StartCoroutine(FadeMusic(musicVolume, 2.5f));
            music.Play();
            fader.FadeIn(1.4f);
            gameName.To(Vector2.zero, 1f, 1f, 2f, 0.5f);

            for (float time = 0f; time < 3f && !SkipClicked(); time += Time.deltaTime)
                yield return null;

            gameName.To(new Vector2(0f, 90f), 0.92f, 0f, 0.5f, 0f, Ease.InCubic);
            yield return new WaitForSeconds(0.35f);

            titlePlate.To(Vector2.zero, 1f, 1f, 0.7f);
            startMotion.To(Vector2.zero, 1f, 1f, 0.7f, 0.35f);
            Show(Step.Kingdom);
        }

        bool SkipClicked() => Time.timeScale > 0f && input.leftClick.action.WasPressedThisFrame();

        void ReturnTo(Step target)
        {
            if (starting || target >= step)
                return;

            fader.PlaySound(chooseSound, 0.45f);
            difficulty = -1;
            rival = -1;
            if (target == Step.Kingdom)
                kingdom = -1;
            Show(target);
        }

        void Show(Step next)
        {
            foreach (Coroutine cue in cues)
                StopCoroutine(cue);
            cues.Clear();
            shakeRoot.anchoredPosition = Vector2.zero;
            acceptChoicesAt = Time.time + DoubleClickGuard;

            step = next;
            SetTitle(next switch
            {
                Step.Kingdom => "Choose your kingdom",
                Step.Rival => "Choose your rival",
                _ => "Choose a difficulty"
            });

            ShowBanners(next);
            playstyleRow.To(next == Step.Kingdom ? Vector2.zero : new Vector2(0f, -30f), 1f,
                next == Step.Kingdom ? 1f : 0f, next == Step.Kingdom ? 0.5f : 0.2f,
                next == Step.Kingdom ? 0.55f : 0f);

            if (kingdom >= 0)
                playerPanel.Show(kingdoms[kingdom], confirmed: true);
            else
                playerPanel.Hide();

            if (rival >= 0)
                rivalPanel.Show(kingdoms[rival], confirmed: true);
            else if (next == Step.Rival)
                PreviewRival();
            else
                rivalPanel.Hide();

            ShowDifficulty(next == Step.Difficulty);
            DescribeDifficulty();
            SetReady(false);
        }

        void ShowBanners(Step next)
        {
            bool compact = next != Step.Kingdom;
            bannerRow.To(compact ? CompactBannerOffset : Vector2.zero, compact ? CompactBannerScale : 1f, 1f, 0.65f);

            for (int i = 0; i < banners.Length; i++)
            {
                ChoiceButton banner = banners[i];
                float delay = i * BannerStagger;

                if (next == Step.Difficulty)
                {
                    banner.Motion.To(AboveScreen, 1f, 0f, 0.45f, delay * 0.5f, Ease.InCubic);
                    continue;
                }

                if (banner.Motion.Visible)
                    continue;

                float swing = i % 2 == 0 ? 34f : -34f;
                banner.Motion.To(Vector2.zero, 1f, 1f, 0.7f, delay, Ease.OutBack);
                Cue(delay, () => fader.PlaySound(bannerSound, 0.4f));
                Cue(delay + 0.35f, () => banner.Swing(swing));
            }
        }

        void ShowDifficulty(bool visible)
        {
            for (int i = 0; i < medallions.Length; i++)
            {
                medallions[i].SetPicked(isPicked: false, dimmed: false);
                if (visible)
                    medallions[i].Motion.To(Vector2.zero, 1f, 1f, 0.5f, ClashDelay + ClashFall + 0.2f + i * 0.09f, Ease.OutBack);
                else
                    medallions[i].Motion.To(new Vector2(0f, -140f), 0.8f, 0f, 0.3f, 0f, Ease.InCubic);
            }

            if (!visible)
            {
                difficultyRow.To(Vector2.zero, 1f, 0f, 0.2f);
                versus.To(Vector2.zero, 0.7f, 0f, 0.3f);
                return;
            }

            difficultyRow.To(Vector2.zero, 1f, 1f, 0.4f, ClashDelay + ClashFall + 0.6f);
            versus.Snap(Vector2.zero, 2.8f, 0f);
            versus.To(Vector2.zero, 1f, 1f, ClashFall, ClashDelay, Ease.InCubic);
            Cue(ClashDelay + ClashFall, Clash);
        }

        void Clash()
        {
            fader.PlaySound(clashSound, 0.8f);
            if (!GameSettings.VisualEffects)
                return;

            Burst(versus.transform.position, new Color(1f, 0.78f, 0.4f), 46);
            clashFlash.Snap(Vector2.zero, 0.5f, 1f);
            clashFlash.To(Vector2.zero, 1.5f, 0f, 0.55f);
            cues.Add(StartCoroutine(Shake(16f, 0.35f)));
        }

        void OnBannerHoverChanged(int index)
        {
            if (banners[index].Hovered)
                fader.PlaySound(hoverSound, HoverVolume);
            if (step == Step.Rival)
                PreviewRival();
        }

        void PreviewRival()
        {
            int hovered = HoveredIndex(banners);
            if (hovered >= 0)
                rivalPanel.Show(kingdoms[hovered], confirmed: false);
            else
                rivalPanel.Hide();
        }

        void OnBannerChosen(int index)
        {
            if (Time.time < acceptChoicesAt)
                return;

            if (step == Step.Kingdom)
                kingdom = index;
            else
                rival = index;

            KingdomData data = kingdoms[index];
            fader.PlaySound(chooseSound);
            Burst(banners[index].transform.position + Vector3.down * 2f, data.Accent, 26);
            Show(step + 1);
        }

        void OnMedallionHoverChanged(int index)
        {
            if (medallions[index].Hovered)
                fader.PlaySound(hoverSound, HoverVolume);
            DescribeDifficulty();
        }

        void DescribeDifficulty()
        {
            int hovered = HoveredIndex(medallions);
            int index = hovered >= 0 ? hovered : difficulty;
            if (index == describedDifficulty)
                return;

            describedDifficulty = index;
            if (index < 0)
            {
                difficultyText.CrossFadeAlpha(0f, 0.2f, false);
                return;
            }

            difficultyText.text = difficulties[index].description;
            difficultyText.canvasRenderer.SetAlpha(0f);
            difficultyText.CrossFadeAlpha(1f, 0.25f, false);
        }

        static int HoveredIndex(ChoiceButton[] options)
        {
            for (int i = 0; i < options.Length; i++)
                if (options[i].Hovered)
                    return i;
            return -1;
        }

        void OnMedallionChosen(int index)
        {
            difficulty = index;
            fader.PlaySound(chooseSound);
            Burst(medallions[index].transform.position, ReadyText, 20);
            for (int i = 0; i < medallions.Length; i++)
                medallions[i].SetPicked(isPicked: i == index, dimmed: i != index);

            DescribeDifficulty();
            SetReady(true);
        }

        void SetReady(bool ready)
        {
            startButton.interactable = ready;
            startLabel.color = ready ? ReadyText : WaitingText;
            if (!ready)
                return;

            startMotion.Snap(Vector2.zero, 1.08f, 1f);
            startMotion.To(Vector2.zero, 1f, 1f, 0.45f);
        }

        void StartBattle()
        {
            if (starting || difficulty < 0)
                return;

            starting = true;
            input.enabled = false;
            MatchSetup.Set(kingdoms[kingdom], kingdoms[rival], difficulties[difficulty].value);

            fader.PlaySound(startSound);
            Clash();
            versus.To(Vector2.zero, 1.35f, 1f, 1.5f, 0f, Ease.InOut);
            StartCoroutine(FadeMusic(0f, 1.4f));
            Cue(0.9f, () => fader.LoadScene(matchScene));
        }

        void SetTitle(string text)
        {
            title.text = text;
            title.canvasRenderer.SetAlpha(0f);
            title.CrossFadeAlpha(1f, 0.4f, false);
        }

        void Burst(Vector3 position, Color color, int count)
        {
            if (!GameSettings.VisualEffects)
                return;

            sparks.transform.position = new Vector3(position.x, position.y, 0f);
            ParticleSystem.MainModule main = sparks.main;
            main.startColor = color;
            sparks.Emit(count);
        }

        void Cue(float delay, Action action) => cues.Add(StartCoroutine(RunCue(delay, action)));

        static IEnumerator RunCue(float delay, Action action)
        {
            yield return new WaitForSeconds(delay);
            action();
        }

        IEnumerator Shake(float strength, float duration)
        {
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                float fade = 1f - time / duration;
                shakeRoot.anchoredPosition = UnityEngine.Random.insideUnitCircle * (strength * fade * fade);
                yield return null;
            }
            shakeRoot.anchoredPosition = Vector2.zero;
        }

        IEnumerator FadeMusic(float target, float duration)
        {
            float from = music.volume;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                music.volume = Mathf.Lerp(from, target, time / duration);
                yield return null;
            }
            music.volume = target;
        }
    }
}
