using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoinRushVR
{
    /// <summary>
    /// 登录/注册/排行榜界面：Play 后先显示首页，两个按钮「登录」和「排行榜」。
    /// 登录成功后才开始跑步；结算成绩自动计入本地排行榜（每个学号只保留最高米数）。
    /// 登录框内左下角「注册」按钮就地切换到注册表单（不另弹出一个框）。
    /// 注册需要学号 + 用户名 + 密码 + 重复密码校验；用户名用于排行榜展示。
    /// 账号保存在本机 PlayerPrefs（密码做简单哈希）。
    /// </summary>
    public class AuthUI : MonoBehaviour
    {
        private const string Prefix = "RunGame_User_";

        // 排行榜表格列：x 偏移 / 列宽（排名、学号、最高米数、破纪录时间）
        private const float RowHeight = 52f;
        private static readonly float[] ColumnX = { -320f, -150f, 80f, 255f };
        private static readonly float[] ColumnWidth = { 76f, 230f, 130f, 195f };

        private GameObject welcomeForm;
        private GameObject loginForm;
        private GameObject registerForm;
        private GameObject startGameForm;
        private GameObject leaderboardForm;
        private GameObject galleryForm;
        private Text galleryText;
        private RectTransform leaderboardContent;
        private Text startGameUserText;
        private Text highFiveModeText;
        private Text leaderboardResultText;
        private Text leaderboardBackLabel;
        private Button leaderboardBackBtn;
        private bool leaderboardFromResult;
        private GameFlow boundFlow;
        private InputField loginId;
        private InputField loginPwd;
        private InputField regId;
        private InputField regName;
        private InputField regPwd;
        private InputField regConfirm;
        private Text loginMsg;
        private Text regMsg;
        private Font font;

        // 按钮点击兜底：不依赖 EventSystem 的鼠标检测，解决 VR 项目里按钮点不动的问题
        private Canvas authCanvas;
        private readonly List<ClickTarget> clickTargets = new List<ClickTarget>();

        private sealed class ClickTarget
        {
            public Button button;
            public RectTransform rect;
            public UnityEngine.Events.UnityAction action;
            public int lastFireFrame = -1;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            if (FindFirstObjectByType<AuthUI>() != null) return;
            new GameObject("AuthUI").AddComponent<AuthUI>();
        }

        private void Awake()
        {
            EnsureEventSystem();
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 24);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUi();

            // 订阅本局结算：撞击死亡后弹出排行榜结算页
            boundFlow = FindFirstObjectByType<GameFlow>();
            if (boundFlow != null) boundFlow.OnRunEnded += HandleRunEnded;

            // 已登录（例如按 R 重开场景后）直接进入开始游戏页，不再显示登录
            if (AuthState.IsLoggedIn) ShowStartGame();
        }

        private void OnDestroy()
        {
            if (boundFlow != null) boundFlow.OnRunEnded -= HandleRunEnded;
        }

        private static void EnsureEventSystem()
        {
            EventSystem existing = FindFirstObjectByType<EventSystem>();
            if (existing != null)
            {
                // 只认 StandaloneInputModule：其它模块（如 XR/新 Input System 模块）在 PC 鼠标下可能不派发点击。
                // 若已有 StandaloneInputModule 则保留，否则补一个，保证 uGUI 按钮能被点击。
                if (existing.GetComponent<StandaloneInputModule>() == null)
                {
                    existing.gameObject.AddComponent<StandaloneInputModule>();
                }
                return;
            }
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            es.transform.SetParent(null);
        }

        /// <summary>
        /// 鼠标点击兜底：VR 项目里 StandaloneInputModule 未必能派发鼠标点击，
        /// 这里直接按屏幕坐标检测本帧落在哪个可见按钮上并触发，保证三个按钮一定可点。
        /// 与 Button.onClick 用「同一帧只触发一次」去重，避免双重点击。
        /// </summary>
        private void Update()
        {
            if (!Input.GetMouseButtonDown(0)) return;
            if (clickTargets.Count == 0) return;

            Camera cam = authCanvas != null &&
                         authCanvas.renderMode == RenderMode.ScreenSpaceCamera
                ? authCanvas.worldCamera : null;

            ClickTarget hit = null;
            for (int i = 0; i < clickTargets.Count; i++)
            {
                ClickTarget t = clickTargets[i];
                if (t.button == null || !t.button.interactable ||
                    !t.button.gameObject.activeInHierarchy) continue;

                Vector2 local;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        t.rect, Input.mousePosition, cam, out local)) continue;

                Rect r = t.rect.rect;
                if (local.x >= r.xMin && local.x <= r.xMax &&
                    local.y >= r.yMin && local.y <= r.yMax)
                {
                    hit = t;
                    break;
                }
            }

            if (hit != null) FireClick(hit);
        }

        private void FireClick(ClickTarget t)
        {
            if (t.lastFireFrame == Time.frameCount) return;
            t.lastFireFrame = Time.frameCount;
            if (t.action != null) t.action();
        }

        private void BuildUi()
        {
            // GraphicRaycaster 必须挂在 Canvas 上，否则所有按钮都收不到点击
            GameObject canvasGo = new GameObject("AuthCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            authCanvas = canvas;
            canvas.sortingOrder = 200;
            Camera cam = Camera.main;
            if (cam != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 0.5f;
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0f;

            // 全屏遮罩：深蓝紫，让卡通面板更跳出来
            GameObject dim = CreatePanel("Dim", canvasGo.transform, new Color(0.10f, 0.08f, 0.26f, 0.72f));
            SetRect(dim.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // 柔和外发光（先建，位于最下层）
            GameObject glow = new GameObject("PanelGlow", typeof(RectTransform), typeof(Image));
            glow.transform.SetParent(canvasGo.transform, false);
            SetRect(glow.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(872f, 692f), Vector2.zero);
            Image glowImg = glow.GetComponent<Image>();
            MakeRounded(glowImg);
            glowImg.color = new Color(1f, 0.70f, 0.42f, 0.22f);
            glowImg.raycastTarget = false;

            // 奶油橙描边：比之前的实心橙柔和很多
            GameObject border = new GameObject("PanelBorder", typeof(RectTransform), typeof(Image));
            border.transform.SetParent(canvasGo.transform, false);
            SetRect(border.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(846f, 666f), Vector2.zero);
            Image borderImg = border.GetComponent<Image>();
            MakeRounded(borderImg);
            borderImg.color = new Color(1f, 0.78f, 0.52f, 0.92f);
            borderImg.raycastTarget = false;

            // 四角糖果圆点：粉/黄/蓝/绿，弱化边框的硬朗感
            CreateCornerDot(canvasGo.transform, "DotTL", new Vector2(-408f, 318f),
                new Color(1f, 0.50f, 0.60f, 1f), 34f);
            CreateCornerDot(canvasGo.transform, "DotTR", new Vector2(408f, 318f),
                new Color(1f, 0.80f, 0.32f, 1f), 34f);
            CreateCornerDot(canvasGo.transform, "DotBL", new Vector2(-408f, -318f),
                new Color(0.45f, 0.76f, 0.96f, 1f), 34f);
            CreateCornerDot(canvasGo.transform, "DotBR", new Vector2(408f, -318f),
                new Color(0.52f, 0.85f, 0.58f, 1f), 34f);

            // 唯一的卡通面板：首页 / 登录 / 注册 / 排行榜都在这个框内部切换
            GameObject authPanel = CreatePanel("AuthPanel", canvasGo.transform, new Color(1f, 0.97f, 0.90f, 0.99f));
            SetRect(authPanel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(820f, 640f), Vector2.zero);
            MakeRounded(authPanel.GetComponent<Image>());

            welcomeForm = CreateForm(authPanel.transform, "WelcomeForm");
            BuildWelcomeForm(welcomeForm.transform);

            loginForm = CreateForm(authPanel.transform, "LoginForm");
            BuildLoginForm(loginForm.transform);
            loginForm.SetActive(false);

            registerForm = CreateForm(authPanel.transform, "RegisterForm");
            BuildRegisterForm(registerForm.transform);
            registerForm.SetActive(false);

            startGameForm = CreateForm(authPanel.transform, "StartGameForm");
            BuildStartGameForm(startGameForm.transform);
            startGameForm.SetActive(false);

            leaderboardForm = CreateForm(authPanel.transform, "LeaderboardForm");
            BuildLeaderboardForm(leaderboardForm.transform);
            leaderboardForm.SetActive(false);

            galleryForm = CreateForm(authPanel.transform, "GalleryForm");
            BuildGalleryForm(galleryForm.transform);
            galleryForm.SetActive(false);
        }

        /// <summary>在登录框内部铺满的表单容器。</summary>
        private static GameObject CreateForm(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        /// <summary>首页：登录 / 排行榜 两个入口。</summary>
        private void BuildWelcomeForm(Transform parent)
        {
            // 标题两侧的星星装饰
            CreateText(parent, "StarL", "★", 40, new Color(1f, 0.75f, 0.18f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-265f, 240f));
            CreateText(parent, "Title", "燕子快跑 · 浙大宁理", 46, new Color(1f, 0.42f, 0.18f),
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 235f),
                new Color(0.55f, 0.25f, 0.10f, 0.35f));
            CreateText(parent, "StarR", "★", 40, new Color(1f, 0.75f, 0.18f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(265f, 240f));

            CreateText(parent, "SubTitle", "浙江大学宁波理工学院 · 校园跑酷", 25,
                new Color(0.25f, 0.45f, 0.70f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 175f));

            CreateButton(parent, "LoginEntry", "登录", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(320f, 76f), new Vector2(0f, 35f), ShowLogin,
                new Color(1f, 0.58f, 0.25f, 1f));
            CreateButton(parent, "LeaderboardEntry", "排行榜", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(320f, 76f), new Vector2(0f, -80f), ShowLeaderboard,
                new Color(0.36f, 0.78f, 0.52f, 1f));

            CreateText(parent, "Hint", "登录后跑步，成绩自动计入排行榜", 21,
                new Color(0.40f, 0.42f, 0.50f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, -205f));
            CreateText(parent, "Flowers", "✿  ✿  ✿", 26, new Color(1f, 0.52f, 0.68f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, -270f));
        }

        /// <summary>排行榜：表格制，表头 + 可滚动的数据行，每列一一对应。</summary>
        private void BuildLeaderboardForm(Transform parent)
        {
            CreateText(parent, "Title", "排行榜", 46, new Color(1f, 0.42f, 0.18f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 262f),
                new Color(0.55f, 0.25f, 0.10f, 0.35f));

            leaderboardResultText = CreateText(parent, "Result", "", 21, new Color(0.20f, 0.55f, 0.28f),
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 220f));

            // 表头：面板高 640，顶部锚点 y=+320，往下 120 即画面中心 y=+200
            CreateTableRow(parent, "HeaderRow",
                new[] { "排名", "用户名", "最高米数", "破纪录时间" },
                new Color(1f, 0.72f, 0.38f, 1f), new Color(0.42f, 0.20f, 0.08f), 24, -120f);

            GameObject scrollGo = new GameObject("ScrollArea",
                typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollGo.transform.SetParent(parent, false);
            RectTransform srt = scrollGo.GetComponent<RectTransform>();
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(750f, 330f);
            srt.anchoredPosition = new Vector2(0f, -40f);
            Image scrollBg = scrollGo.GetComponent<Image>();
            MakeRounded(scrollBg);
            scrollBg.color = new Color(1f, 0.93f, 0.82f, 0.95f);

            GameObject viewport = new GameObject("Viewport",
                typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewport.transform.SetParent(scrollGo.transform, false);
            RectTransform vrt = viewport.GetComponent<RectTransform>();
            vrt.anchorMin = Vector2.zero;
            vrt.anchorMax = Vector2.one;
            vrt.offsetMin = new Vector2(12f, 12f);
            vrt.offsetMax = new Vector2(-12f, -12f);
            Image viewportImage = viewport.GetComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
            viewportImage.raycastTarget = true;

            GameObject content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            RectTransform crt = content.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 1f);
            crt.anchorMax = new Vector2(0.5f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(750f, 306f);
            leaderboardContent = crt;

            ScrollRect scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.viewport = vrt;
            scroll.content = crt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            leaderboardBackBtn = CreateButton(parent, "BackBtn", "返回首页", Vector2.zero, Vector2.zero,
                new Vector2(200f, 56f), new Vector2(28f, 26f), OnLeaderboardBack);
            leaderboardBackLabel = leaderboardBackBtn.GetComponentInChildren<Text>(true);

            CreateButton(parent, "GalleryBtn", "地标图鉴", Vector2.one, Vector2.one,
                new Vector2(200f, 56f), new Vector2(-28f, -26f), ShowGallery,
                new Color(0.55f, 0.42f, 0.72f, 1f));
        }

        /// <summary>地标图鉴：列出 8 个宁理地标，点亮彩色、未点亮灰色。</summary>
        private void BuildGalleryForm(Transform parent)
        {
            CreateText(parent, "Title", "宁理地标图鉴", 42, new Color(0.42f, 0.28f, 0.62f),
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 250f));

            galleryText = CreateText(parent, "GalleryList", "", 24, new Color(0.30f, 0.26f, 0.22f),
                TextAnchor.UpperCenter, new Vector2(0.5f, 0.5f), new Vector2(20f, 370f), new Vector2(0f, 20f));

            CreateButton(parent, "GalleryBack", "返回排行榜", Vector2.zero, Vector2.zero,
                new Vector2(220f, 56f), new Vector2(28f, 26f), OnGalleryBack);
        }

        private void ShowGallery()
        {
            leaderboardForm.SetActive(false);
            galleryForm.SetActive(true);
            RefreshGallery();
        }

        private void OnGalleryBack()
        {
            galleryForm.SetActive(false);
            leaderboardForm.SetActive(true);
        }

        private void RefreshGallery()
        {
            if (galleryText == null) return;
            LandmarkCheckin lc = LandmarkCheckin.Instance;
            var sb = new System.Text.StringBuilder();
            if (lc != null)
            {
                sb.AppendLine("累计点亮 " + lc.TotalUnlockedCount + " / " + LandmarkCheckin.LandmarkNames.Length + "  ·  本局打卡 " + lc.RunCheckedCount);
                sb.AppendLine();
                for (int i = 0; i < LandmarkCheckin.LandmarkNames.Length; i++)
                {
                    bool lit = lc.IsUnlocked(i);
                    bool now = lc.IsCheckedThisRun(i);
                    sb.AppendLine((lit ? "★ " : "☆ ") + LandmarkCheckin.LandmarkNames[i] + (now ? "  ← 本局" : ""));
                }
            }
            else
            {
                sb.AppendLine("地标系统未就绪");
            }
            galleryText.text = sb.ToString();
        }

        /// <summary>排行榜返回按钮：结算弹窗回到开始游戏页，普通浏览回到首页。</summary>
        private void OnLeaderboardBack()
        {
            if (leaderboardFromResult) ShowStartGame();
            else ShowWelcome();
        }

        /// <summary>创建一行表格：4 个固定宽度的单元格，列与列严格对齐。</summary>
        private void CreateTableRow(Transform parent, string name, string[] cells,
            Color rowColor, Color textColor, int fontSize, float y)
        {
            GameObject row = new GameObject(name, typeof(RectTransform), typeof(Image));
            row.transform.SetParent(parent, false);
            RectTransform rt = row.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(720f, RowHeight);
            Image bg = row.GetComponent<Image>();
            MakeRounded(bg);
            bg.color = rowColor;
            bg.raycastTarget = false;

            for (int i = 0; i < cells.Length; i++)
            {
                GameObject cell = new GameObject("Cell" + i, typeof(RectTransform), typeof(Text));
                cell.transform.SetParent(row.transform, false);
                RectTransform crt = cell.GetComponent<RectTransform>();
                crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
                crt.pivot = new Vector2(0.5f, 0.5f);
                crt.sizeDelta = new Vector2(ColumnWidth[i], RowHeight - 4f);
                crt.anchoredPosition = new Vector2(ColumnX[i], 0f);

                Text t = cell.GetComponent<Text>();
                t.font = font;
                // 日期时间字符串较长，最后一列字号略小以保证完整显示
                t.fontSize = i == 3 ? Mathf.Max(16, fontSize - 4) : fontSize;
                t.color = textColor;
                t.alignment = i == 1 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                t.raycastTarget = false;
                t.supportRichText = false;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                t.text = cells[i] ?? "";
            }
        }

        private void BuildLoginForm(Transform parent)
        {
            CreateText(parent, "Title", "燕子快跑 · 浙大宁理", 42, new Color(1f, 0.42f, 0.18f),
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 250f),
                new Color(0.55f, 0.25f, 0.10f, 0.35f));
            CreateText(parent, "SubTitle", "账号登录", 27, new Color(0.25f, 0.45f, 0.70f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 195f));

            loginId = CreateInput(parent, "LoginId", "学号", false, new Vector2(0f, 90f));
            loginPwd = CreateInput(parent, "LoginPwd", "密码", true, new Vector2(0f, 15f));

            loginMsg = CreateText(parent, "LoginMsg", "", 22, new Color(0.90f, 0.28f, 0.28f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, -60f));

            CreateButton(parent, "LoginBtn", "登录", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(280f, 64f), new Vector2(0f, -140f), OnLoginClick,
                new Color(1f, 0.58f, 0.25f, 1f));

            CreateText(parent, "Hint", "没有账号？点击左下角「注册」", 21, new Color(0.40f, 0.42f, 0.50f),
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, -220f));

            // 注册入口放在登录框内部的左下角，返回首页在右下角
            CreateButton(parent, "RegisterEntry", "注册", Vector2.zero, Vector2.zero,
                new Vector2(170f, 56f), new Vector2(28f, 26f), ShowRegister,
                new Color(0.92f, 0.45f, 0.68f, 1f));
            CreateButton(parent, "HomeBtn", "返回首页", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(170f, 56f), new Vector2(-28f, 26f), ShowWelcome);
        }

        private void BuildRegisterForm(Transform parent)
        {
            CreateText(parent, "Title", "注册账号", 42, new Color(1f, 0.42f, 0.18f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 260f),
                new Color(0.55f, 0.25f, 0.10f, 0.35f));

            regId = CreateInput(parent, "RegId", "学号", false, new Vector2(0f, 165f));
            regName = CreateInput(parent, "RegName", "用户名（排行榜显示）", false, new Vector2(0f, 90f));
            regName.characterLimit = 12;
            regPwd = CreateInput(parent, "RegPwd", "密码", true, new Vector2(0f, 15f));
            regConfirm = CreateInput(parent, "RegConfirm", "确认密码", true, new Vector2(0f, -60f));

            regMsg = CreateText(parent, "RegMsg", "", 21, new Color(0.90f, 0.28f, 0.28f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, -135f));

            CreateButton(parent, "RegBtn", "注册", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(260f, 60f), new Vector2(0f, -200f), OnRegisterClick,
                new Color(0.92f, 0.45f, 0.68f, 1f));

            // 返回按钮同样在框内左下角，与登录页的注册入口对称
            CreateButton(parent, "BackBtn", "返回登录", Vector2.zero, Vector2.zero,
                new Vector2(170f, 56f), new Vector2(28f, 26f), ShowLogin);
        }

        /// <summary>开始游戏页：显示当前登录用户，点击进入本局。</summary>
        private void BuildStartGameForm(Transform parent)
        {
            CreateText(parent, "Title", "准备开跑！", 46, new Color(0.20f, 0.65f, 0.30f),
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 220f),
                new Color(0.60f, 0.75f, 0.55f, 0.30f));

            CreateText(parent, "SubTitle", "浙江大学宁波理工学院 · 校园跑酷", 24,
                new Color(0.25f, 0.45f, 0.70f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 155f));

            startGameUserText = CreateText(parent, "User", "", 26, new Color(0.40f, 0.30f, 0.15f),
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 70f));

            // 击掌效果在跑酷过程中选择（金币达门槛 → 挥手击掌 → 选加速/护盾）
            highFiveModeText = CreateText(parent, "HighFiveMode",
                "金币达 60 可挥手与燕子击掌，击掌后跑酷中选加速或护盾", 18,
                new Color(0.45f, 0.35f, 0.60f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 132f));

            CreateButton(parent, "StartBtn", "开始游戏", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(320f, 84f), new Vector2(0f, -35f), OnStartGameClick,
                new Color(0.36f, 0.78f, 0.52f, 1f));

            CreateText(parent, "Hint", "手柄：左手柄上下跳/滑 · 右手柄左右变道 · 挥手击掌", 19,
                new Color(0.40f, 0.42f, 0.50f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, -160f));

            CreateButton(parent, "HomeBtn", "返回首页", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(170f, 56f), new Vector2(-28f, 26f), ShowWelcome);
        }

        private void ShowStartGame()
        {
            welcomeForm.SetActive(false);
            loginForm.SetActive(false);
            registerForm.SetActive(false);
            leaderboardForm.SetActive(false);
            if (galleryForm != null) galleryForm.SetActive(false);
            startGameForm.SetActive(true);

            string id = AuthState.CurrentStudentId;
            startGameUserText.text = "学号 " + id + "  ·  " + LeaderboardStore.GetUserName(id);
        }

        /// <summary>点击开始游戏：先关闭界面，再通知 GameFlow 开跑。</summary>
        private void OnStartGameClick()
        {
            gameObject.SetActive(false);
            AuthState.RequestStartRun();
        }

        /// <summary>撞击死亡结算：重新弹出界面并显示排行榜（返回按钮回到开始游戏页）。</summary>
        private void HandleRunEnded()
        {
            gameObject.SetActive(true);
            ShowLeaderboardFromResult();
        }

        private void ShowWelcome()
        {
            loginForm.SetActive(false);
            registerForm.SetActive(false);
            startGameForm.SetActive(false);
            leaderboardForm.SetActive(false);
            if (galleryForm != null) galleryForm.SetActive(false);
            welcomeForm.SetActive(true);
        }

        private void ShowRegister()
        {
            welcomeForm.SetActive(false);
            leaderboardForm.SetActive(false);
            if (galleryForm != null) galleryForm.SetActive(false);
            loginForm.SetActive(false);
            startGameForm.SetActive(false);
            registerForm.SetActive(true);
            regMsg.text = "";
            regMsg.color = new Color(0.90f, 0.28f, 0.28f);
        }

        private void ShowLogin()
        {
            welcomeForm.SetActive(false);
            leaderboardForm.SetActive(false);
            if (galleryForm != null) galleryForm.SetActive(false);
            registerForm.SetActive(false);
            startGameForm.SetActive(false);
            loginForm.SetActive(true);
            loginMsg.text = "";
            loginMsg.color = new Color(0.90f, 0.28f, 0.28f);
        }

        private void ShowLeaderboard()
        {
            leaderboardFromResult = false;
            welcomeForm.SetActive(false);
            loginForm.SetActive(false);
            registerForm.SetActive(false);
            startGameForm.SetActive(false);
            leaderboardForm.SetActive(true);
            if (leaderboardBackLabel != null) leaderboardBackLabel.text = "返回首页";
            RefreshLeaderboard();
        }

        /// <summary>死亡结算：显示排行榜，返回按钮回到开始游戏页。</summary>
        private void ShowLeaderboardFromResult()
        {
            leaderboardFromResult = true;
            welcomeForm.SetActive(false);
            loginForm.SetActive(false);
            registerForm.SetActive(false);
            startGameForm.SetActive(false);
            leaderboardForm.SetActive(true);
            if (leaderboardBackLabel != null) leaderboardBackLabel.text = "返回开始游戏";
            RefreshLeaderboard();
        }

        /// <summary>先从后端 MySQL 拉取最新排行榜，再渲染。断网时回退到本地缓存展示。</summary>
        private void RefreshLeaderboard()
        {
            NetworkClient net = NetworkClient.Instance;
            if (net == null) { RenderBoard(); return; }
            net.RefreshBoardCache((okNet, msg) => {
                RenderBoard();
                if (!okNet && leaderboardResultText != null)
                {
                    // 渲染完成后追加离线提示，避免被 RenderBoard 覆盖
                    leaderboardResultText.text = "离线：显示本机记录（" + msg + "）";
                    leaderboardResultText.color = new Color(0.75f, 0.45f, 0.20f);
                }
            });
        }

        /// <summary>用当前缓存渲染排行榜表格。</summary>
        private void RenderBoard()
        {
            // 结算弹窗显示本局成绩提示；普通浏览不显示
            if (leaderboardResultText != null)
            {
                GameFlow flow = boundFlow != null ? boundFlow : FindFirstObjectByType<GameFlow>();
                if (leaderboardFromResult && flow != null)
                {
                    leaderboardResultText.text = "本局成绩 " + flow.FinalDistanceMeters + " m  ·  用时 " +
                        LeaderboardStore.FormatTime(flow.RunTimeSeconds);
                }
                else
                {
                    leaderboardResultText.text = "";
                }
            }

            // 先清空旧行，避免重复打开时表格叠加
            for (int i = leaderboardContent.childCount - 1; i >= 0; i--)
            {
                Destroy(leaderboardContent.GetChild(i).gameObject);
            }

            var entries = LeaderboardStore.GetAll();
            if (entries.Count == 0)
            {
                GameObject empty = new GameObject("Empty", typeof(RectTransform), typeof(Text));
                empty.transform.SetParent(leaderboardContent, false);
                RectTransform ert = empty.GetComponent<RectTransform>();
                ert.anchorMin = ert.anchorMax = new Vector2(0.5f, 0.5f);
                ert.pivot = new Vector2(0.5f, 0.5f);
                ert.sizeDelta = new Vector2(700f, 60f);
                ert.anchoredPosition = Vector2.zero;
                Text et = empty.GetComponent<Text>();
                et.font = font;
                et.fontSize = 26;
                et.color = new Color(0.45f, 0.40f, 0.35f);
                et.alignment = TextAnchor.MiddleCenter;
                et.raycastTarget = false;
                et.text = "暂无成绩记录，快去跑步上榜吧！";
                leaderboardContent.sizeDelta = new Vector2(750f, 306f);
                return;
            }

            // 每条成绩一行，斑马纹底色方便横向核对
            for (int i = 0; i < entries.Count; i++)
            {
                LeaderboardStore.Entry e = entries[i];
                Color bg = i % 2 == 0
                    ? new Color(1f, 0.96f, 0.87f, 1f)
                    : new Color(0.98f, 0.90f, 0.76f, 1f);
                CreateTableRow(leaderboardContent, "Row" + i,
                    new[] { (i + 1).ToString(), e.UserName, e.Meters + " m",
                            string.IsNullOrEmpty(e.RecordTime) ? "—" : e.RecordTime },
                    bg, new Color(0.30f, 0.26f, 0.22f), 24, -i * RowHeight);
            }
            leaderboardContent.sizeDelta =
                new Vector2(750f, Mathf.Max(306f, entries.Count * RowHeight + 8f));

            ScrollRect scroll = leaderboardContent.GetComponentInParent<ScrollRect>();
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
        }

        private void OnRegisterClick()
        {
            string id = regId.text.Trim();
            string name = regName.text.Trim();
            string pwd = regPwd.text;
            string confirm = regConfirm.text;

            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(name) ||
                string.IsNullOrEmpty(pwd) || string.IsNullOrEmpty(confirm))
            {
                SetRegError("请填写完整信息");
                return;
            }
            if (name.Length > 12)
            {
                SetRegError("用户名最多 12 个字");
                return;
            }
            if (pwd != confirm)
            {
                SetRegError("两次密码不一致，请重新输入");
                return;
            }
            if (pwd.Length < 6)
            {
                SetRegError("密码至少 6 位");
                return;
            }

            // 注册走后端 API（账号存 MySQL）；断网时给出提示，不本地伪造账号
            NetworkClient net = NetworkClient.Instance;
            if (net == null)
            {
                SetRegError("网络模块未就绪，请稍后再试");
                return;
            }
            regMsg.color = new Color(0.40f, 0.55f, 0.75f);
            regMsg.text = "正在注册…";
            net.Register(id, name, pwd, resp => {
                if (resp == null || !resp.ok)
                {
                    SetRegError(resp != null ? resp.msg : "注册失败，请检查后端是否已启动");
                    return;
                }
                LeaderboardStore.SetUserName(id, name);
                ShowLogin();
                loginId.text = id;
                loginPwd.text = "";
                loginMsg.color = new Color(0.20f, 0.65f, 0.30f);
                loginMsg.text = "注册成功，请登录";
            });
        }

        private void OnLoginClick()
        {
            string id = loginId.text.Trim();
            string pwd = loginPwd.text;

            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(pwd))
            {
                SetLoginError("请输入学号和密码");
                return;
            }

            // 登录走后端 API（账号校验在 MySQL + bcrypt）
            NetworkClient net = NetworkClient.Instance;
            if (net == null)
            {
                SetLoginError("网络模块未就绪，请稍后再试");
                return;
            }
            loginMsg.color = new Color(0.40f, 0.55f, 0.75f);
            loginMsg.text = "正在登录…";
            net.Login(id, pwd, resp => {
                if (resp == null || !resp.ok)
                {
                    SetLoginError(resp != null ? resp.msg : "登录失败，请检查后端是否已启动");
                    return;
                }
                // 用后端返回的用户名刷新本地展示，保证排行榜姓名正确
                if (!string.IsNullOrEmpty(resp.userName)) LeaderboardStore.SetUserName(id, resp.userName);
                loginMsg.color = new Color(0.20f, 0.65f, 0.30f);
                loginMsg.text = "登录成功！";
                AuthState.Login(id);
                // 登录不直接开跑，先进「开始游戏」页
                ShowStartGame();
            });
        }

        private void SetRegError(string msg)
        {
            regMsg.color = new Color(0.90f, 0.28f, 0.28f);
            regMsg.text = msg;
        }

        private void SetLoginError(string msg)
        {
            loginMsg.color = new Color(0.90f, 0.28f, 0.28f);
            loginMsg.text = msg;
        }

        /// <summary>演示用简单哈希，避免 PlayerPrefs 里直接存明文密码。</summary>
        private static string Hash(string s)
        {
            unchecked
            {
                int h1 = 17;
                int h2 = 397;
                for (int i = 0; i < s.Length; i++)
                {
                    h1 = h1 * 31 + s[i];
                    h2 = h2 * 37 + s[i];
                }
                return h1.ToString("X8") + h2.ToString("X8");
            }
        }

        // ===== UI 构造工具 =====

        private static Sprite roundedSprite;
        private static Sprite circleSprite;

        /// <summary>程序化生成一张白色圆形精灵，用于边角糖果装饰。</summary>
        private static Sprite GetCircleSprite()
        {
            if (circleSprite != null) return circleSprite;
            const int size = 64;
            float c = (size - 1) * 0.5f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    pixels[y * size + x] = dx * dx + dy * dy <= c * c ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return circleSprite;
        }

        /// <summary>在面板四角放一颗糖果圆点，弱化边框的生硬感。</summary>
        private static void CreateCornerDot(Transform parent, string name, Vector2 pos, Color color, float size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = pos;
            Image img = go.GetComponent<Image>();
            img.sprite = GetCircleSprite();
            img.color = color;
            img.raycastTarget = false;
        }

        /// <summary>程序化生成一张白色圆角精灵，配合 Image.color 可复用出任意颜色的圆角控件。</summary>
        private static Sprite GetRoundedSprite()
        {
            if (roundedSprite != null) return roundedSprite;
            const int size = 64;
            const float r = 18f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(r - x, x - (size - 1 - r), 0f);
                    float dy = Mathf.Max(r - y, y - (size - 1 - r), 0f);
                    pixels[y * size + x] = dx * dx + dy * dy <= r * r ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            roundedSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            return roundedSprite;
        }

        private static void MakeRounded(Image img)
        {
            img.sprite = GetRoundedSprite();
            img.type = Image.Type.Sliced;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return go;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 size, Vector2 pos)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
        }

        private Text CreateText(Transform parent, string name, string content, int size, Color color,
            TextAnchor alignment, Vector2 anchor, Vector2 extraSize, Vector2 pos, Color? shadowColor = null)
        {
            if (shadowColor.HasValue)
            {
                GameObject sh = new GameObject(name + "_Shadow", typeof(RectTransform), typeof(Text));
                sh.transform.SetParent(parent, false);
                RectTransform srt = sh.GetComponent<RectTransform>();
                srt.anchorMin = anchor;
                srt.anchorMax = anchor;
                srt.pivot = new Vector2(0.5f, 0.5f);
                srt.sizeDelta = new Vector2(680f, 50f) + extraSize;
                srt.anchoredPosition = pos + new Vector2(4f, -4f);
                Text st = sh.GetComponent<Text>();
                st.font = font;
                st.fontSize = size;
                st.fontStyle = FontStyle.Bold;
                st.color = shadowColor.Value;
                st.alignment = alignment;
                st.raycastTarget = false;
                st.text = content;
                st.horizontalOverflow = HorizontalWrapMode.Overflow;
                st.verticalOverflow = VerticalWrapMode.Overflow;
            }

            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(680f, 50f) + extraSize;
            rt.anchoredPosition = pos;

            Text text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = shadowColor.HasValue ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.text = content;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private InputField CreateInput(Transform parent, string name, string placeholder, bool password, Vector2 pos)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(560f, 64f);
            rt.anchoredPosition = pos;

            Image img = go.GetComponent<Image>();
            MakeRounded(img);
            img.color = new Color(1f, 1f, 1f, 0.98f);

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.70f, 0.32f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);

            GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(go.transform, false);
            RectTransform trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(16f, 6f);
            trt.offsetMax = new Vector2(-16f, -6f);
            Text text = textGo.GetComponent<Text>();
            text.font = font;
            text.fontSize = 26;
            text.color = new Color(0.12f, 0.16f, 0.22f);
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            text.supportRichText = false;

            GameObject phGo = new GameObject("Placeholder", typeof(RectTransform), typeof(Text));
            phGo.transform.SetParent(go.transform, false);
            RectTransform prt = phGo.GetComponent<RectTransform>();
            prt.anchorMin = Vector2.zero;
            prt.anchorMax = Vector2.one;
            prt.offsetMin = new Vector2(16f, 6f);
            prt.offsetMax = new Vector2(-16f, -6f);
            Text ph = phGo.GetComponent<Text>();
            ph.font = font;
            ph.fontSize = 26;
            ph.color = new Color(0.55f, 0.60f, 0.68f);
            ph.alignment = TextAnchor.MiddleLeft;
            ph.raycastTarget = false;
            ph.text = placeholder;

            InputField field = go.GetComponent<InputField>();
            field.textComponent = text;
            field.placeholder = ph;
            field.lineType = InputField.LineType.SingleLine;
            field.characterLimit = 24;
            field.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            return field;
        }

        private Button CreateButton(Transform parent, string name, string label,
            Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 pos, UnityEngine.Events.UnityAction action,
            Color? color = null)
        {
            Color baseColor = color ?? new Color(0.28f, 0.62f, 0.95f, 1f); // 默认卡通蓝

            // 底部投影：先建，位于按钮下层
            GameObject shadow = new GameObject(name + "Shadow", typeof(RectTransform), typeof(Image));
            shadow.transform.SetParent(parent, false);
            RectTransform srt = shadow.GetComponent<RectTransform>();
            srt.anchorMin = anchor;
            srt.anchorMax = anchor;
            srt.pivot = pivot;
            srt.sizeDelta = size;
            srt.anchoredPosition = pos + new Vector2(0f, -8f);
            Image sImg = shadow.GetComponent<Image>();
            MakeRounded(sImg);
            sImg.color = new Color(0.20f, 0.12f, 0.30f, 0.28f);
            sImg.raycastTarget = false;

            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            Image img = go.GetComponent<Image>();
            MakeRounded(img);
            img.color = baseColor;

            Button btn = go.GetComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = baseColor;
            cb.highlightedColor = Color.Lerp(baseColor, Color.white, 0.20f);
            cb.pressedColor = Color.Lerp(baseColor, Color.black, 0.20f);
            cb.selectedColor = baseColor;
            btn.colors = cb;

            // 注册到兜底点击检测；onClick 与鼠标检测统一走 FireClick，按帧去重
            ClickTarget target = new ClickTarget { button = btn, rect = rt, action = action };
            clickTargets.Add(target);
            btn.onClick.AddListener(() => FireClick(target));

            GameObject labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(go.transform, false);
            RectTransform lrt = labelGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            Text labelText = labelGo.GetComponent<Text>();
            labelText.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            labelText.fontSize = 28;
            labelText.fontStyle = FontStyle.Bold;
            labelText.color = Color.white;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.raycastTarget = false;
            labelText.text = label;
            return btn;
        }
    }
}
