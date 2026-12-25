using Assets.Source.Data;
using Assets.Source.UI.Component.Shared;
using Assets.Source.Utility;
using System;
using System.Collections;
using System.Threading.Tasks;

namespace Assets.Source.UI.Feature.Common
{
    public class DialogueView : DialoguePlayer
    {
        #region Attributes
        #endregion

        #region Properties
        #endregion

        #region Methods
        protected override void Awake()
        {
            base.Awake();

            // UI Service
            uiService.OnDialogueRequested += PlayDialogue;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();

            // UI Service
            uiService.OnDialogueRequested -= PlayDialogue;
        }

        private void PlayDialogue(
            DialogueSO dialogue,
            Func<Task> afterDialogue,
            bool fadeOut)
        {
            // Ignore a second request (e.g. another NPC) while one is on screen
            if (IsPlaying || canvas.activeSelf)
                return;

            uiService.IsDialogueOpen = true;
            Play(dialogue, () =>
            {
                if (fadeOut)
                {
                    uiService.TransitionRoom(async () =>
                    {
                        Close();
                        if (afterDialogue != null)
                            await afterDialogue();
                    });
                    return;
                }

                StartCoroutine(CloseNextFrame());
                if (afterDialogue != null)
                    AsyncHelper.Run(uiService, afterDialogue);
            });
        }

        private IEnumerator CloseNextFrame()
        {
            yield return null;
            Close();
        }

        private void Close()
        {
            canvas.SetActive(false);
            uiService.IsDialogueOpen = false;
        }
        #endregion
    }
}
