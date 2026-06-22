using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ZeroMinute
{
    public sealed class UIController : MonoBehaviour
    {
        public static UIController Instance { get; private set; }

        private Font font;
        private Canvas canvas;
        private Text healthText;
        private Text resourceText;
        private Text objectiveText;
        private Text phaseText;
        private Text timerText;
        private Text promptText;
        private Text messageText;
        private Text floatingText;
        private Text layerRuleText;
        private Text navigationText;
        private Text taskText;
        private Image healthFill;
        private Image phaseFill;
        private Image damageOverlay;
        private GameObject briefingPanel;
        private GameObject taskPanel;
        private GameObject pausePanel;
        private GameObject shopPanel;
        private GameObject gameOverPanel;
        private GameObject winPanel;
        private Text shopStatus;
        private Text shopResult;
        private Text winStats;
        private Coroutine messageRoutine;
        private Coroutine floatingRoutine;
        private Coroutine damageRoutine;
        private PlayerStats shopStats;
        private string currentObjective = "Задача загружается...";
        private string currentLayerRule = "СЛОЙ: НАСТОЯЩЕЕ";
        private string currentNavigation = "Маршрут рассчитывается...";
        private float navigationRefreshTimer;

        public bool ShopOpen => shopPanel != null && shopPanel.activeSelf;
        public bool PauseOpen => pausePanel != null && pausePanel.activeSelf;
        public bool BriefingOpen => briefingPanel != null && briefingPanel.activeSelf;

        private void Awake()
        {
            Instance = this;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildInterface();
        }

        private void BuildInterface()
        {
            EnsureEventSystem();

            GameObject canvasObject = new GameObject("Game HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            CreateHud();
            CreateTaskPanel();
            CreateBriefingPanel();
            CreatePausePanel();
            CreateShopPanel();
            CreateGameOverPanel();
            CreateWinPanel();

            damageOverlay = CreateImage("Damage Flash", canvas.transform, new Color(0.7f, 0.02f, 0.04f, 0f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            damageOverlay.raycastTarget = false;
            damageOverlay.transform.SetAsLastSibling();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.H))
            {
                if (briefingPanel != null && briefingPanel.activeSelf)
                {
                    HideBriefing();
                }
                else if (!PauseOpen && !ShopOpen)
                {
                    ShowBriefing();
                }
            }

            bool canShowTask = !PauseOpen && !ShopOpen && !BriefingOpen;
            bool shouldShowTask = canShowTask && Input.GetKey(KeyCode.Tab);
            if (taskPanel != null && taskPanel.activeSelf != shouldShowTask)
            {
                taskPanel.SetActive(shouldShowTask);
                if (shouldShowTask)
                {
                    RefreshTaskPanel();
                    taskPanel.transform.SetAsLastSibling();
                }
            }

            navigationRefreshTimer -= Time.unscaledDeltaTime;
            if (navigationRefreshTimer <= 0f)
            {
                navigationRefreshTimer = 0.15f;
                RefreshNavigation();
            }
        }

        private void CreateHud()
        {
            GameObject topBar = CreatePanel("Top Bar", canvas.transform, new Color(0.015f, 0.025f, 0.05f, 0.82f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -124f), Vector2.zero);

            objectiveText = CreateText("Objective", topBar.transform, "ЦЕЛЬ", 21, TextAnchor.MiddleLeft,
                new Color(0.76f, 0.94f, 1f), new Vector2(0f, 0f), new Vector2(0.67f, 1f),
                new Vector2(30f, 8f), new Vector2(-8f, -8f));
            timerText = CreateText("Timer", topBar.transform, "00:00", 30, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.67f, 0f), new Vector2(0.82f, 1f),
                Vector2.zero, Vector2.zero);
            resourceText = CreateText("Resources", topBar.transform, "ОСКОЛКИ 0   ЯДРА 0/3", 25, TextAnchor.MiddleRight,
                new Color(1f, 0.78f, 0.28f), new Vector2(0.81f, 0f), new Vector2(1f, 1f),
                Vector2.zero, new Vector2(-24f, 0f));

            navigationText = CreateText("Navigation", canvas.transform,
                "БЛИЖАЙШАЯ ЦЕЛЬ: маршрут рассчитывается...", 21, TextAnchor.MiddleCenter,
                new Color(0.45f, 0.95f, 1f), new Vector2(0.2f, 1f), new Vector2(0.8f, 1f),
                new Vector2(0f, -164f), new Vector2(0f, -126f));
            navigationText.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.9f);

            CreateBar(new Vector2(25f, 25f), new Vector2(360f, 38f), new Color(0.12f, 0.14f, 0.18f, 0.9f),
                new Color(0.88f, 0.15f, 0.22f), out healthFill, out healthText, "ЗДОРОВЬЕ");
            CreateBar(new Vector2(25f, 72f), new Vector2(360f, 32f), new Color(0.12f, 0.14f, 0.18f, 0.9f),
                new Color(0.08f, 0.8f, 1f), out phaseFill, out phaseText, "ЭХО ЗАБЛОКИРОВАНО");
            layerRuleText = CreateText("Layer Rule", canvas.transform,
                "СЛОЙ: НАСТОЯЩЕЕ • БЕЛЫЕ ПРЕГРАДЫ ТВЁРДЫЕ • ГОЛУБЫЕ СУЩЕСТВУЮТ В ЭХО",
                17, TextAnchor.LowerLeft, new Color(0.7f, 0.9f, 1f, 0.9f),
                Vector2.zero, Vector2.zero, new Vector2(25f, 112f), new Vector2(780f, 145f));

            promptText = CreateText("Prompt", canvas.transform, string.Empty, 27, TextAnchor.MiddleCenter,
                new Color(1f, 0.88f, 0.45f), new Vector2(0.3f, 0f), new Vector2(0.7f, 0f),
                new Vector2(0f, 82f), new Vector2(0f, 132f));

            messageText = CreateText("Message", canvas.transform, string.Empty, 29, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.18f, 0.66f), new Vector2(0.82f, 0.82f),
                Vector2.zero, Vector2.zero);
            messageText.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);

            floatingText = CreateText("Floating", canvas.transform, string.Empty, 34, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.25f, 0.48f), new Vector2(0.75f, 0.63f),
                Vector2.zero, Vector2.zero);

            Text crosshair = CreateText("Crosshair", canvas.transform, "+", 28, TextAnchor.MiddleCenter,
                new Color(0.88f, 0.98f, 1f, 0.8f), new Vector2(0.48f, 0.48f), new Vector2(0.52f, 0.52f),
                Vector2.zero, Vector2.zero);
            crosshair.raycastTarget = false;

            Text controls = CreateText("Controls", canvas.transform,
                "WASD — движение  •  SHIFT — бег  •  SPACE — прыжок  •  Q — слой  •  F — импульс  •  TAB — задача  •  ESC — пауза",
                18, TextAnchor.LowerCenter, new Color(0.65f, 0.75f, 0.82f, 0.78f),
                new Vector2(0.08f, 0f), new Vector2(0.92f, 0f), new Vector2(0f, 8f), new Vector2(0f, 40f));
            controls.raycastTarget = false;
        }

        private void CreateTaskPanel()
        {
            taskPanel = CreatePanel(
                "Current Task Panel",
                canvas.transform,
                new Color(0.01f, 0.035f, 0.065f, 0.96f),
                new Vector2(0.2f, 0.23f),
                new Vector2(0.8f, 0.77f),
                Vector2.zero,
                Vector2.zero);
            Outline outline = taskPanel.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.75f, 0.95f, 0.75f);
            outline.effectDistance = new Vector2(3f, -3f);

            CreateText(
                "Task Title",
                taskPanel.transform,
                "ТЕКУЩАЯ ЗАДАЧА",
                38,
                TextAnchor.UpperCenter,
                new Color(0.35f, 0.92f, 1f),
                new Vector2(0.08f, 0.76f),
                new Vector2(0.92f, 0.94f),
                Vector2.zero,
                Vector2.zero);
            taskText = CreateText(
                "Task Details",
                taskPanel.transform,
                string.Empty,
                24,
                TextAnchor.MiddleLeft,
                Color.white,
                new Vector2(0.1f, 0.15f),
                new Vector2(0.9f, 0.76f),
                Vector2.zero,
                Vector2.zero);
            CreateText(
                "Task Footer",
                taskPanel.transform,
                "Отпустите TAB, чтобы закрыть",
                19,
                TextAnchor.LowerCenter,
                new Color(0.65f, 0.75f, 0.82f),
                new Vector2(0.1f, 0.04f),
                new Vector2(0.9f, 0.14f),
                Vector2.zero,
                Vector2.zero);
            taskPanel.SetActive(false);
        }

        private void CreateBriefingPanel()
        {
            briefingPanel = CreateModal(
                "Briefing Panel",
                "ЧТО СЛУЧИЛОСЬ?\n<color=#66E7FF>Город потерял следующую минуту</color>");

            CreateText(
                "Briefing Text",
                briefingPanel.transform,
                "В 00:00 Башня Времени раскололась. Три её ядра упали в районы, " +
                "а улицы застряли между НАСТОЯЩИМ и ЭХО.\n\n" +
                "<color=#FFD166>ВАША ЦЕЛЬ</color>\n" +
                "1. На площади найдите голубой терминал и нажмите E — он откроет ЭХО.\n" +
                "2. Следуйте за высокими световыми маяками в Рынок, Архив и Литейную. В каждом районе активируйте ДВА якоря.\n" +
                "3. После двух якорей отдельный маяк отметит открытое хранилище: заберите ЯДРО ЧАСОВ.\n" +
                "4. Башня — финал. Её метка видна сразу, но северная печать откроется только после сбора всех 3 ядер.\n\n" +
                "<color=#66E7FF>ИНСТРУМЕНТЫ</color>\n" +
                "Q — сменить Настоящее/ЭХО: некоторые стены исчезают, но энергия расходуется.\n" +
                "F — импульс: временно оглушает красных Смотрителей.\n" +
                "Золотые осколки тратятся в Мнемо-кассе на здоровье, скорость и ЭХО.\n\n" +
                "WASD — движение • Shift — бег • Space — прыжок • E — действие • H — эта памятка",
                23,
                TextAnchor.MiddleLeft,
                Color.white,
                new Vector2(0.08f, 0.18f),
                new Vector2(0.92f, 0.72f),
                Vector2.zero,
                Vector2.zero);

            AddModalButton(briefingPanel, "ПОНЯТНО — НАЧАТЬ", new Vector2(0f, -315f), HideBriefing);
            briefingPanel.SetActive(false);
        }

        private void CreatePausePanel()
        {
            pausePanel = CreateModal("Pause Panel", "ПАУЗА\n<color=#66E7FF>Нулевая минута терпелива</color>");
            AddModalButton(pausePanel, "ПРОДОЛЖИТЬ", new Vector2(0f, 50f), () => GetComponent<PauseMenu>()?.Resume());
            AddModalButton(pausePanel, "СОХРАНИТЬ", new Vector2(0f, -20f), () => SaveSystem.Instance?.SaveCurrentState());
            AddModalButton(pausePanel, "ЗАГРУЗИТЬ", new Vector2(0f, -90f), () =>
            {
                Time.timeScale = 1f;
                SaveSystem.Instance?.LoadGame();
                GetComponent<PauseMenu>()?.Resume();
            });
            AddModalButton(pausePanel, "ЗАНОВО", new Vector2(0f, -160f), RestartScene);
            AddModalButton(pausePanel, "В МЕНЮ", new Vector2(0f, -230f), LoadMainMenu);
            pausePanel.SetActive(false);
        }

        private void CreateShopPanel()
        {
            shopPanel = CreateModal("Shop Panel", "ТЕРМИНАЛ «МНЕМО-КАССА»\n<color=#FFD166>Осколки можно обменять на устойчивость</color>");
            shopStatus = CreateText("Shop Status", shopPanel.transform, string.Empty, 23, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.1f, 0.61f), new Vector2(0.9f, 0.7f), Vector2.zero, Vector2.zero);
            shopResult = CreateText("Shop Result", shopPanel.transform,
                "Выберите улучшение. Изменение параметров появится здесь.",
                21, TextAnchor.MiddleCenter, new Color(0.35f, 0.92f, 1f),
                new Vector2(0.12f, 0.53f), new Vector2(0.88f, 0.6f), Vector2.zero, Vector2.zero);
            AddModalButton(shopPanel, "УСИЛИТЬ ЗДОРОВЬЕ", new Vector2(0f, -35f), () =>
            {
                Shop.Instance?.BuyHealth();
                RefreshShop();
            });
            AddModalButton(shopPanel, "СИНХРОНИЗИРОВАТЬ ШАГ", new Vector2(0f, -110f), () =>
            {
                Shop.Instance?.BuySpeed();
                RefreshShop();
            });
            AddModalButton(shopPanel, "РАСШИРИТЬ КОНТУР ЭХО", new Vector2(0f, -185f), () =>
            {
                Shop.Instance?.BuyPhase();
                RefreshShop();
            });
            AddModalButton(shopPanel, "ЗАКРЫТЬ", new Vector2(0f, -285f), HideShop);
            shopPanel.SetActive(false);
        }

        private void CreateGameOverPanel()
        {
            gameOverPanel = CreateModal("Game Over Panel", "ОТПЕЧАТОК РАЗРУШЕН\n<color=#FF5D73>Город возвращает вас к последней устойчивой секунде</color>");
            AddModalButton(gameOverPanel, "ВОЗРОДИТЬСЯ", new Vector2(0f, -30f), () => ZeroMinuteGame.Instance?.Respawn());
            AddModalButton(gameOverPanel, "НАЧАТЬ ЗАНОВО", new Vector2(0f, -110f), RestartScene);
            AddModalButton(gameOverPanel, "В МЕНЮ", new Vector2(0f, -190f), LoadMainMenu);
            gameOverPanel.SetActive(false);
        }

        private void CreateWinPanel()
        {
            winPanel = CreateModal("Win Panel",
                "01:00\n<color=#66F2D5>БАШНЯ СНОВА СЧИТАЕТ ВРЕМЯ</color>\nКвартал запомнил ваше прохождение.");
            winStats = CreateText("Win Stats", winPanel.transform, string.Empty, 25, TextAnchor.MiddleCenter,
                new Color(1f, 0.83f, 0.42f), new Vector2(0.2f, 0.42f), new Vector2(0.8f, 0.56f),
                Vector2.zero, Vector2.zero);
            AddModalButton(winPanel, "ПРОЙТИ ЕЩЁ РАЗ", new Vector2(0f, -155f), () =>
            {
                SaveSystem.ResetProgress();
                RestartScene();
            });
            AddModalButton(winPanel, "В МЕНЮ", new Vector2(0f, -235f), LoadMainMenu);
            winPanel.SetActive(false);
        }

        private GameObject CreateModal(string name, string title)
        {
            GameObject panel = CreatePanel(name, canvas.transform, new Color(0.01f, 0.02f, 0.045f, 0.96f),
                new Vector2(0.18f, 0.11f), new Vector2(0.82f, 0.89f), Vector2.zero, Vector2.zero);
            Outline outline = panel.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.75f, 0.95f, 0.7f);
            outline.effectDistance = new Vector2(3f, -3f);
            CreateText("Title", panel.transform, title, 40, TextAnchor.UpperCenter, Color.white,
                new Vector2(0.08f, 0.7f), new Vector2(0.92f, 0.94f), Vector2.zero, Vector2.zero);
            return panel;
        }

        private void AddModalButton(GameObject panel, string label, Vector2 offset, UnityEngine.Events.UnityAction action)
        {
            Button button = CreateButton(label, panel.transform, label, action);
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(520f, 58f);
            rect.anchoredPosition = offset;
        }

        private void CreateBar(Vector2 position, Vector2 size, Color background, Color fillColor,
            out Image fill, out Text label, string initialText)
        {
            GameObject root = CreatePanel(initialText + " Bar", canvas.transform, background,
                Vector2.zero, Vector2.zero, position, position + size);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = rootRect.anchorMax = Vector2.zero;
            rootRect.pivot = Vector2.zero;
            rootRect.sizeDelta = size;
            rootRect.anchoredPosition = position;

            fill = CreateImage("Fill", root.transform, fillColor, Vector2.zero, Vector2.one,
                new Vector2(4f, 4f), new Vector2(-4f, -4f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 1f;
            label = CreateText("Label", root.transform, initialText, 20, TextAnchor.MiddleLeft, Color.white,
                Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-8f, 0f));
        }

        public void SetHealth(int current, int max)
        {
            if (healthFill != null) healthFill.fillAmount = max > 0 ? current / (float)max : 0f;
            if (healthText != null) healthText.text = $"ЗДОРОВЬЕ  {current}/{max}";
        }

        public void SetPhase(float current, float max, bool echo, bool unlocked)
        {
            if (phaseFill != null) phaseFill.fillAmount = max > 0 ? current / max : 0f;
            if (phaseText != null)
            {
                phaseText.text = unlocked
                    ? $"{(echo ? "СЛОЙ ЭХО" : "НАСТОЯЩЕЕ")}  {Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}"
                    : "ЭХО ЗАБЛОКИРОВАНО";
            }

            currentLayerRule = !unlocked
                ? "ЭХО заблокировано: найдите голубой терминал на площади."
                : echo
                    ? "СЛОЙ: ЭХО — ГОЛУБЫЕ ПРЕГРАДЫ ТВЁРДЫЕ, БЕЛЫЕ ИСЧЕЗЛИ"
                    : "СЛОЙ: НАСТОЯЩЕЕ — БЕЛЫЕ ПРЕГРАДЫ ТВЁРДЫЕ, ГОЛУБЫЕ ИСЧЕЗЛИ";

            if (layerRuleText != null) layerRuleText.text = currentLayerRule;
            RefreshTaskPanel();
        }

        public void SetResources(int shards, int cores)
        {
            if (resourceText != null) resourceText.text = $"ОСКОЛКИ {shards}   ЯДРА {cores}/3";
            RefreshShop();
        }

        public void SetObjective(string objective)
        {
            currentObjective = objective;
            if (objectiveText != null) objectiveText.text = objective;
            RefreshTaskPanel();
        }

        public void SetTimer(float time)
        {
            if (timerText == null) return;
            int minutes = Mathf.FloorToInt(time / 60f);
            int seconds = Mathf.FloorToInt(time % 60f);
            timerText.text = $"{minutes:00}:{seconds:00}";
        }

        public void SetPrompt(string prompt)
        {
            if (promptText != null) promptText.text = prompt;
        }

        public void ShowMessage(string message, float duration)
        {
            if (messageRoutine != null) StopCoroutine(messageRoutine);
            messageRoutine = StartCoroutine(MessageRoutine(message, duration));
        }

        public void ClearMessage()
        {
            if (messageRoutine != null) StopCoroutine(messageRoutine);
            messageRoutine = null;
            if (messageText != null)
            {
                messageText.text = string.Empty;
                messageText.color = Color.white;
            }
        }

        private IEnumerator MessageRoutine(string message, float duration)
        {
            messageText.text = message;
            messageText.color = Color.white;
            yield return new WaitForSecondsRealtime(duration);
            float fade = 1f;
            while (fade > 0f)
            {
                fade -= Time.unscaledDeltaTime * 2f;
                messageText.color = new Color(1f, 1f, 1f, fade);
                yield return null;
            }
            messageText.text = string.Empty;
            messageRoutine = null;
        }

        public void ShowFloating(string message, Color color)
        {
            if (floatingRoutine != null) StopCoroutine(floatingRoutine);
            floatingRoutine = StartCoroutine(FloatingRoutine(message, color));
        }

        private IEnumerator FloatingRoutine(string message, Color color)
        {
            floatingText.text = message;
            floatingText.color = color;
            RectTransform rect = floatingText.rectTransform;
            rect.anchoredPosition = Vector2.zero;
            float elapsed = 0f;
            while (elapsed < 1.2f)
            {
                elapsed += Time.unscaledDeltaTime;
                rect.anchoredPosition += Vector2.up * 24f * Time.unscaledDeltaTime;
                floatingText.color = new Color(color.r, color.g, color.b, 1f - elapsed / 1.2f);
                yield return null;
            }
            floatingText.text = string.Empty;
            floatingRoutine = null;
        }

        public void FlashDamage()
        {
            if (damageRoutine != null) StopCoroutine(damageRoutine);
            damageRoutine = StartCoroutine(DamageRoutine());
        }

        private IEnumerator DamageRoutine()
        {
            float alpha = 0.42f;
            while (alpha > 0f)
            {
                alpha -= Time.unscaledDeltaTime * 1.8f;
                damageOverlay.color = new Color(0.75f, 0.01f, 0.03f, Mathf.Max(0f, alpha));
                yield return null;
            }
            damageRoutine = null;
        }

        public void ShowBriefing()
        {
            if (briefingPanel == null) return;
            briefingPanel.SetActive(true);
            briefingPanel.transform.SetAsLastSibling();
            Time.timeScale = 0f;
            ZeroMinuteGame.Instance?.SetInputLocked(true);
            PlayerController.LockCursor(false);
        }

        public void HideBriefing()
        {
            if (briefingPanel != null) briefingPanel.SetActive(false);
            Time.timeScale = 1f;
            ZeroMinuteGame.Instance?.SetInputLocked(false);
            PlayerController.LockCursor(true);
        }

        public void ShowPause()
        {
            pausePanel.SetActive(true);
        }

        public void HidePause()
        {
            pausePanel.SetActive(false);
        }

        public void ShowShop(PlayerStats stats)
        {
            if (stats == null) return;
            shopStats = stats;
            Shop.Instance?.SetCustomer(stats);
            if (shopResult != null)
            {
                shopResult.text = "Выберите улучшение. Цена будет списана только при успешной покупке.";
                shopResult.color = new Color(0.35f, 0.92f, 1f);
            }
            shopPanel.SetActive(true);
            ZeroMinuteGame.Instance?.SetInputLocked(true);
            PlayerController.LockCursor(false);
            RefreshShop();
        }

        public void HideShop()
        {
            if (shopPanel != null) shopPanel.SetActive(false);
            ZeroMinuteGame.Instance?.SetInputLocked(false);
            PlayerController.LockCursor(true);
        }

        private void RefreshShop()
        {
            if (shopStatus == null || shopStats == null) return;
            int shards = ResourceManager.Instance?.Shards ?? 0;
            shopStatus.text =
                $"ОСКОЛКИ: {shards}\n" +
                $"HP {shopStats.MaxHealth} (цена {shopStats.HealthCost})  •  " +
                $"СКОРОСТЬ {shopStats.WalkSpeed:0.0}/{shopStats.SprintSpeed:0.0} (цена {shopStats.SpeedCost})  •  " +
                $"ЭХО {shopStats.PhaseCapacity:0} / +{shopStats.PhaseRecharge:0}/с (цена {shopStats.PhaseCost})";
        }

        public void ShowShopResult(string message, bool success)
        {
            if (shopResult == null) return;
            shopResult.text = message;
            shopResult.color = success
                ? new Color(0.35f, 1f, 0.58f)
                : new Color(1f, 0.4f, 0.28f);
            RefreshShop();
        }

        private void RefreshTaskPanel()
        {
            if (taskText == null) return;
            taskText.text =
                $"<color=#FFD166>ЦЕЛЬ</color>\n{currentObjective}\n\n" +
                $"<color=#66E7FF>БЛИЖАЙШАЯ ЦЕЛЬ</color>\n{currentNavigation}\n\n" +
                $"<color=#66E7FF>КАК РАБОТАЮТ СЛОИ</color>\n{currentLayerRule}\n" +
                "Q переключает слой. Материальные объекты видимы и имеют коллизию; " +
                "объекты другого слоя полностью исчезают и становятся проходимыми.\n\n" +
                "<color=#FFD166>ПОДСКАЗКА</color>\n" +
                "Высокие вертикальные лучи отмечают актуальные цели. Башня — финал: " +
                "её северная печать откроется только после сбора всех 3 ядер.";
        }

        private void RefreshNavigation()
        {
            ZeroMinuteGame game = ZeroMinuteGame.Instance;
            if (game?.Player == null || navigationText == null) return;

            QuestMarker marker = QuestMarker.GetNearestNavigationTarget(game.Player.transform.position);
            string navigation = marker != null
                ? marker.GetNavigationText(game.Player.transform.position)
                : game.CoreCount < 3
                    ? "Активируйте отмеченные якоря; открытые ядра также получают маяк"
                    : "БАШНЯ НУЛЕВОЙ МИНУТЫ • двигайтесь на СЕВЕР";

            if (navigation == currentNavigation) return;
            currentNavigation = navigation;
            navigationText.text = $"БЛИЖАЙШАЯ ЦЕЛЬ: {navigation}";
            if (taskPanel != null && taskPanel.activeSelf) RefreshTaskPanel();
        }

        public void ShowGameOver()
        {
            gameOverPanel.SetActive(true);
        }

        public void HideGameOver()
        {
            gameOverPanel.SetActive(false);
        }

        public void ShowWin(float time, int shards)
        {
            int minutes = Mathf.FloorToInt(time / 60f);
            int seconds = Mathf.FloorToInt(time % 60f);
            winStats.text = $"Время: {minutes:00}:{seconds:00}   •   Осколки: {shards}   •   Ядра: 3/3";
            winPanel.SetActive(true);
        }

        public void PreviewShop()
        {
            shopPanel.SetActive(true);
        }

        public void PreviewWin()
        {
            winStats.text = "Время: 17:42   •   Осколки: 9   •   Ядра: 3/3";
            winPanel.SetActive(true);
        }

        public void PreviewGameOver(bool visible)
        {
            if (gameOverPanel == null) return;
            gameOverPanel.SetActive(visible);
            if (visible)
            {
                gameOverPanel.transform.SetAsLastSibling();
                PlayerController.LockCursor(false);
            }
        }

        public void PreviewTask(bool visible)
        {
            if (taskPanel == null) return;
            taskPanel.SetActive(visible);
            if (visible)
            {
                RefreshTaskPanel();
                taskPanel.transform.SetAsLastSibling();
            }
        }

        private static void RestartScene()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private static void LoadMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }

        private void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private Text CreateText(string name, Transform parent, string value, int size, TextAnchor alignment,
            Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            Text text = obj.GetComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return text;
        }

        private static Image CreateImage(string name, Transform parent, Color color, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            Image image = obj.GetComponent<Image>();
            image.color = color;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return image;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            return CreateImage(name, parent, color, anchorMin, anchorMax, offsetMin, offsetMax).gameObject;
        }

        private Button CreateButton(string name, Transform parent, string label,
            UnityEngine.Events.UnityAction action)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            Image image = obj.GetComponent<Image>();
            image.color = new Color(0.055f, 0.15f, 0.22f, 0.95f);
            Button button = obj.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.055f, 0.15f, 0.22f, 0.95f);
            colors.highlightedColor = new Color(0.08f, 0.42f, 0.52f, 1f);
            colors.pressedColor = new Color(1f, 0.55f, 0.18f, 1f);
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                AudioSynth.Play(Vector3.zero, AudioSynth.Tone.Click, 0.3f);
                action?.Invoke();
            });
            CreateText("Label", obj.transform, label, 23, TextAnchor.MiddleCenter, Color.white,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return button;
        }
    }
}
