using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Enum;
using Assets.Source.Service;
using Assets.Source.UI.Component.Shared;
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets.Source.UI.Feature
{
    public class StoryView : DialoguePlayer
    {
        #region Attributes
        [Header("Story")]
        [SerializeField] private DialogueSO introStory;

        private AudioService audioService;
        #endregion

        #region Properties
        #endregion

        #region Methods
        protected override void Awake()
        {
            base.Awake();

            audioService = ServiceProvider.Get<AudioService>();

            // UI Service
            uiService.OnUIStateChanged += OnUIStateChanged;
            uiService.OnIntroStoryRequested += PlayIntroStory;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();

            // UI Service
            uiService.OnUIStateChanged -= OnUIStateChanged;
            uiService.OnIntroStoryRequested -= PlayIntroStory;
        }

        private void OnUIStateChanged(
            UIService service)
        {
            canvas.SetActive(service.ShowStory);

            // Left early (e.g. kicked to the main menu): the story must not go on and load the character
            if (!service.ShowStory)
                Stop();
            else
                audioService.SkipMusic();
        }

        private void PlayIntroStory(
            Func<Task> afterStory)
        {
            Play(introStory, () => uiService.TransitionRoom(async () =>
            {
                try
                {
                    await afterStory();
                }
                catch
                {
                    // The character did not load: back to the list instead of staying on a finished story
                    if (uiService.State == UIState.Story)
                        uiService.SetState(UIState.ListCharacter);
                    throw;
                }
            }));
        }
        #endregion
    }
}
