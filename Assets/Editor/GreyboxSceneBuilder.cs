using System.Collections.Generic;
using CoinRushVR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 灰盒赛道场景一键搭建工具。
/// 用法：Unity 菜单 CoinRushVR -> Build Greybox Track Scene。
/// 会创建一个可直接 Play 的场景：第三人称角色 + 相机 + 输入 + 无限赛道生成器 + 流程管理。
/// 可重复执行（会覆盖同名场景），不会改动原有的 SampleScene。
/// </summary>
public static class GreyboxSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/GreyboxTrack.unity";

    [MenuItem("CoinRushVR/Build Greybox Track Scene")]
    public static void Build()
    {
        // 1. 新建空场景
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 2. 光照
        GameObject lightGo = new GameObject("Directional Light");
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
        light.color = new Color(1f, 0.96f, 0.9f);
        lightGo.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
        RenderSettings.ambientLight = new Color(0.5f, 0.54f, 0.62f);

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

        // 4. 相机：Camera + FollowCamera + AudioListener
        GameObject cameraGo = new GameObject("Main Camera");
        cameraGo.tag = "MainCamera";
        cameraGo.transform.position = new Vector3(0f, 3.5f, -6f);
        Camera cam = cameraGo.AddComponent<Camera>();
        cam.fieldOfView = 68f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 300f;
        cam.backgroundColor = new Color(0.55f, 0.72f, 0.92f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cameraGo.AddComponent<AudioListener>();
        FollowCamera follow = cameraGo.AddComponent<FollowCamera>();
        follow.target = player.transform;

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

        // 6. 保存场景
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);

        Debug.Log("[GreyboxSceneBuilder] 灰盒赛道场景已生成并设为构建入口：" + ScenePath
                  + "。按 Play 即可试玩（A/D 变道，W/空格跳，S/Ctrl 滑铲，Esc 暂停）。");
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
