using System.Collections.Generic;
using CoinRushVR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 「燕子快跑 · 浙大宁理校园跑酷」灰盒场景一键搭建工具。
/// 用法：Unity 菜单 CoinRushVR -> Build Campus Track Scene（或原英文菜单）。
/// 生成可直接 Play 的场景：宁理学子主角 + 燕子伴飞 + 相机 + 输入 + 无限校园赛道 + 地标背景 + 流程管理。
/// 可重复执行（会覆盖同名场景），不会改动原有的 SampleScene。
/// 注：StudentAvatar / SwallowCompanion / CampusScenery 另有自动挂载，旧场景 Play 也会生效。
/// </summary>
public static class GreyboxSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/GreyboxTrack.unity";

    [MenuItem("CoinRushVR/Build Campus Track Scene (燕子快跑)")]
    [MenuItem("CoinRushVR/Build Greybox Track Scene")]
    public static void Build()
    {
        // 1. 新建空场景
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 2. 光照
        GameObject lightGo = new GameObject("Directional Light");
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.25f;
        light.color = new Color(1f, 0.98f, 0.92f);
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientLight = new Color(0.62f, 0.68f, 0.76f); // 校园白天明亮

        // 3. 玩家：Capsule + CharacterController + PlayerController
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.tag = "Player";
        player.transform.position = new Vector3(0f, 1f, 0f);
        Object.DestroyImmediate(player.GetComponent<CapsuleCollider>()); // 用 CharacterController 代替
        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0f, 0f, 0f);
        cc.stepOffset = 0.3f;
        player.AddComponent<PlayerController>();
        // 宁理学子外观（隐藏胶囊体渲染，挂人物几何体）；燕子伴飞由自动挂载创建
        player.AddComponent<StudentAvatar>();

        // 4. 相机：Camera + FollowCamera + AudioListener
        GameObject cameraGo = new GameObject("Main Camera");
        cameraGo.tag = "MainCamera";
        cameraGo.transform.position = new Vector3(0f, 3.5f, -6f);
        Camera cam = cameraGo.AddComponent<Camera>();
        cam.fieldOfView = 68f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 300f;
        cam.backgroundColor = new Color(0.62f, 0.80f, 0.96f); // 校园晴空蓝
        cam.clearFlags = CameraClearFlags.SolidColor;
        cameraGo.AddComponent<AudioListener>();
        FollowCamera follow = cameraGo.AddComponent<FollowCamera>();
        follow.target = player.transform;

        // 燕子伴飞：显式挂一个，确保打开场景即可见（自动挂载会检测去重）
        GameObject swallowGo = new GameObject("SwallowCompanion");
        swallowGo.transform.SetParent(player.transform, false);
        swallowGo.AddComponent<SwallowCompanion>();

        // 5. 管理器空物体
        new GameObject("InputManager").AddComponent<InputManager>();
        new GameObject("GameFlow").AddComponent<GameFlow>();

        GameObject genGo = new GameObject("TrackGenerator");
        TrackGenerator gen = genGo.AddComponent<TrackGenerator>();
        gen.segmentLength = 30f;
        gen.laneWidth = 2f;
        gen.poolSize = 6;
        gen.recycleBehind = 30f;
        gen.warmupDistance = 30f;
        gen.fullDifficultyDistance = 300f;

        // 浙大宁理校园地标背景（自动挂载会检测去重）
        new GameObject("CampusScenery").AddComponent<CampusScenery>();

        // 6. 保存场景
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);

        Debug.Log("[燕子快跑] 浙大宁理校园灰盒赛道已生成并设为构建入口：" + ScenePath
                  + "。按 Play 试玩（A/D 变道，W/空格跳，S/Ctrl 滑铲，Esc 暂停，R 重开）。"
                  + "障碍：校园物品需跳、校门设施需滑、行走师生需变道。");
    }

    /// <summary>把目标场景放到构建列表首位，保证打包/重载用的是灰盒场景。</summary>
    private static void AddSceneToBuildSettings(string path)
    {
        var scenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(path, true)
        };
        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
        {
            if (existing.path != path) scenes.Add(existing);
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
