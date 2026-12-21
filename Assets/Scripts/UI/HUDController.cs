using UnityEngine;
using UnityEngine.UIElements;
using DungeonSurvivor.Player;
using DungeonSurvivor.Combat;
using DungeonSurvivor.Waves;
using DungeonSurvivor.Core;
using DungeonSurvivor.Cards;
using DungeonSurvivor.Enemies;

namespace DungeonSurvivor.UI
{
    [RequireComponent(typeof(UIDocument))]
    public class HUDController : MonoBehaviour
    {
        private const string PipClass = "hud-pip";
        private const string PipFilledClass = "hud-pip--filled";
        private const string PipLastClass = "hud-pip--last";
        private const string PipPulseClass = "hud-pip--pulse";
        private const string EmblemReadyClass = "hud-emblem--ready";
        private const string EnemyBarVisibleClass = "hud-enemy-bar--visible";
        private const string CountdownVisibleClass = "hud-countdown--visible";
        private const string CountdownThumpClass = "hud-countdown--thump";
        private const string CountdownUrgentClass = "hud-countdown--urgent";
        private const string CountdownBossClass = "hud-countdown--boss";
        private const string BossVisibleClass = "hud-boss--visible";
        private const string BossTitleVisibleClass = "hud-boss-title--visible";

        [SerializeField] private WaveManager waveManager;
        [SerializeField] private AltarManager altarManager;
        [SerializeField] private ShopCountdown shopCountdown;

        [SerializeField] private float bossTitleSeconds = 3f;
        [SerializeField] private float countdownThumpSeconds = 0.15f;

        [SerializeField] private float enemyTargetRange = 60f;

        [SerializeField] private float emblemPulseSeconds = 0.18f;
        [SerializeField] private float pipPulseSeconds = 0.15f;

        private UIDocument document;
        private VisualElement root;
        private VisualElement emblem;
        private VisualElement emblemFillClip;
        private VisualElement healthBarFill;
        private VisualElement chargeMeterContainer;
        private VisualElement[] chargePips;
        private VisualElement enemyBar;
        private VisualElement enemyBarFill;
        private VisualElement enemyGlowTrack;
        private VisualElement centerAnchor;
        private Label waveLabel;
        private Label enemiesLabel;
        private Label essenceLabel;
        private Label upgradesLabel;
        private VisualElement countdown;
        private Label countdownCaption;
        private Label countdownNumber;
        private Label countdownHint;
        private VisualElement bossBar;
        private Label bossName;
        private VisualElement bossFill;
        private VisualElement bossLag;
        private Label bossTitle;

        private Enemy currentBoss;

        private PlayerHealth playerHealth;
        private PlayerController playerController;
        private ChargeMeter chargeMeter;
        private EssenceWallet essenceWallet;
        private Camera playerCamera;

        private float lastDashReadiness = 1f;
        private int lastFilledSlots;

        private void Awake()
        {
            document = GetComponent<UIDocument>();
            BindUi();

            GameObject playerGo = GameObject.FindWithTag("Player");
            if (playerGo != null)
            {
                playerHealth = playerGo.GetComponent<PlayerHealth>();
                playerController = playerGo.GetComponent<PlayerController>();
                chargeMeter = playerGo.GetComponent<ChargeMeter>();
                essenceWallet = playerGo.GetComponent<EssenceWallet>();
            }

            playerCamera = Camera.main;

            BuildChargePips();
        }

        private void BindUi()
        {
            root = document.rootVisualElement;

            emblem = root.Q<VisualElement>("Emblem");
            emblemFillClip = root.Q<VisualElement>("EmblemFillClip");
            healthBarFill = root.Q<VisualElement>("HealthBarFill");
            chargeMeterContainer = root.Q<VisualElement>("ChargeMeterContainer");
            enemyBar = root.Q<VisualElement>("EnemyBar");
            enemyBarFill = root.Q<VisualElement>("EnemyBarFill");
            enemyGlowTrack = root.Q<VisualElement>("EnemyGlowTrack");
            centerAnchor = root.Q<VisualElement>("CenterAnchor");
            waveLabel = root.Q<Label>("WaveLabel");
            enemiesLabel = root.Q<Label>("EnemiesLabel");
            essenceLabel = root.Q<Label>("EssenceLabel");
            upgradesLabel = root.Q<Label>("UpgradesLabel");
            countdown = root.Q<VisualElement>("Countdown");
            countdownCaption = root.Q<Label>("CountdownCaption");
            countdownNumber = root.Q<Label>("CountdownNumber");
            countdownHint = root.Q<Label>("CountdownHint");
            bossBar = root.Q<VisualElement>("BossBar");
            bossName = root.Q<Label>("BossName");
            bossFill = root.Q<VisualElement>("BossBarFill");
            bossLag = root.Q<VisualElement>("BossBarLag");
            bossTitle = root.Q<Label>("BossTitle");

            if (currentBoss != null)
            {
                bossName.text = currentBoss.DisplayName;
            }
        }

