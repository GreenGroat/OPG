using System.Collections.Generic;
using UnityEngine;

namespace ZeroMinute
{
    public sealed class QuestMarker : MonoBehaviour
    {
        public enum TargetKind
        {
            PhaseTerminal,
            Anchor,
            Core,
            Tower
        }

        private static readonly List<QuestMarker> Markers = new List<QuestMarker>();

        [SerializeField] private TargetKind kind;
        [SerializeField] private ZeroMinuteGame.District district;
        [SerializeField] private string targetId;
        [SerializeField] private string displayName;
        [SerializeField] private Color color = Color.cyan;

        private GameObject visuals;
        private TextMesh label;

        public TargetKind Kind => kind;
        public ZeroMinuteGame.District District => district;
        public string TargetId => targetId;
        public string DisplayName => displayName;
        public Vector3 TargetPosition => transform.position;

        public void Configure(TargetKind targetKind, ZeroMinuteGame.District targetDistrict,
            string id, string title, Color markerColor)
        {
            kind = targetKind;
            district = targetDistrict;
            targetId = id;
            displayName = title;
            color = markerColor;
        }

        private void OnEnable()
        {
            if (!Markers.Contains(this)) Markers.Add(this);
        }

        private void OnDisable()
        {
            Markers.Remove(this);
        }

        private void Start()
        {
            BuildVisuals();
        }

        private void Update()
        {
            if (visuals == null) return;

            bool visible = IsVisible();
            if (visuals.activeSelf != visible) visuals.SetActive(visible);
            if (!visible || label == null) return;

            label.text = GetWorldLabel();
            Camera camera = Camera.main;
            if (camera != null)
            {
                Vector3 direction = label.transform.position - camera.transform.position;
                if (direction.sqrMagnitude > 0.01f)
                    label.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            }
        }

        public bool IsNavigationTarget()
        {
            if (!IsVisible()) return false;
            if (kind == TargetKind.Tower)
                return ZeroMinuteGame.Instance != null && ZeroMinuteGame.Instance.CoreCount >= 3;
            return true;
        }

        public static QuestMarker GetNearestNavigationTarget(Vector3 origin)
        {
            QuestMarker nearest = null;
            float nearestDistance = float.MaxValue;
            foreach (QuestMarker marker in Markers)
            {
                if (marker == null || !marker.IsNavigationTarget()) continue;
                Vector3 delta = marker.TargetPosition - origin;
                delta.y = 0f;
                float distance = delta.sqrMagnitude;
                if (distance >= nearestDistance) continue;
                nearestDistance = distance;
                nearest = marker;
            }
            return nearest;
        }

        public string GetNavigationText(Vector3 origin)
        {
            Vector3 delta = TargetPosition - origin;
            delta.y = 0f;
            float distance = delta.magnitude;
            string direction;
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.z))
                direction = delta.x >= 0f ? "ВОСТОК" : "ЗАПАД";
            else
                direction = delta.z >= 0f ? "СЕВЕР" : "ЮГ";

            return $"{GetNavigationName()} • {Mathf.CeilToInt(distance)} м • {direction}";
        }

        private bool IsVisible()
        {
            ZeroMinuteGame game = ZeroMinuteGame.Instance;
            if (game == null) return false;

            return kind switch
            {
                TargetKind.PhaseTerminal => !game.PhaseUnlocked,
                TargetKind.Anchor => game.PhaseUnlocked && !game.IsAnchorActive(district, targetId),
                TargetKind.Core => game.GetAnchorCount(district) >= 2 && !game.IsCoreCollected(targetId),
                TargetKind.Tower => true,
                _ => false
            };
        }

        private string GetWorldLabel()
        {
            if (kind != TargetKind.Tower) return displayName;
            int cores = ZeroMinuteGame.Instance?.CoreCount ?? 0;
            return cores >= 3
                ? "ФИНАЛ: БАШНЯ ОТКРЫТА"
                : $"БАШНЯ — ЗАКРЫТО {cores}/3 ЯДРА";
        }

        private string GetNavigationName()
        {
            return kind switch
            {
                TargetKind.PhaseTerminal => "ТЕРМИНАЛ ЭХО",
                TargetKind.Anchor => $"{ZeroMinuteGame.DistrictName(district)} — ЯКОРЬ {targetId}",
                TargetKind.Core => $"{ZeroMinuteGame.DistrictName(district)} — ОТКРЫТОЕ ЯДРО",
                TargetKind.Tower => "БАШНЯ НУЛЕВОЙ МИНУТЫ — ФИНАЛ",
                _ => displayName
            };
        }

        private void BuildVisuals()
        {
            visuals = new GameObject("Навигационный маяк");
            visuals.transform.SetParent(transform, false);

            CreateLine("Вертикальный луч", new[]
            {
                new Vector3(0f, 1.25f, 0f),
                new Vector3(0f, 9f, 0f)
            }, 0.12f, new Color(color.r, color.g, color.b, 0.8f));

            const int segments = 40;
            Vector3[] ring = new Vector3[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                ring[i] = new Vector3(Mathf.Cos(angle) * 1.25f, 2.7f, Mathf.Sin(angle) * 1.25f);
            }
            CreateLine("Кольцо цели", ring, 0.1f, color);

            GameObject textObject = new GameObject("Подпись цели", typeof(TextMesh));
            textObject.transform.SetParent(visuals.transform, false);
            textObject.transform.localPosition = new Vector3(0f, 9.35f, 0f);
            textObject.transform.localScale = Vector3.one * 0.16f;
            label = textObject.GetComponent<TextMesh>();
            label.text = displayName;
            label.fontSize = 64;
            label.characterSize = 0.16f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = color;
            label.richText = false;
        }

        private void CreateLine(string lineName, Vector3[] points, float width, Color lineColor)
        {
            GameObject lineObject = new GameObject(lineName, typeof(LineRenderer));
            lineObject.transform.SetParent(visuals.transform, false);
            LineRenderer line = lineObject.GetComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = false;
            line.positionCount = points.Length;
            line.SetPositions(points);
            line.widthMultiplier = width;
            line.numCapVertices = 6;
            line.startColor = lineColor;
            line.endColor = lineColor;
            Shader shader = Shader.Find("Sprites/Default")
                            ?? Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Universal Render Pipeline/Lit");
            line.material = new Material(shader);
        }
    }
}
