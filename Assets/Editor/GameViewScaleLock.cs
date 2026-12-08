using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace CoinRushVR.Editor
{
    /// <summary>
    /// 把 Unity Game 视图工具条的 Scale 固定在 1x。
    /// 只影响编辑器预览，不影响运行时渲染分辨率；避免误把预览缩放当成实际 UI 缩放。
    /// </summary>
    [InitializeOnLoad]
    public static class GameViewScaleLock
    {
        private const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
        private const float TargetScale = 1f;
        private const double CheckInterval = 0.5;

        private static double lastCheck;

        static GameViewScaleLock()
        {
            EditorApplication.delayCall += ForceScaleOne;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.afterAssemblyReload += ForceScaleOne;
            EditorApplication.update += OnUpdate;
        }

        private static void OnUpdate()
        {
            if (EditorApplication.timeSinceStartup - lastCheck < CheckInterval) return;
            lastCheck = EditorApplication.timeSinceStartup;
            ForceScaleOne();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode ||
                state == PlayModeStateChange.ExitingPlayMode)
            {
                EditorApplication.delayCall += ForceScaleOne;
            }
        }

        [MenuItem("CoinRushVR/Game View/锁定 Scale 为 1x")]
        public static void ForceScaleOne()
        {
            try
            {
                Type gameViewType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
                if (gameViewType == null) return;

                EditorWindow gameView = EditorWindow.GetWindow(gameViewType, false, null, false);
                FieldInfo zoomAreaField = gameViewType.GetField("m_ZoomArea", InstancePrivate);
                if (zoomAreaField == null) return;

                object zoomArea = zoomAreaField.GetValue(gameView);
                FieldInfo scaleField = zoomArea?.GetType().GetField("m_Scale", InstancePrivate);
                if (scaleField == null) return;

                Vector2 scale = (Vector2)scaleField.GetValue(zoomArea);
                if (Mathf.Abs(scale.x - TargetScale) < 0.0001f &&
                    Mathf.Abs(scale.y - TargetScale) < 0.0001f)
                {
                    return;
                }

                scaleField.SetValue(zoomArea, new Vector2(TargetScale, TargetScale));
                gameView.Repaint();
            }
            catch (Exception)
            {
                // 编辑器内部字段在不同版本可能改名；静默跳过，避免卡住 Unity。
            }
        }
    }
}
