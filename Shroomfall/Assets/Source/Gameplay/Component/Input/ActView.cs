using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Enum;
using Assets.Source.Gameplay.Component.Visual;
using Assets.Source.Service;
using Assets.Source.Utility;
using Contract;
using Contract.DTO.Definition.EntityDomain.Component;
using Contract.DTO.Runtime.EntityDomain.Component;
using Contract.Enum.EntityDomain;
using Contract.Enum.MetaDomain.Item;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Assets.Source.Gameplay.Component.Input
{
    public class ActView : MonoBehaviour
    {
        #region Attributes
        [Header("Movement")]
        [SerializeField] private Rigidbody2D rb;
        [SerializeField] private VisualView visualView;

        [Header("Placement")]
        [SerializeField] private EntityCatalogSO entityCatalog;
        [SerializeField] private SpriteRenderer placementPreviewRenderer;

        private DefinitionService definitionService;
        private PlayerService playerService;
        private InventoryService inventoryService;
        private UIService uiService;
        private TutorialService tutorialService;
        private EntityService entityService;
        private GameService gameService;
        private CursorService cursorService;

        private TriggerView currentTrigger;
        private float moveSendTimer = 0f;
        private float moveSendRate;
        private Vector2 lastSentDir;
        private bool lastWasMoving = false;
        private bool isPlacementMode;
        private bool isPlantingSeed;
        private string pendingPickupId;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            definitionService = ServiceProvider.Get<DefinitionService>();
            playerService = ServiceProvider.Get<PlayerService>();
            inventoryService = ServiceProvider.Get<InventoryService>();
            uiService = ServiceProvider.Get<UIService>();
            tutorialService = ServiceProvider.Get<TutorialService>();
            entityService = ServiceProvider.Get<EntityService>();
            gameService = ServiceProvider.Get<GameService>();
            cursorService = ServiceProvider.Get<CursorService>();

            // Inventory Service
            inventoryService.OnSelectedItemChanged += OnSelectedItemChanged;

            placementPreviewRenderer.enabled = false;
        }

        private void Update()
        {
            if (uiService.IsTransitioning || uiService.IsDialogueOpen)
            {
                StopMovement();
                return;
            }

            if (IsTyping())
                return;

            var keyboard = Keyboard.current;
            var mouse = uiService.IsReportCapturing ? null : Mouse.current;

            if (keyboard == null)
                return;

            // ========================================================
            // 0. HUD TOGGLE & BLOCKER
            // ========================================================
            if (keyboard.eKey.wasPressedThisFrame)
            {
                uiService.CloseAllPopups();
                uiService.ToggleBackpack();
            }

            if (uiService.IsBackpackOpen)
            {
                StopMovement();
                return;
            }

            if (keyboard.mKey.wasPressedThisFrame && uiService.MapRoomIds.Contains(gameService.CurrentRoomId))
                uiService.ToggleMap();

            UpdateDestroyCursor(mouse);

            // ========================================================
            // PLACEMENT MODE
            // ========================================================
            if (isPlacementMode)
            {
                UpdatePlacementPreview();

                if (mouse != null && mouse.rightButton.wasPressedThisFrame)
                {
                    CancelPlacement();
                }

                if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                {
                    Vector2 snappedPosition = placementPreviewRenderer.transform.position;

                    // A plant already stands here: check or harvest it, and keep the seed in hand
                    string plantId = isPlantingSeed && IsInPersonalRoom() ? entityService.FindPlantAt(snappedPosition) : null;
                    if (plantId != null)
                    {
                        ClickWorldObject(plantId);
                        return;
                    }

                    OnItemUsed(snappedPosition);
                    CancelPlacement();
                    // Consume the click: falling through would send a second, unsnapped use
                    return;
                }
            }

            // ========================================================
            // 1. Gather Raw Input States
            // ========================================================
            Vector2 dir = new Vector2(GetHorizontalInput(keyboard), GetVerticalInput(keyboard)).normalized;
            bool isClicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool isMoving = dir != Vector2.zero;

            // Beginner quest "move with WASD or the arrow keys": any first step completes it
            if (isMoving && tutorialService.Step == TutorialStep.Move)
                AsyncHelper.Run(() => tutorialService.CompleteStep(TutorialStep.Move));

            bool isInteract = keyboard.spaceKey.wasPressedThisFrame;
            if (isInteract)
            {
                currentTrigger?.Interact();
                return;
            }

            // ========================================================
            // 2. NORMAL ITEM USAGE
            // ========================================================
            if (isClicked)
            {
                Camera mainCamera = Camera.main;

                if (mainCamera == null)
                    return;

                Vector3 screenMouse = mouse.position.ReadValue();
                screenMouse.z = Mathf.Abs(mainCamera.transform.position.z);
                Vector3 worldMouse = mainCamera.ScreenToWorldPoint(screenMouse);

                // In the player's own room, clicking a placed object picks it up or harvests it instead of using the held item
                if (IsInPersonalRoom())
                {
                    string worldObjectId = entityService.FindWorldObjectAt(worldMouse);
                    if (!string.IsNullOrEmpty(worldObjectId))
                    {
                        ClickWorldObject(worldObjectId);
                        return;
                    }
                }

                OnItemUsed((Vector2)worldMouse);
                return;
            }

            // ========================================================
            // 3. HIGH-FREQUENCY UNRELIABLE CHANNEL (WebSockets / Movement)
            // ========================================================
            EntityAction action = isMoving ? EntityAction.RUN : EntityAction.IDLE;

            if (isMoving)
            {
                // Update local visuals instantly for zero-latency feedback
                EntityDirection facing = Mathf.Abs(dir.x) > Mathf.Abs(dir.y)
                    ? (dir.x > 0 ? EntityDirection.RIGHT : EntityDirection.LEFT)
                    : (dir.y > 0 ? EntityDirection.UP : EntityDirection.DOWN);

                if (visualView != null)
                {
                    visualView.SetDirection(facing);
                    if (!visualView.IsAttacking)
                        visualView.SetAction(action);
                }
            }
            else
            {
                if (visualView != null && !visualView.IsAttacking)
                {
                    visualView.SetAction(EntityAction.IDLE);
                }
            }

            // Network Synchronization (High-frequency channel)
            moveSendTimer += Time.deltaTime;
            bool directionChanged = isMoving && Vector2.SqrMagnitude(dir - lastSentDir) > 0.01f;
            bool stateChanged = isMoving != lastWasMoving;
            bool shouldSend = stateChanged || directionChanged || (isMoving && moveSendTimer >= moveSendRate);

            if (shouldSend)
            {
                moveSendTimer = 0f;
                lastSentDir = dir;
                lastWasMoving = isMoving;
                SyncMovementToServer(dir);
            }
        }

        private void OnDestroy()
        {
            // Inventory Service
            inventoryService.OnSelectedItemChanged -= OnSelectedItemChanged;
        }

        // Position is server-authoritative; the body must never drift on its own
        private void FixedUpdate()
        {
            rb.linearVelocity = Vector2.zero;
        }

        private void StopMovement()
        {
            if (lastWasMoving)
            {
                lastWasMoving = false;
                lastSentDir = Vector2.zero;
                rb.linearVelocity = Vector2.zero;
                SyncMovementToServer(Vector2.zero);
            }
        }

        private float GetHorizontalInput(
            Keyboard keyboard)
        {
            float value = 0f;

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                value -= 1f;

            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                value += 1f;

            return value;
        }

        private float GetVerticalInput(
            Keyboard keyboard)
        {
            float value = 0f;

            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                value -= 1f;

            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                value += 1f;

            return value;
        }

        private void OnSelectedItemChanged(
            string definitionID)
        {
            CancelPlacement();
            if (string.IsNullOrEmpty(definitionID))
                return;

            var definition = definitionService.GetItemDefinition(definitionID);
            if (definition == null || definition.Type != ItemType.Placeable)
                return;

            // Preview what gets placed (seed -> flower), not the item itself
            var placedEntityID = definition.PlaceableConfig?.EntityDefinitionID;
            if (string.IsNullOrEmpty(placedEntityID) || !entityCatalog.TryGet(placedEntityID, out var asset))
                return;

            if (asset == null || asset.icon == null)
                return;

            isPlacementMode = true;
            isPlantingSeed = definitionService.GetEntityDefinition(placedEntityID)?.Components.OfType<PlantDefinitionDTO>().Any() == true;
            placementPreviewRenderer.sprite = isPlantingSeed && asset.growPhases?.Length > 0 ? asset.growPhases[0] : asset.icon;
            placementPreviewRenderer.enabled = true;
        }

        private void UpdatePlacementPreview()
        {
            if (!isPlacementMode || Mouse.current == null)
                return;

            Camera mainCamera = Camera.main;
            if (mainCamera == null)
                return;

            Vector3 screenPosition = Mouse.current.position.ReadValue();
            screenPosition.z = Mathf.Abs(mainCamera.transform.position.z);
            Vector2 worldPosition = mainCamera.ScreenToWorldPoint(screenPosition);
            placementPreviewRenderer.transform.position = GetSnappedPosition(worldPosition);
        }

        private Vector2 GetSnappedPosition(
            Vector2 position)
        {
            // Seeds go in the middle of a soil cell (ItemService.SnapToCellCenter)
            if (isPlantingSeed)
                return new Vector2(Mathf.Floor(position.x) + 0.5f, Mathf.Floor(position.y) + 0.5f);

            return new Vector2(
                Mathf.Round(position.x / Constraint.PLACEMENT_GRID_SIZE) * Constraint.PLACEMENT_GRID_SIZE,
                Mathf.Round(position.y / Constraint.PLACEMENT_GRID_SIZE) * Constraint.PLACEMENT_GRID_SIZE
            );
        }

        private void CancelPlacement()
        {
            isPlacementMode = false;
            placementPreviewRenderer.enabled = false;
        }

        private void SyncMovementToServer(
            Vector2 direction)
        {
            AsyncHelper.Run(async () =>
            {
                await playerService.MoveAsync(direction);
            });
        }

        private void OnItemUsed(
            Vector2 direction)
        {
            AsyncHelper.Run(async () =>
            {
                await inventoryService.UseItem(direction);
            });
        }

        private void ClickWorldObject(
            string entityInstanceId)
        {
            if (IsGrowing(entityInstanceId, out var plant))
                plant.ShowRemainingTime();
            else if (entityInstanceId != pendingPickupId)
                PickUpWorldObject(entityInstanceId);
        }

        private bool IsGrowing(
            string entityInstanceId,
            out PlantView plant)
        {
            var view = entityService.GetView(entityInstanceId);
            plant = view != null ? view.GetComponent<PlantView>() : null;
            return plant != null && !plant.IsRipe;
        }

        private void PickUpWorldObject(
            string entityInstanceId)
        {
            pendingPickupId = entityInstanceId;

            AsyncHelper.Run(async () =>
            {
                try
                {
                    await inventoryService.DestroyWorldObject(entityInstanceId);
                }
                catch
                {
                    // Failed: let the player try this object again
                    pendingPickupId = null;
                    throw;
                }
            });
        }

        private void UpdateDestroyCursor(
            Mouse mouse)
        {
            bool canPick = false;
            Camera mainCamera = Camera.main;

            if (mouse != null && mainCamera != null && !isPlacementMode && IsInPersonalRoom()
                && !uiService.IsPointerOverControl(mouse.position.ReadValue()))
            {
                Vector3 screenMouse = mouse.position.ReadValue();
                screenMouse.z = Mathf.Abs(mainCamera.transform.position.z);
                string worldObjectId = entityService.FindWorldObjectAt(mainCamera.ScreenToWorldPoint(screenMouse));
                canPick = !string.IsNullOrEmpty(worldObjectId) && !IsGrowing(worldObjectId, out _);
            }

            if (canPick)
                cursorService.SetCursor(CursorType.Destroy);
            else if (cursorService.CurrentCursor == CursorType.Destroy)
                cursorService.SetCursor(CursorType.Default);
        }

        private bool IsInPersonalRoom()
        {
            var ownership = playerService.Runtime?.Components.OfType<OwnershipInstanceDTO>().FirstOrDefault();
            return ownership != null && ownership.PersonalRoomID == gameService.CurrentRoomSpatialId;
        }

        private bool IsTyping()
        {
            if (EventSystem.current == null) return false;
            var selected = EventSystem.current.currentSelectedGameObject;
            return selected != null && selected.GetComponent<TMP_InputField>() != null;
        }

        private void OnTriggerEnter2D(
            Collider2D other)
        {
            if (other.TryGetComponent(out TriggerView trigger))
            {
                currentTrigger = trigger;
            }
        }

        private void OnTriggerExit2D(
            Collider2D other)
        {
            if (other.TryGetComponent(out TriggerView trigger))
            {
                if (currentTrigger == trigger)
                    currentTrigger = null;
            }
        }
        #endregion
    }
}