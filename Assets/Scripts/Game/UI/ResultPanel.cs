using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vaelthorn.Game.UI
{
    public sealed class ResultPanel : MonoBehaviour
    {
        const string BoardScene = "GameScene";
        const string MenuScene = "StartScene";

        static readonly Vector2 ClosedOffset = new(0f, -40f);

        [Header("Layout")]
        [SerializeField] UiMotion backdrop;
        [SerializeField] UiMotion window;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text detail;

        [Header("Buttons")]
        [SerializeField] Button playAgain;
        [SerializeField] Button mainMenu;
        [SerializeField] SceneFader fader;

        void Start()
        {
            playAgain.onClick.AddListener(() => Leave(BoardScene));
            mainMenu.onClick.AddListener(() => Leave(MenuScene));
            backdrop.Snap(Vector2.zero, 1f, 0f);
            window.Snap(ClosedOffset, 0.94f, 0f);
        }

        public void Show(string titleText, string detailText)
        {
            title.text = titleText;
            detail.text = detailText;
            backdrop.To(Vector2.zero, 1f, 1f, 0.4f);
            window.To(Vector2.zero, 1f, 1f, 0.5f, 0.15f, Ease.OutBack);
        }

        void Leave(string scene)
        {
            playAgain.interactable = false;
            mainMenu.interactable = false;
            fader.LoadScene(scene);
        }
    }
}
