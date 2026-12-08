using UnityEngine;
using UnityEngine.UI;

namespace CoinRushVR
{
    /// <summary>
    /// 固定 HUD：把本局跑动米数固定在游戏画面左上角，不随角色或相机移动。
    /// 场景加载后自动安装，无需在场景里手动摆放 UI 对象。
    /// 成绩口径与 GameFlow.FinalDistanceMeters 一致（向下取整的米数）。
    /// </summary>
    public class DistanceHud : MonoBehaviour
    {
        private const float LeftMargin = 24f;
        private const float TopMargin = 24f;
        private const float PanelWidth = 260f;
        private const float PanelHeight = 84f;

        private Text distanceText;
        private GameFlow flow;
        private string lastText = string.Empty;

        /// <summary>场景加载后自动创建，保证重建灰盒场景后依然生效。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            if (FindFirstObjectByType<DistanceHud>() != null) return;
            var go = new GameObject("DistanceHud");
            go.AddComponent<DistanceHud>();
        }

        private void Awake()
        {
            BuildUi();
        }

        private void Start()
        {
            flow = GameFlow.Instance;
            Refresh();
        }

        private void Update()
        {
            if (flow == null) flow = GameFlow.Instance;
            Refresh();
        }

        private void Refresh()
        {
            if (distanceText == null) return;

            int meters = flow != null ? flow.FinalDistanceMeters : 0;
            string value = meters + " m";
            if (value == lastText) return;

            lastText = value;
            distanceText.text = value;
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("DistanceHudCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.sortingOrder = 100;
            Camera cam = Camera.main;
            if (cam != null)
            {
                // Screen Space - Camera 在 PC 画面和 Pico VR 双眼渲染里都能固定在左上角。
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0f;

            var panelGo = new GameObject("DistancePanel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(canvasGo.transform, false);
            RectTransform panelRect = (RectTransform)panelGo.transform;
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(LeftMargin, -TopMargin);
            panelRect.sizeDelta = new Vector2(PanelWidth, PanelHeight);

            Image panelImage = panelGo.GetComponent<Image>();
            panelImage.color = new Color(0.04f, 0.08f, 0.14f, 0.62f);
            panelImage.raycastTarget = false;

            var captionGo = new GameObject("Caption", typeof(RectTransform), typeof(Text));
            captionGo.transform.SetParent(panelGo.transform, false);
            RectTransform captionRect = (RectTransform)captionGo.transform;
            captionRect.anchorMin = new Vector2(0f, 1f);
            captionRect.anchorMax = new Vector2(1f, 1f);
            captionRect.pivot = new Vector2(0f, 1f);
            captionRect.anchoredPosition = new Vector2(18f, -8f);
            captionRect.sizeDelta = new Vector2(-36f, 28f);

            Text caption = captionGo.GetComponent<Text>();
            caption.font = GetFont(20);
            caption.fontSize = 20;
            caption.color = new Color(0.78f, 0.88f, 1f, 0.95f);
            caption.alignment = TextAnchor.MiddleLeft;
            caption.raycastTarget = false;
            caption.text = "距离";

            var valueGo = new GameObject("Value", typeof(RectTransform), typeof(Text));
            valueGo.transform.SetParent(panelGo.transform, false);
            RectTransform valueRect = (RectTransform)valueGo.transform;
            valueRect.anchorMin = new Vector2(0f, 0f);
            valueRect.anchorMax = new Vector2(1f, 0f);
            valueRect.pivot = new Vector2(0f, 0f);
            valueRect.anchoredPosition = new Vector2(18f, 6f);
            valueRect.sizeDelta = new Vector2(-36f, 48f);

            distanceText = valueGo.GetComponent<Text>();
            distanceText.font = GetFont(38);
            distanceText.fontSize = 38;
            distanceText.fontStyle = FontStyle.Bold;
            distanceText.color = Color.white;
            distanceText.alignment = TextAnchor.MiddleLeft;
            distanceText.raycastTarget = false;
            distanceText.horizontalOverflow = HorizontalWrapMode.Overflow;
            distanceText.verticalOverflow = VerticalWrapMode.Overflow;
            distanceText.text = "0 m";
        }

        private static Font GetFont(int size)
        {
            // Windows 中文字体优先，保证“距离”不显示成方框；其他平台回退到内置字体。
            Font font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, size);
            if (font != null) return font;

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null) return font;

            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
