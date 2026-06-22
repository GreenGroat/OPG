using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ZeroMinute
{
    public sealed class MainMenu : MonoBehaviour
    {
        private Font font;
        private Canvas canvas;
        private GameObject controlsPanel;

        private void Awake()
        {
            Time.timeScale = 1f;
            PlayerController.LockCursor(false);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildBackground();
            BuildMenu();
            AudioSynth.CreateAmbient(gameObject).volume = 0.1f;
            if (QualityCheckRunner.Enabled)
            {
                gameObject.AddComponent<QualityCheckRunner>();
            }
        }

        private void BuildBackground()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                cameraObject.tag = "MainCamera";
                camera = cameraObject.GetComponent<Camera>();
            }
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.006f, 0.018f, 0.04f);

            for (int i = 0; i < 22; i++)
            {
                GameObject column = GameObject.CreatePrimitive(PrimitiveType.Cube);
                column.name = "Frozen City Silhouette";
                column.transform.position = new Vector3(-26f + i * 2.5f, -4f + (i % 3), 18f + (i % 5) * 2f);
                column.transform.localScale = new Vector3(1.8f, 5f + (i * 7 % 13), 1.8f);
                Renderer renderer = column.GetComponent<Renderer>();
                Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                                ?? Shader.Find("Universal Render Pipeline/Unlit")
                                ?? Shader.Find("Sprites/Default");
                renderer.material = new Material(shader);
                renderer.material.color = i % 4 == 0
                    ? new Color(0.02f, 0.28f, 0.35f)
                    : new Color(0.025f, 0.04f, 0.075f);
            }
        }

        private void BuildMenu()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            GameObject canvasObject = new GameObject("Main Menu Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            Image shade = CreateImage("Shade", canvas.transform, new Color(0.005f, 0.01f, 0.03f, 0.72f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            shade.raycastTarget = false;

            Text title = CreateText("Title", canvas.transform,
                "КВАРТАЛ\n<color=#5DEBFF>НУЛЕВОЙ МИНУТЫ</color>",
                72, TextAnchor.UpperLeft, Color.white,
                new Vector2(0.08f, 0.56f), new Vector2(0.6f, 0.9f), Vector2.zero, Vector2.zero);
            title.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0.45f, 0.65f, 0.55f);

            CreateText("Subtitle", canvas.transform,
                "Город забыл ход времени. Соберите три ядра часов,\nпереключаясь между реальностью и её эхом.",
                27, TextAnchor.UpperLeft, new Color(0.76f, 0.86f, 0.92f),
                new Vector2(0.085f, 0.44f), new Vector2(0.62f, 0.57f), Vector2.zero, Vector2.zero);

            CreateMenuButton("НОВАЯ ИГРА", 0, NewGame, true);
            CreateMenuButton("ПРОДОЛЖИТЬ", 1, ContinueGame, SaveExists());
            CreateMenuButton("УПРАВЛЕНИЕ", 2, ToggleControls, true);
            CreateMenuButton("ВЫХОД", 3, QuitGame, true);

            CreateText("Footer", canvas.transform,
                "Основы прототипирования игр  •  горизонтальный срез 15–20 минут  •  Unity",
                18, TextAnchor.LowerLeft, new Color(0.5f, 0.65f, 0.72f),
                new Vector2(0.085f, 0.03f), new Vector2(0.8f, 0.1f), Vector2.zero, Vector2.zero);

            controlsPanel = CreateImage("Controls Panel", canvas.transform, new Color(0.01f, 0.035f, 0.065f, 0.97f),
                new Vector2(0.55f, 0.15f), new Vector2(0.92f, 0.82f), Vector2.zero, Vector2.zero).gameObject;
            CreateText("Controls Text", controlsPanel.transform,
                "УПРАВЛЕНИЕ\n\nWASD — движение\nМышь — обзор\nSHIFT — бег\nSPACE — прыжок\nE — взаимодействие\nQ — смена временного слоя\nF — импульс, оглушающий Смотрителей\nESC — пауза\n\n<color=#FFD166>Подсказка:</color> в ЭХО некоторые преграды исчезают,\nно контур постепенно разряжается.",
                25, TextAnchor.MiddleLeft, Color.white,
                new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f), Vector2.zero, Vector2.zero);
            controlsPanel.SetActive(false);
        }

        private void CreateMenuButton(string label, int index, UnityEngine.Events.UnityAction action, bool interactable)
        {
            GameObject obj = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(canvas.transform, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.25f, 0.34f);
            rect.sizeDelta = new Vector2(510f, 62f);
            rect.anchoredPosition = new Vector2(0f, -index * 78f);
            Image image = obj.GetComponent<Image>();
            image.color = new Color(0.035f, 0.15f, 0.22f, interactable ? 0.96f : 0.38f);
            Button button = obj.GetComponent<Button>();
            button.interactable = interactable;
            button.onClick.AddListener(action);
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.08f, 0.5f, 0.62f);
            colors.pressedColor = new Color(1f, 0.55f, 0.15f);
            button.colors = colors;
            CreateText("Label", obj.transform, label, 24, TextAnchor.MiddleCenter,
                interactable ? Color.white : new Color(0.45f, 0.5f, 0.55f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        public void NewGame()
        {
            SaveSystem.ResetProgress();
            PlayerPrefs.SetInt("ZM_LoadRequested", 0);
            SceneManager.LoadScene("GameScene");
        }

        public void ContinueGame()
        {
            PlayerPrefs.SetInt("ZM_LoadRequested", 1);
            SceneManager.LoadScene("GameScene");
        }

        private static bool SaveExists()
        {
            return PlayerPrefs.GetInt("ZM_HasSave", 0) == 1;
        }

        private void ToggleControls()
        {
            controlsPanel.SetActive(!controlsPanel.activeSelf);
        }

        public void QuitGame()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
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
    }
}
