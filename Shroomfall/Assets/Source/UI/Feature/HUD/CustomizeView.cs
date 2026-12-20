using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Enum;
using Assets.Source.Service;
using Assets.Source.UI.Component.Customize;
using Assets.Source.UI.Component.Customize.HSVCollector;
using Assets.Source.UI.Component.Shared;
using Assets.Source.UI.Model;
using Assets.Source.Utility;
using Contract.DTO.Runtime.EntityDomain.Component;
using Contract.Enum.EntityDomain;
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature.HUD
{
    public class CustomizeView : MonoBehaviour, IHUDView
    {
        #region Attributes
        [Header("Root")]
        [SerializeField] private GameObject root;

        [Header("Pages")]
        [SerializeField] private GameObject profilePage;
        [SerializeField] private GameObject appearancePage;
        [SerializeField] private GameObject passwordPage;
        [SerializeField] private Button profileTabButton;
        [SerializeField] private Button appearanceTabButton;
        [SerializeField] private Button passwordTabButton;

        [Header("Buttons")]
        [FormerlySerializedAs("submitButton")]
        [SerializeField] private Button profileSubmitButton;
        [SerializeField] private Button appearanceSubmitButton;
        [SerializeField] private Button passwordSubmitButton;
        [SerializeField] private Button skinToLeftButton;
        [SerializeField] private Button skinToRightButton;
        [SerializeField] private Button maleButton;
        [SerializeField] private Button femaleButton;
        [SerializeField] private Button unspecifiedButton;

        [Header("Scrolls")]
        [SerializeField] private Scroll hairScroll;
        [SerializeField] private Scroll shirtScroll;
        [SerializeField] private Scroll pantScroll;
        [SerializeField] private Scroll shoeScroll;
        [SerializeField] private Scroll accessoryScroll;

        [Header("Colors")]
        [SerializeField] private HSVCollector skinColorCollector;

        [Header("Text Fields")]
        [SerializeField] private TMP_InputField nameTextField;
        [SerializeField] private TMP_InputField dobDayTextField;
        [SerializeField] private TMP_InputField dobMonthTextField;
        [SerializeField] private TMP_InputField dobYearTextField;
        [SerializeField] private TMP_InputField currentPasswordTextField;
        [SerializeField] private TMP_InputField newPasswordTextField;
        [SerializeField] private TMP_InputField confirmPasswordTextField;

        [Header("Preview")]
        [SerializeField] private EntityPreviewView preview;

        [Header("Data")]
        [SerializeField] private EntityCatalogSO entityCatalog;

        private UIService uiService;
        private PlayerService playerService;
        private AuthService authService;
        private LocalizeService localizeService;
        private AppearanceLayerCatalogSO layerCatalog;

        // Indexed by AppearanceLayer
        private Scroll[] layerScrolls;
        private GameObject currentPage;

        private EntityDirection direction = EntityDirection.DOWN;
        private CharacterAppearanceModel currentAppearance;

        private string profileName;
        private string dobDayStr;
        private string dobMonthStr;
        private string dobYearStr;
        private Gender gender = Gender.Unspecified;
        private bool isInteractable = true;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            playerService = ServiceProvider.Get<PlayerService>();
            authService = ServiceProvider.Get<AuthService>();
            localizeService = ServiceProvider.Get<LocalizeService>();
            layerCatalog = ServiceProvider.Get<EntityService>().AppearanceLayerCatalog;

            layerScrolls = new Scroll[AppearanceLayerCatalogSO.LayerCount];
            layerScrolls[(int)AppearanceLayer.Hair] = hairScroll;
            layerScrolls[(int)AppearanceLayer.Shirt] = shirtScroll;
            layerScrolls[(int)AppearanceLayer.Pant] = pantScroll;
            layerScrolls[(int)AppearanceLayer.Shoe] = shoeScroll;
            layerScrolls[(int)AppearanceLayer.Accessory] = accessoryScroll;

            // UI Service
            uiService.OnGlobalInteractableChanged += SetInteractable;

            // Localize Service
            localizeService.OnLocaleChanged += InitializeLayerValues;

            InitializeLayerValues();

            currentPasswordTextField.contentType = TMP_InputField.ContentType.Password;
            newPasswordTextField.contentType = TMP_InputField.ContentType.Password;
            confirmPasswordTextField.contentType = TMP_InputField.ContentType.Password;

            // Pages
            profileTabButton.onClick.AddListener(OnProfileTabClicked);
            appearanceTabButton.onClick.AddListener(OnAppearanceTabClicked);
            passwordTabButton.onClick.AddListener(OnPasswordTabClicked);

            // Buttons
            profileSubmitButton.onClick.AddListener(OnProfileSubmitClicked);
            appearanceSubmitButton.onClick.AddListener(OnAppearanceSubmitClicked);
            passwordSubmitButton.onClick.AddListener(OnPasswordSubmitClicked);
            skinToLeftButton.onClick.AddListener(OnSkinToLeftClicked);
            skinToRightButton.onClick.AddListener(OnSkinToRightClicked);
            maleButton.onClick.AddListener(OnMaleClicked);
            femaleButton.onClick.AddListener(OnFemaleClicked);
            unspecifiedButton.onClick.AddListener(OnUnspecifiedClicked);

            // Scrolls
            for (int i = 0; i < layerScrolls.Length; i++)
            {
                int layer = i;
                layerScrolls[i].OnValueChanged += id => OnLayerChanged(layer, id);
            }

            // Colors
            skinColorCollector.OnColorChanged += OnSkinColorChanged;

            // Text Fields
            nameTextField.onValueChanged.AddListener(OnNameChanged);
            dobDayTextField.onValueChanged.AddListener(OnDobDayChanged);
            dobMonthTextField.onValueChanged.AddListener(OnDobMonthChanged);
            dobYearTextField.onValueChanged.AddListener(OnDobYearChanged);

            root.SetActive(false);
        }

        private void OnDestroy()
        {
            // UI Service
            uiService.OnGlobalInteractableChanged -= SetInteractable;

            // Localize Service
            localizeService.OnLocaleChanged -= InitializeLayerValues;

            // Pages
            profileTabButton.onClick.RemoveListener(OnProfileTabClicked);
            appearanceTabButton.onClick.RemoveListener(OnAppearanceTabClicked);
            passwordTabButton.onClick.RemoveListener(OnPasswordTabClicked);

            // Buttons
            profileSubmitButton.onClick.RemoveListener(OnProfileSubmitClicked);
            appearanceSubmitButton.onClick.RemoveListener(OnAppearanceSubmitClicked);
            passwordSubmitButton.onClick.RemoveListener(OnPasswordSubmitClicked);
            skinToLeftButton.onClick.RemoveListener(OnSkinToLeftClicked);
            skinToRightButton.onClick.RemoveListener(OnSkinToRightClicked);
            maleButton.onClick.RemoveListener(OnMaleClicked);
            femaleButton.onClick.RemoveListener(OnFemaleClicked);
            unspecifiedButton.onClick.RemoveListener(OnUnspecifiedClicked);

            // Scrolls

            // Colors
            skinColorCollector.OnColorChanged -= OnSkinColorChanged;

            // Text Fields
            nameTextField.onValueChanged.RemoveListener(OnNameChanged);
            dobDayTextField.onValueChanged.RemoveListener(OnDobDayChanged);
            dobMonthTextField.onValueChanged.RemoveListener(OnDobMonthChanged);
            dobYearTextField.onValueChanged.RemoveListener(OnDobYearChanged);
        }

        #region HUD Action
        public void Show()
        {
            root.SetActive(true);
            CurrentAppearanceSync();
            CurrentOwnershipSync();
            ClearPasswordFields();
            ShowPage(profilePage);
        }

        public void Hide()
        {
            root.SetActive(false);
        }
        #endregion

        #region Initialization
        private void InitializeLayerValues()
        {
            string noneName = localizeService.Get("customize-view.layer-none");

            for (int i = 0; i < layerScrolls.Length; i++)
            {
                // The first entry clears the layer
                var values = new List<ScrollValue> { new ScrollValue { ID = string.Empty, Name = noneName } };

                if (layerCatalog != null)
                {
                    foreach (var asset in layerCatalog.GetByLayer((AppearanceLayer)i))
                    {
                        // Get returns the key itself when untranslated: show the raw id instead
                        string key = $"appearance.{asset.id}";
                        string name = localizeService.Get(key);
                        values.Add(new ScrollValue { ID = asset.id, Name = name == key ? asset.id : name });
                    }
                }

                // Rebuilt on language change too: keep what the player picked
                string selected = layerScrolls[i].GetCurrentID();
                layerScrolls[i].SetValues(values);
                layerScrolls[i].SetCurrentByID(selected);
            }
        }
        #endregion

        #region Pages
        private void OnProfileTabClicked()
        {
            ShowPage(profilePage);
        }

        private void OnAppearanceTabClicked()
        {
            ShowPage(appearancePage);
        }

        private void OnPasswordTabClicked()
        {
            ShowPage(passwordPage);
        }

        private void ShowPage(
            GameObject page)
        {
            currentPage = page;
            profilePage.SetActive(page == profilePage);
            appearancePage.SetActive(page == appearancePage);
            passwordPage.SetActive(page == passwordPage);
            RefreshTabButtons();
        }

        // The open page's tab is disabled so it reads as chosen
        private void RefreshTabButtons()
        {
            profileTabButton.interactable = isInteractable && currentPage != profilePage;
            appearanceTabButton.interactable = isInteractable && currentPage != appearancePage;
            passwordTabButton.interactable = isInteractable && currentPage != passwordPage;
        }
        #endregion

        public void SetInteractable(
            bool interactable)
        {
            isInteractable = interactable;
            profileSubmitButton.interactable = interactable;
            appearanceSubmitButton.interactable = interactable;
            passwordSubmitButton.interactable = interactable;
            RefreshGenderButtons();
            RefreshTabButtons();
        }

        private void OnProfileSubmitClicked()
        {
            if (string.IsNullOrWhiteSpace(profileName) || !TryGetValidDateOfBirth(out DateTime dob))
            {
                uiService.ShowToast(ToastType.Error, localizeService.Get("customize-view.profile-invalid-toast"));
                return;
            }

            AsyncHelper.Run(uiService, async () =>
            {
                await playerService.UpdateOwnershipAsync(profileName, dob, gender);
                RefreshGenderButtons();
                uiService.ShowToast(ToastType.Information, localizeService.Get("customize-view.profile-success-toast"));
            });
        }

        private void OnAppearanceSubmitClicked()
        {
            if (currentAppearance == null)
                return;

            var appearance = currentAppearance.Clone();
            AsyncHelper.Run(uiService, async () =>
            {
                await playerService.UpdateAppearanceAsync(appearance);
                uiService.ShowToast(ToastType.Information, localizeService.Get("customize-view.appearance-success-toast"));
            });
        }

        private void OnPasswordSubmitClicked()
        {
            string currentPassword = currentPasswordTextField.text;
            string newPassword = newPasswordTextField.text;

            string error = null;
            if (string.IsNullOrEmpty(currentPassword) || string.IsNullOrWhiteSpace(newPassword))
                error = "customize-view.password-required-toast";
            else if (newPassword != confirmPasswordTextField.text)
                error = "customize-view.password-mismatch-toast";

            if (error != null)
            {
                uiService.ShowToast(ToastType.Error, localizeService.Get(error));
                return;
            }

            AsyncHelper.Run(uiService, async () =>
            {
                await authService.ChangePasswordAsync(currentPassword, newPassword);
                ClearPasswordFields();
                uiService.ShowToast(ToastType.Information, localizeService.Get("customize-view.password-success-toast"));
            });
        }

        private void ClearPasswordFields()
        {
            currentPasswordTextField.text = string.Empty;
            newPasswordTextField.text = string.Empty;
            confirmPasswordTextField.text = string.Empty;
        }

        #region Appearance
        private void OnSkinToLeftClicked()
        {
            RotateDirection(-1);
        }

        private void OnSkinToRightClicked()
        {
            RotateDirection(+1);
        }

        private void OnSkinColorChanged(
            Color color)
        {
            if (currentAppearance == null)
                return;

            currentAppearance.SkinColor = color;
            RefreshPreview();
        }

        private void OnLayerChanged(
            int layer,
            string id)
        {
            if (currentAppearance == null)
                return;

            currentAppearance.LayerIDs[layer] = id;
            RefreshPreview();
        }

        private void RotateDirection(
            int delta)
        {
            const int directionCount = 4;

            int value = ((int)direction + delta) % directionCount;
            if (value < 0)
                value += directionCount;

            direction = (EntityDirection)value;

            RefreshPreview();
        }

        private void CurrentAppearanceSync()
        {
            var appearance = playerService.Runtime?.Components.OfType<AppearanceInstanceDTO>().FirstOrDefault();
            if (appearance == null)
                return;

            currentAppearance = new CharacterAppearanceModel
            {
                SkinID = appearance.SkinID,
                SkinColor = ColorHelper.ToColor(appearance.SkinColor),
                LayerIDs = AppearanceLayerCatalogSO.GetLayerIds(appearance)
            };
            for (int i = 0; i < layerScrolls.Length; i++)
                layerScrolls[i].SetCurrentByID(currentAppearance.LayerIDs[i] ?? string.Empty);
            skinColorCollector.SetCurrentByColor(currentAppearance.SkinColor);

            RefreshPreview();
        }

        private void RefreshPreview()
        {
            if (currentAppearance == null)
                return;

            if (entityCatalog.TryGet(currentAppearance.SkinID, out var entity))
                preview.Apply(entity, currentAppearance.SkinColor, direction, layerCatalog != null ? layerCatalog.Resolve(currentAppearance.LayerIDs) : null);
        }
        #endregion

        #region Profile
        private void CurrentOwnershipSync()
        {
            var ownership = playerService.Runtime?.Components.OfType<OwnershipInstanceDTO>().FirstOrDefault();
            if (ownership == null)
                return;

            // Setting .text fires onValueChanged, which fills profileName and the dob strings
            nameTextField.text = ownership.Name ?? string.Empty;
            dobDayTextField.text = ownership.BirthDate?.Day.ToString() ?? string.Empty;
            dobMonthTextField.text = ownership.BirthDate?.Month.ToString() ?? string.Empty;
            dobYearTextField.text = ownership.BirthDate?.Year.ToString() ?? string.Empty;

            gender = ownership.Gender;
            RefreshGenderButtons();
        }

        private void OnMaleClicked()
        {
            SelectGender(Gender.Male);
        }

        private void OnFemaleClicked()
        {
            SelectGender(Gender.Female);
        }

        private void OnUnspecifiedClicked()
        {
            SelectGender(Gender.Unspecified);
        }

        private void SelectGender(
            Gender value)
        {
            gender = value;
            RefreshGenderButtons();
        }

        // The selected gender's button is disabled so it reads as chosen
        private void RefreshGenderButtons()
        {
            maleButton.interactable = isInteractable && gender != Gender.Male;
            femaleButton.interactable = isInteractable && gender != Gender.Female;
            unspecifiedButton.interactable = isInteractable && gender != Gender.Unspecified;
        }

        private void OnNameChanged(
            string value)
        {
            profileName = value;
        }

        private void OnDobDayChanged(
            string value)
        {
            dobDayStr = value;
        }

        private void OnDobMonthChanged(
            string value)
        {
            dobMonthStr = value;
        }

        private void OnDobYearChanged(
            string value)
        {
            dobYearStr = value;
        }

        private bool TryGetValidDateOfBirth(
            out DateTime result)
        {
            result = default;

            if (!int.TryParse(dobDayStr, out int day) ||
                !int.TryParse(dobMonthStr, out int month) ||
                !int.TryParse(dobYearStr, out int year))
            {
                return false;
            }

            try
            {
                result = new DateTime(year, month, day);
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
        }
        #endregion
        #endregion
    }
}