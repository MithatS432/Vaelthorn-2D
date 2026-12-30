using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Vaelthorn.Rules;

namespace Vaelthorn.Game.UI
{
    /// <summary>Shows one card large and with its texts beside the board, which stays clear and clickable.</summary>
    public sealed class CardFocus : MonoBehaviour
    {
        const float EnterTime = 0.24f;
        const float LeaveTime = 0.16f;
        const string LookAction = "Right click closes it";
        const string RevealAction = "Your rival's move";

        static readonly Vector2 Entry = new(40f, 0f);
        static readonly WaitForSeconds RevealTime = new(2.2f);

        [Header("Parts")]
        [Tooltip("Holds the card and its texts.")]
        [SerializeField] UiMotion panel;
        [SerializeField] CardView card;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text description;
        [Tooltip("The saying of the card. Hidden for weather and king's powers.")]
        [SerializeField] TMP_Text quote;
        [Tooltip("Says what the mouse buttons do.")]
        [SerializeField] TMP_Text action;

        [Header("Descriptions")]
        [Tooltip("In the order of the rows: melee, ranged, siege.")]
        [SerializeField, TextArea] string[] soldiers;
        [Tooltip("Follows the description of a soldier with a partner. {0} becomes the name of the partner.")]
        [SerializeField, TextArea] string pair;
        [Tooltip("Follows the description of a soldier who calls support.")]
        [SerializeField, TextArea] string support;
        [Tooltip("{0} becomes what this hero does.")]
        [SerializeField, TextArea] string hero;
        [Tooltip("{0} becomes the number of cards a spy draws.")]
        [SerializeField, TextArea] string spy;
        [SerializeField, TextArea] string decoy;

        [Header("Sound")]
        [SerializeField] AudioSource sound;
        [SerializeField] AudioClip openSound;
        [SerializeField] AudioClip returnSound;

        Card shown;

        public event Action Clicked;
        public event Action Cancelled;

        public bool IsOpen { get; private set; }
        public bool Revealing { get; private set; }

        void Start()
        {
            card.Clicked += _ => OnCardClicked();
            panel.Snap(Entry, 1f, 0f);
        }

        void Update()
        {
            if (!IsOpen || Revealing || Time.timeScale == 0f)
                return;

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasReleasedThisFrame)
                Cancel();
        }

        public void Open(Card chosen, CardFace face, string playAction = LookAction)
        {
            shown = chosen;
            card.Show(chosen, face);
            title.text = face.Name;
            description.text = chosen.Kind switch
            {
                CardKind.Weather => face.Weather.Description,
                CardKind.Hero => string.Format(hero, face.Skill),
                CardKind.Spy => string.Format(spy, Match.SpyDraw),
                CardKind.Decoy => decoy,
                _ => DescribeSoldier(chosen, face)
            };
            Enter(face.Quote, playAction);
        }

        public void Open(KingAbilityData ability, string playAction = LookAction)
        {
            shown = null;
            card.Show(ability);
            title.text = ability.DisplayName;
            description.text = ability.Description;
            Enter(null, playAction);
        }

        public IEnumerator Reveal(Card played, CardFace face)
        {
            Open(played, face, RevealAction);
            return HoldReveal();
        }

        public IEnumerator Reveal(KingAbilityData ability)
        {
            Open(ability, RevealAction);
            return HoldReveal();
        }

        public void Refresh()
        {
            if (IsOpen && shown != null)
                card.Refresh(shown);
        }

        public void Close()
        {
            if (!IsOpen)
                return;

            IsOpen = false;
            panel.To(Entry, 1f, 0f, LeaveTime);
        }

        public void Cancel()
        {
            sound.PlayOneShot(returnSound);
            Close();
            Cancelled?.Invoke();
        }

        void OnCardClicked()
        {
            if (IsOpen && !Revealing)
                Clicked?.Invoke();
        }

        void Enter(string saying, string playAction)
        {
            bool speaks = !string.IsNullOrEmpty(saying);
            quote.gameObject.SetActive(speaks);
            if (speaks)
                quote.text = $"\u201C{saying}\u201D";
            action.text = playAction;

            IsOpen = true;
            sound.PlayOneShot(openSound);
            panel.Snap(Entry, 1f, 0f);
            panel.To(Vector2.zero, 1f, 1f, EnterTime);
        }

        IEnumerator HoldReveal()
        {
            Revealing = true;
            yield return RevealTime;
            Revealing = false;
            Close();
        }

        string DescribeSoldier(Card soldier, CardFace face)
        {
            string row = soldiers[(int)soldier.Row];
            if (soldier.CallsSupport)
                return $"{row}\n{support}";
            return face.Partner == null ? row : $"{row}\n{string.Format(pair, face.Partner)}";
        }
    }
}
