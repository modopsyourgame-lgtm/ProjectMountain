using ProjectMountain;
using TMPro;
using UnityEngine.TextCore.LowLevel;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class PrototypeSetup
{
    private const string ScenePath = "Assets/Scenes/ProjectMountain.unity";

    public static void Create()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
        {
            string error = AssetDatabase.MoveAsset("Assets/Scenes/SampleScene.unity", ScenePath);
            if (!string.IsNullOrEmpty(error)) throw new System.InvalidOperationException(error);
        }

        var scene = EditorSceneManager.OpenScene(ScenePath);
        const string balancePath = "Assets/Mountain/GameBalance.asset";
        var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(balancePath);
        if (balance == null)
        {
            balance = ScriptableObject.CreateInstance<GameBalance>();
            AssetDatabase.CreateAsset(balance, balancePath);
        }

        var surface = GetMaterial("MountainSurface", Shader.Find("Project Mountain/Surface"), Color.white);
        var floor = GetMaterial("Ground", Shader.Find("Universal Render Pipeline/Lit"), balance.groundTint);
        Camera camera = Camera.main;
        camera.transform.SetPositionAndRotation(new Vector3(0, 3, -57), Quaternion.Euler(-12, 0, 0));
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = balance.skyTint;
        camera.farClipPlane = 250;
        Light sun = Object.FindFirstObjectByType<Light>();
        sun.transform.rotation = Quaternion.Euler(42, -36, 0);
        sun.color = new Color32(255, 241, 221, 255);
        sun.intensity = 1.14f;
        sun.shadows = LightShadows.Soft;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color32(180, 202, 211, 255);
        RenderSettings.ambientEquatorColor = new Color32(153, 163, 156, 255);
        RenderSettings.ambientGroundColor = new Color32(99, 91, 74, 255);

        var root = Object.FindFirstObjectByType<MountainTerrain>();
        if (root == null) root = new GameObject("Mountain").AddComponent<MountainTerrain>();
        var config = new SerializedObject(root);
        config.FindProperty("balance").objectReferenceValue = balance;
        config.FindProperty("surfaceMaterial").objectReferenceValue = surface;
        config.FindProperty("groundMaterial").objectReferenceValue = floor;
        config.FindProperty("view").objectReferenceValue = camera;
        config.ApplyModifiedPropertiesWithoutUndo();

        var game = root.GetComponent<MountainGame>();
        if (game == null) game = root.gameObject.AddComponent<MountainGame>();
        var gameConfig = new SerializedObject(game);
        gameConfig.FindProperty("terrain").objectReferenceValue = root;
        gameConfig.FindProperty("saleMaterial").objectReferenceValue = GetMaterial("Sale", Shader.Find("Universal Render Pipeline/Lit"), balance.saleTint);
        gameConfig.FindProperty("font").objectReferenceValue = GetFont();
        gameConfig.FindProperty("shopMaterial").objectReferenceValue = GetMaterial("Shop", Shader.Find("Universal Render Pipeline/Lit"), balance.shopTint);
        gameConfig.FindProperty("propShader").objectReferenceValue = Shader.Find("Universal Render Pipeline/Lit");
        gameConfig.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        EditorUtility.SetDirty(balance);
        AssetDatabase.SaveAssets();
    }

    private static TMP_FontAsset GetFont()
    {
        const string path = "Assets/Mountain/UI/MountainFont.asset";
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (font != null) return font;
        var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/Mountain/UI/NotoSansKR.ttf");
        font = TMP_FontAsset.CreateFontAsset(source, 52, 6, GlyphRenderMode.SDFAA, 1024, 1024);
        AssetDatabase.CreateAsset(font, path);
        AssetDatabase.AddObjectToAsset(font.material, font);
        foreach (var atlas in font.atlasTextures) AssetDatabase.AddObjectToAsset(atlas, font);
        return font;
    }

    private static Material GetMaterial(string name, Shader shader, Color color)
    {
        string path = $"Assets/Mountain/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(shader) { color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
