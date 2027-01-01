using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Enum;
using Assets.Source.Service;
using Assets.Source.UI.Component.Button;
using Assets.Source.UI.Component.Customize;
using Assets.Source.UI.Component.Customize.HSVCollector;
using Assets.Source.UI.Component.Shared;
using Assets.Source.UI.Model;
using Assets.Source.Utility;
using Contract.DTO.Definition.EntityDomain.Component;
using Contract.Enum.EntityDomain;
using Contract.Enum.MetaDomain.Item;
using Contract.Enum.WorldDomain;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature
{
    public class CreateCharacterView : MonoBehaviour
    {
        #region Attributes
        [Header("Root")]
        [SerializeField] private GameObject canvas;

        [Header("Pages")]
        [SerializeField] private GameObject selectionPage;
        [SerializeField] private GameObject customizePage;

        [Header("Selectors")]
        [SerializeField] private Transform selectionRoot;
        [SerializeField] private ImageButton selectionPrefab;

        [Header("Class Info")]
        [SerializeField] private GameObject classInfo;
        [SerializeField] private TMP_Text classNameText;
        [SerializeField] private TMP_Text classDescriptionText;
        [SerializeField] private TMP_Text defaultItemsText;
        [SerializeField] private TMP_Text allowedTypesText;

        [Header("Buttons")]
        [SerializeField] private Button backButton;
        [SerializeField] private Button customizeBackButton;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button rotateLeftButton;
        [SerializeField] private Button rotateRightButton;

        [Header("Customize")]
        [SerializeField] private TMP_InputField nameTextField;
        [SerializeField] private Scroll hairScroll;
        [SerializeField] private Scroll shirtScroll;
        [SerializeField] private Scroll pantScroll;
        [SerializeField] private Scroll shoeScroll;
        [SerializeField] private Scroll accessoryScroll;
        [SerializeField] private HSVCollector skinColorCollector;
        [SerializeField] private EntityPreviewView preview;
        [SerializeField] private Image selectedClassImage;

        [Header("Data")]
        [SerializeField] private RoomCatalogSO roomCatalog;
        [SerializeField] private EntityCatalogSO entityCatalog;

        private const int NameMaxLength = 20;

        private UIService uiService;
        private CharacterService characterService;
        private DefinitionService definitionService;
        private LocalizeService localizeService;
        private AppearanceLayerCatalogSO layerCatalog;

        private readonly List<ImageButton> selections = new();

        // Indexed by AppearanceLayer
        private Scroll[] layerScrolls;
        private string selectedRoomId;
        private CharacterAppearanceModel appearance;
        private EntityDirection direction = EntityDirection.DOWN;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            characterService = ServiceProvider.Get<CharacterService>();
            definitionService = ServiceProvider.Get<DefinitionService>();
            localizeService = ServiceProvider.Get<LocalizeService>();
            layerCatalog = ServiceProvider.Get<EntityService>().AppearanceLayerCatalog;

            layerScrolls = new Scroll[AppearanceLayerCatalogSO.LayerCount];
            layerScrolls[(int)AppearanceLayer.Hair] = hairScroll;
            layerScrolls[(int)AppearanceLayer.Shirt] = shirtScroll;
            layerScrolls[(int)AppearanceLayer.Pant] = pantScroll;
            layerScrolls[(int)AppearanceLayer.Shoe] = shoeScroll;
            layerScrolls[(int)AppearanceLayer.Accessory] = accessoryScroll;
            InitializeLayerValues();

            // UI Service
            uiService.OnUIStateChanged += OnUIStateChanged;
            uiService.OnGlobalInteractableChanged += SetInteractable;

            // Localize Service
            localizeService.OnLocaleChanged += InitializeLayerValues;

            // Buttons
            backButton.onClick.AddListener(OnBackClicked);
            customizeBackButton.onClick.AddListener(OnCustomizeBackClicked);
            confirmButton.onClick.AddListener(OnConfirmClicked);
            rotateLeftButton.onClick.AddListener(OnRotateLeftClicked);
            rotateRightButton.onClick.AddListener(OnRotateRightClicked);

            // Customize
            for (int i = 0; i < layerScrolls.Length; i++)
            {
                int layer = i;
                layerScrolls[i].OnValueChanged += id => OnLayerChanged(layer, id);
            }
            skinColorCollector.OnColorChanged += OnSkinColorChanged;
            nameTextField.characterLimit = NameMaxLength;
        }

        private void OnDestroy()
        {
            // UI Service
            uiService.OnUIStateChanged -= OnUIStateChanged;
            uiService.OnGlobalInteractableChanged -= SetInteractable;

            // Localize Service
            localizeService.OnLocaleChanged -= InitializeLayerValues;

            // Buttons
            backButton.onClick.RemoveListener(OnBackClicked);
            customizeBackButton.onClick.RemoveListener(OnCustomizeBackClicked);
            confirmButton.onClick.RemoveListener(OnConfirmClicked);
            rotateLeftButton.onClick.RemoveListener(OnRotateLeftClicked);
            rotateRightButton.onClick.RemoveListener(OnRotateRightClicked);

            // Customize
            skinColorCollector.OnColorChanged -= OnSkinColorChanged;

            // Selections
            foreach (var selection in selections)
            {
                selection.OnClicked -= OnCreateClicked;
                selection.OnHovered -= OnClassHovered;
            }
        }

        private void OnUIStateChanged(
            UIService service)
        {
            var visible = service.ShowCreateCharacter;
            canvas.SetActive(visible);

            if (visible)
            {
                BindRooms();
                ShowSelection();
            }
        }

        public void SetInteractable(
            bool interactable)
        {
            backButton.interactable = interactable;
            customizeBackButton.interactable = interactable;
            confirmButton.interactable = interactable;
            rotateLeftButton.interactable = interactable;
            rotateRightButton.interactable = interactable;
            nameTextField.interactable = interactable;

            foreach (var scroll in layerScrolls)
                scroll.SetInteractable(interactable);

            foreach (var selection in selections)
                selection.SetInteractable(interactable);
        }

        private void OnBackClicked()
        {
            uiService.SetState(UIState.ListCharacter);
        }

        private void BindRooms()
        {
            var models = new List<IconModel>();

            foreach (var room in definitionService.Snapshot.Rooms)
            {
                if (room.Type != RoomType.PersonalSpace)
                    continue;

                // Personal rooms without a class (tutorial rooms) are not selectable
                if (!roomCatalog.TryGet(room.Id, out var asset) || string.IsNullOrWhiteSpace(asset.playerClassId))
                    continue;

                models.Add(new IconModel
                {
                    Id = room.Id,
                    Icon = asset.icon,
                    Name = definitionService.GetLocalizedText(room.Presentation.LocalizedText.NameKey),
                    Description = definitionService.GetLocalizedText(room.Presentation.LocalizedText.DescriptionKey)
                });
            }

            foreach (Transform child in selectionRoot)
                Destroy(child.gameObject);

            selections.Clear();
            foreach (var model in models)
            {
                var selection = Instantiate(selectionPrefab, selectionRoot);
                selection.Bind(model);
                selection.OnClicked += OnCreateClicked;
                selection.OnHovered += OnClassHovered;
                selections.Add(selection);
            }
        }

        private void OnClassHovered(
            string roomId)
        {
            string classId = roomId != null && roomCatalog.TryGet(roomId, out var room) ? room.playerClassId : null;
            var entity = definitionService.GetEntityDefinition(classId);
            var inventory = entity?.Components.OfType<InventoryDefinitionDTO>().FirstOrDefault();

            classInfo.SetActive(inventory != null);
            if (inventory == null)
                return;

            var text = entity.Presentation?.LocalizedText;
            classNameText.text = definitionService.GetLocalizedText(text?.NameKey);
            classDescriptionText.text = definitionService.GetLocalizedText(text?.DescriptionKey);

            defaultItemsText.text = $"{localizeService.Get("create-session-view.default-items-label")} " + string.Join(", ", inventory.DefaultItems.Select(entry =>
            {
                var item = definitionService.GetItemDefinition(entry.DefinitionID);
                string name = item != null ? definitionService.GetLocalizedText(item.Presentation.LocalizedText.NameKey) : entry.DefinitionID;
                return $"{name} x{entry.Amount}";
            }));

            // Empty list means no restriction
            var allTypes = (ItemType[])System.Enum.GetValues(typeof(ItemType));
            bool restricted = inventory.AllowedItemTypes.Count > 0;
            allowedTypesText.text = $"{localizeService.Get("create-session-view.allowed-types-label")} " + string.Join(", ", allTypes.Where(t => !restricted || inventory.AllowedItemTypes.Contains(t)).Select(LocalizeItemType));
        }

        private string LocalizeItemType(
            ItemType type)
        {
            string key = $"item-type.{type}";
            string value = localizeService.Get(key);
            return value == key ? type.ToString() : value;
        }

        private void OnCreateClicked(
            string id)
        {
            if (string.IsNullOrEmpty(id) || !roomCatalog.TryGet(id, out var room))
                return;

            selectedRoomId = id;
            appearance = new CharacterAppearanceModel
            {
                SkinID = room.playerClassId,
                SkinColor = Color.white
            };
            direction = EntityDirection.DOWN;

            // Same icon as the class button the player clicked
            selectedClassImage.sprite = room.icon;

            nameTextField.text = string.Empty;
            foreach (var scroll in layerScrolls)
                scroll.SetCurrentByID(string.Empty);
            skinColorCollector.SetCurrentByColor(appearance.SkinColor);

            selectionPage.SetActive(false);
            customizePage.SetActive(true);
            RefreshPreview();
        }

        private void OnCustomizeBackClicked()
        {
            ShowSelection();
        }

        private void OnConfirmClicked()
        {
            string name = nameTextField.text?.Trim();
            if (string.IsNullOrEmpty(name))
            {
                uiService.ShowToast(ToastType.Error, localizeService.Get("create-session-view.name-required-toast"));
                return;
            }

            if (string.IsNullOrEmpty(selectedRoomId) || appearance == null)
                return;

            string roomId = selectedRoomId;
            var chosen = appearance.Clone();
            AsyncHelper.Run(uiService, async () =>
            {
                await characterService.CreateCharacter(roomId, name, chosen);
                uiService.ShowToast(ToastType.Information, localizeService.Get("create-session-view.create-success-toast"));
                uiService.SetState(UIState.ListCharacter);
            });
        }

        private void ShowSelection()
        {
            selectedRoomId = null;
            classInfo.SetActive(false);
            selectionPage.SetActive(true);
            customizePage.SetActive(false);
        }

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

        private void OnLayerChanged(
            int layer,
            string id)
        {
            if (appearance == null)
                return;

            appearance.LayerIDs[layer] = id;
            RefreshPreview();
        }

        private void OnSkinColorChanged(
            Color color)
        {
            if (appearance == null)
                return;

            appearance.SkinColor = color;
            RefreshPreview();
        }

        private void OnRotateLeftClicked() => RotateDirection(-1);

        private void OnRotateRightClicked() => RotateDirection(+1);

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

        private void RefreshPreview()
        {
            if (appearance == null)
                return;

            if (entityCatalog.TryGet(appearance.SkinID, out var entity))
                preview.Apply(entity, appearance.SkinColor, direction, layerCatalog != null ? layerCatalog.Resolve(appearance.LayerIDs) : null);
        }
        #endregion
    }
}