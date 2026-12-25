using Assets.Source.Core;
using Assets.Source.Service;
using Contract.Enum.EntityDomain;
using UnityEngine;

namespace Assets.Source.Gameplay.Component.Visual
{
    public class TutorialNpcView : MonoBehaviour
    {
        #region Attributes
        [SerializeField] private Animator animator;
        [SerializeField] private RuntimeAnimatorController sadController;
        [SerializeField] private RuntimeAnimatorController happyController;

        private TutorialService tutorialService;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            tutorialService = ServiceProvider.Get<TutorialService>();

            // Services
            tutorialService.OnStepChanged += Refresh;

            Refresh();
        }

        private void OnDestroy()
        {
            // Services
            tutorialService.OnStepChanged -= Refresh;
        }

        private void Refresh()
        {
            var controller = tutorialService.Step > TutorialStep.DefeatEnemies ? happyController : sadController;
            if (animator.runtimeAnimatorController != controller)
                animator.runtimeAnimatorController = controller;
        }
        #endregion
    }
}