        private void OnEnable()
        {
            if (chargeMeter != null)
            {
                chargeMeter.OnFilledSlotsChanged += RefreshChargePips;
                chargeMeter.OnMaxSlotsChanged += HandleMaxSlotsChanged;
            }

            if (waveManager != null)
            {
                waveManager.OnBossSpawned += HandleBossSpawned;
            }

            if (shopCountdown != null)
            {
                shopCountdown.OnThump += HandleThump;
            }
        }

        private void OnDisable()
        {
            if (chargeMeter != null)
            {
                chargeMeter.OnFilledSlotsChanged -= RefreshChargePips;
                chargeMeter.OnMaxSlotsChanged -= HandleMaxSlotsChanged;
            }

            if (waveManager != null)
            {
                waveManager.OnBossSpawned -= HandleBossSpawned;
            }

            if (shopCountdown != null)
            {
                shopCountdown.OnThump -= HandleThump;
            }
        }

        private void HandleMaxSlotsChanged(int _)
        {
            BuildChargePips();
        }

        private void BuildChargePips()
        {
            if (chargeMeter == null)
            {
                return;
            }

            chargeMeterContainer.Clear();

            chargePips = new VisualElement[chargeMeter.MaxSlots];
            for (int i = 0; i < chargePips.Length; i++)
            {
                VisualElement pip = new VisualElement();
                pip.AddToClassList(PipClass);
                pip.pickingMode = PickingMode.Ignore;
                chargeMeterContainer.Add(pip);
                chargePips[i] = pip;
            }

            chargePips[chargePips.Length - 1].AddToClassList(PipLastClass);

            lastFilledSlots = chargeMeter.FilledSlots;
            RefreshChargePips(lastFilledSlots);
        }

        private void RefreshChargePips(int filledSlots)
        {
            if (chargePips == null)
            {
                return;
            }

            for (int i = 0; i < chargePips.Length; i++)
            {
                chargePips[i].EnableInClassList(PipFilledClass, i < filledSlots);
            }

            for (int i = lastFilledSlots; i < filledSlots && i < chargePips.Length; i++)
            {
                PulsePip(chargePips[i]);
            }

            lastFilledSlots = filledSlots;
        }

        private void PulsePip(VisualElement pip)
        {
            pip.AddToClassList(PipPulseClass);

            pip.schedule.Execute(() => pip.RemoveFromClassList(PipPulseClass))
                .StartingIn((long)(pipPulseSeconds * 1000f));
        }

        private void Update()
        {
            if (document.rootVisualElement != null && document.rootVisualElement != root)
            {
                BindUi();
                BuildChargePips();
            }

            UpdateHealthBar();
            UpdateDashEmblem();
            UpdateCrosshairVisibility();
            UpdateEnemyBar();
            UpdateRunInfo();
            UpdateBossBar();
            UpdateCountdown();
        }

        private void HandleBossSpawned(Enemy boss)
        {
            currentBoss = boss;
            bossName.text = boss.DisplayName;

            bossFill.style.width = Length.Percent(100f);
            bossLag.style.width = Length.Percent(100f);

            bossTitle.text = boss.DisplayName;
            bossTitle.AddToClassList(BossTitleVisibleClass);
            bossTitle.schedule.Execute(() => bossTitle.RemoveFromClassList(BossTitleVisibleClass))
                .StartingIn((long)(bossTitleSeconds * 1000f));
        }

        private void UpdateBossBar()
        {
            bool alive = currentBoss != null && !currentBoss.IsDead;
            bossBar.EnableInClassList(BossVisibleClass, alive);

            if (currentBoss == null)
            {
                return;
            }

            float fraction = currentBoss.MaxHealth > 0f ? currentBoss.CurrentHealth / currentBoss.MaxHealth : 0f;
            bossFill.style.width = Length.Percent(fraction * 100f);
            bossLag.style.width = Length.Percent(fraction * 100f);
        }

