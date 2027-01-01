using Assets.Source.Core;
using Assets.Source.Service;
using Assets.Source.UI.Component.QuestProgress;
using Contract.DTO.Runtime.EntityDomain.Component;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Assets.Source.UI.Feature.HUD
{
    public class EconomicView : MonoBehaviour
    {
        #region Attributes
        [Header("References")]
        [SerializeField] private TMP_Text moneyText;
        [SerializeField] private TMP_Text diamondText;

        [Header("Count")]
        [SerializeField] private float secondsPerStep = 0.02f;
        [SerializeField] private float maxCountDuration = 1.5f;
        [SerializeField] private float shakeStrength = 3f;

        [Header("Sound")]
        [SerializeField] private AudioClip[] countSounds; // played back to back at random until the count is done

        [Header("Blink (money gained)")]
        [SerializeField] private MushroomParticle blinkPrefab; // set its speed and gravity to 0 for a still blink
        [SerializeField] private float blinkInterval = 0.06f;
        [SerializeField] private Vector2 blinkPadding = new(20f, 10f);

        private PlayerService playerService;
        private AudioService audioService;

        private bool initialized;
        private int countFrom;
        private int countTarget;
        private int shownMoney;
        private float countDuration;
        private float countElapsed;
        private float blinkTimer;
        private float soundTimer;
        private Vector2 moneyTextPosition;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            playerService = ServiceProvider.Get<PlayerService>();
            audioService = ServiceProvider.Get<AudioService>();
            moneyTextPosition = moneyText.rectTransform.anchoredPosition;

            // Player Service
            playerService.OnEconomicSync += EconomicSync;

            EconomicSync();
        }

        private void OnDestroy()
        {
            // Player Service
            playerService.OnEconomicSync -= EconomicSync;
        }

        private void Update()
        {
            // Runs even when idle so the current coin sound always finishes before another starts
            soundTimer -= Time.unscaledDeltaTime;

            if (shownMoney == countTarget)
                return;

            countElapsed += Time.unscaledDeltaTime;
            float t = countDuration > 0f ? Mathf.Clamp01(countElapsed / countDuration) : 1f;

            SetShown(Mathf.RoundToInt(Mathf.Lerp(countFrom, countTarget, t)));

            // When the last coin sound ends, start another random one; none start once the count is done
            if (soundTimer <= 0f && countSounds != null && countSounds.Length > 0)
            {
                var clip = countSounds[Random.Range(0, countSounds.Length)];
                audioService?.PlayUI(clip);
                soundTimer = clip != null ? clip.length : 0f;
            }

            // Shake while counting, back to rest once the goal is reached
            moneyText.rectTransform.anchoredPosition = shownMoney == countTarget
                ? moneyTextPosition
                : moneyTextPosition + Random.insideUnitCircle * shakeStrength;

            // Blinks only while counting up, and stop as soon as the goal is reached
            if (countTarget > countFrom && shownMoney != countTarget)
            {
                blinkTimer -= Time.unscaledDeltaTime;
                if (blinkTimer <= 0f)
                {
                    blinkTimer = blinkInterval;
                    SpawnBlink();
                }
            }
        }

        private void EconomicSync()
        {
            var economic = playerService?.Runtime?.Components?.OfType<EconomicInstanceDTO>().FirstOrDefault();
            int money = economic?.CurrentMoney ?? 0;

            if (diamondText != null)
                diamondText.text = (economic?.CurrentDiamond ?? 0).ToString();

            // First value (load) shows straight away instead of counting up from 0
            if (!initialized)
            {
                initialized = true;
                countFrom = countTarget = money;
                SetShown(money);
                return;
            }

            // A new change mid-count continues from the number currently shown
            countFrom = shownMoney;
            countTarget = money;
            countElapsed = 0f;
            blinkTimer = 0f;
            countDuration = Mathf.Min(Mathf.Abs(countTarget - countFrom) * secondsPerStep, maxCountDuration);
        }

        private void SetShown(
            int money)
        {
            shownMoney = money;
            moneyText.text = money.ToString();
        }

        private void SpawnBlink()
        {
            if (blinkPrefab == null)
                return;

            var textRect = moneyText.rectTransform;
            var area = textRect.rect;
            var localPoint = new Vector3(
                Random.Range(area.xMin - blinkPadding.x, area.xMax + blinkPadding.x),
                Random.Range(area.yMin - blinkPadding.y, area.yMax + blinkPadding.y),
                0f);

            // Sibling of the text, not its child, so blinks don't shake along with the number
            var blink = Instantiate(blinkPrefab, textRect.parent);
            blink.transform.position = textRect.TransformPoint(localPoint);
        }
        #endregion
    }
}