        private void UpdateCountdown()
        {
            bool shopOpen = altarManager != null && altarManager.IsOpen;
            bool active = waveManager != null && waveManager.IsShopTimerActive && !shopOpen;
            countdown.EnableInClassList(CountdownVisibleClass, active);

            if (!active)
            {
                countdownNumber.RemoveFromClassList(CountdownUrgentClass);
                return;
            }

            countdownNumber.text = Mathf.CeilToInt(waveManager.ShopTimeRemaining).ToString();

            Enemy nextBoss = waveManager.NextBoss;
            countdown.EnableInClassList(CountdownBossClass, nextBoss != null);
            countdownCaption.text = nextBoss != null ? nextBoss.DisplayName + " approaches in" : "Next wave in";

            bool canSkip = CountdownSkipZone.ActiveCount > 0 && waveManager.CanSkipShopTimer;
            countdownHint.style.display = canSkip ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void HandleThump(int secondsLeft, bool urgent)
        {
            countdownNumber.EnableInClassList(CountdownUrgentClass, urgent);

            countdownNumber.AddToClassList(CountdownThumpClass);
            countdownNumber.schedule.Execute(() => countdownNumber.RemoveFromClassList(CountdownThumpClass))
                .StartingIn((long)(countdownThumpSeconds * 1000f));
        }

        private void UpdateHealthBar()
        {
            if (playerHealth == null)
            {
                return;
            }

            float fraction = playerHealth.MaxHealth > 0f
                ? playerHealth.CurrentHealth / playerHealth.MaxHealth
                : 0f;

            healthBarFill.style.width = Length.Percent(fraction * 100f);
        }

        private void UpdateDashEmblem()
        {
            if (playerController == null)
            {
                return;
            }

            float readiness = playerController.DashReadiness;
            emblemFillClip.style.height = Length.Percent(readiness * 100f);

            if (lastDashReadiness < 1f && readiness >= 1f)
            {
                emblem.AddToClassList(EmblemReadyClass);

                emblem.schedule.Execute(() => emblem.RemoveFromClassList(EmblemReadyClass))
                    .StartingIn((long)(emblemPulseSeconds * 1000f));
            }

            lastDashReadiness = readiness;
        }

        private void UpdateCrosshairVisibility()
        {
            centerAnchor.style.display = GameplayInputLock.IsLocked ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void UpdateEnemyBar()
        {
            IHealthInfo target = FindTargetUnderCrosshair();

            bool isBoss = target is Enemy enemy && enemy.IsBoss;
            bool show = target != null && target.CurrentHealth > 0f && !isBoss;

            enemyBar.EnableInClassList(EnemyBarVisibleClass, show);

            if (show)
            {
                float fraction = target.MaxHealth > 0f ? target.CurrentHealth / target.MaxHealth : 0f;
                enemyBarFill.style.width = Length.Percent(fraction * 100f);
                enemyGlowTrack.style.width = Length.Percent(fraction * 100f);
            }
        }

        private IHealthInfo FindTargetUnderCrosshair()
        {
            if (playerCamera == null)
            {
                return null;
            }

            Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            if (!Physics.Raycast(ray, out RaycastHit hit, enemyTargetRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return null;
            }

            return hit.collider.GetComponentInParent<IHealthInfo>();
        }

        private void UpdateRunInfo()
        {
            if (waveManager != null)
            {
                string room = waveManager.TotalRooms > 1 ? "Room " + waveManager.CurrentRoomNumber + "  -  " : "";
                waveLabel.text = waveManager.IsWaitingForNextRoom
                    ? "The gate is open"
                    : room + "Wave " + waveManager.CurrentWaveNumber + " / " + waveManager.TotalWaves;
                enemiesLabel.text = "Enemies: " + waveManager.EnemiesRemaining;
            }

            if (essenceWallet != null)
            {
                essenceLabel.text = "Essence: " + essenceWallet.CurrentEssence;
            }

            int waiting = altarManager != null ? altarManager.PendingOfferCount : 0;
            bool showReminder = waiting > 0 && !altarManager.IsOpen;
            upgradesLabel.style.display = showReminder ? DisplayStyle.Flex : DisplayStyle.None;
            if (showReminder)
            {
                upgradesLabel.text = waiting + (waiting == 1 ? " upgrade waiting [G]" : " upgrades waiting [G]");
            }
        }
    }
}
