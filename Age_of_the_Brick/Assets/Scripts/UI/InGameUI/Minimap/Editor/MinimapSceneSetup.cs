#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the diamond minimap hierarchy under the scene Canvas and wires <see cref="MinimapController"/>.
/// Idempotent: re-running reuses an existing MinimapView.
/// </summary>
public static class MinimapSceneSetup
{
    private const string ViewName = "MinimapView";

    [MenuItem("Age of the Brick/Setup Minimap In Scene")]
    public static void SetupMinimap()
    {
        Canvas canvas = GameObject.Find("Canvas") != null ? GameObject.Find("Canvas").GetComponent<Canvas>() : null;
        MapBounds mapBounds = Object.FindFirstObjectByType<MapBounds>();
        PlayerCameraController cameraController = Object.FindFirstObjectByType<PlayerCameraController>();
        Camera worldCamera = Camera.main;

        if (canvas == null || mapBounds == null || cameraController == null || worldCamera == null)
        {
            Debug.LogError("MinimapSceneSetup: need Canvas, MapBounds, PlayerCameraController (CameraRig) and a Main Camera in the open scene.");
            return;
        }

        Transform existing = canvas.transform.Find(ViewName);
        GameObject viewGo = existing != null ? existing.gameObject : new GameObject(ViewName, typeof(RectTransform));
        if (existing == null)
            Undo.RegisterCreatedObjectUndo(viewGo, "Setup Minimap");

        viewGo.transform.SetParent(canvas.transform, false);
        var viewRect = (RectTransform)viewGo.transform;
        viewRect.anchorMin = new Vector2(1f, 0f);
        viewRect.anchorMax = new Vector2(1f, 0f);
        viewRect.pivot = new Vector2(1f, 0f);
        viewRect.anchoredPosition = new Vector2(-24f, 24f);
        viewRect.sizeDelta = new Vector2(220f, 220f);

        Image rootImage = GetOrAdd<Image>(viewGo);
        rootImage.color = new Color(0f, 0f, 0f, 0f);
        rootImage.raycastTarget = true;

        RectTransform mapContent = GetOrCreateChild(viewRect, "MapContent");
        mapContent.anchorMin = new Vector2(0.5f, 0.5f);
        mapContent.anchorMax = new Vector2(0.5f, 0.5f);
        mapContent.pivot = new Vector2(0.5f, 0.5f);
        mapContent.anchoredPosition = Vector2.zero;
        mapContent.sizeDelta = new Vector2(220f / Mathf.Sqrt(2f), 220f / Mathf.Sqrt(2f));
        mapContent.localEulerAngles = new Vector3(0f, 0f, 45f);

        RectTransform background = GetOrCreateChild(mapContent, "Background");
        Stretch(background);
        Image bgImage = GetOrAdd<Image>(background.gameObject);
        bgImage.color = new Color32(0x2A, 0x4A, 0x2A, 0xFF);
        bgImage.raycastTarget = false;

        // Unexplored fog overlay (texture filled at runtime from VisionGrid).
        RectTransform visionRt = GetOrCreateChild(mapContent, "VisionOverlay");
        Stretch(visionRt);
        RawImage visionOverlay = GetOrAdd<RawImage>(visionRt.gameObject);
        visionOverlay.color = Color.white;
        visionOverlay.raycastTarget = false;

        // Unit / building / resource blips (one mesh), drawn above the fog overlay.
        RectTransform dotsRt = GetOrCreateChild(mapContent, "Dots");
        Stretch(dotsRt);
        MinimapDotsGraphic dotsGraphic = GetOrAdd<MinimapDotsGraphic>(dotsRt.gameObject);
        dotsGraphic.color = Color.white;
        dotsGraphic.raycastTarget = false;
        dotsRt.SetSiblingIndex(Mathf.Min(visionRt.GetSiblingIndex() + 1, mapContent.childCount - 1));

        // HUD-aligned camera rectangle lives under the unrotated root, not MapContent.
        Transform oldFrame = mapContent.Find("CameraFrame");
        if (oldFrame != null)
            Undo.DestroyObjectImmediate(oldFrame.gameObject);

        RectTransform frameRect = GetOrCreateChild(viewRect, "CameraFrame");
        Stretch(frameRect);
        frameRect.SetAsLastSibling();
        MinimapCameraFrameGraphic frame = GetOrAdd<MinimapCameraFrameGraphic>(frameRect.gameObject);
        frame.color = new Color(1f, 1f, 0.6f, 1f);
        frame.raycastTarget = false;

        PlayerManager playerManager = Object.FindFirstObjectByType<PlayerManager>();
        VisionSystem visionSystem = Object.FindFirstObjectByType<VisionSystem>();
        CommandHandler commandHandler = Object.FindFirstObjectByType<CommandHandler>();

        MinimapController controller = GetOrAdd<MinimapController>(viewGo);
        var so = new SerializedObject(controller);
        so.FindProperty("mapBounds").objectReferenceValue = mapBounds;
        so.FindProperty("cameraController").objectReferenceValue = cameraController;
        so.FindProperty("worldCamera").objectReferenceValue = worldCamera;
        so.FindProperty("mapContent").objectReferenceValue = mapContent;
        so.FindProperty("cameraFrame").objectReferenceValue = frame;
        so.FindProperty("visionOverlay").objectReferenceValue = visionOverlay;
        so.FindProperty("dotsGraphic").objectReferenceValue = dotsGraphic;
        so.FindProperty("playerManager").objectReferenceValue = playerManager;
        so.FindProperty("visionSystem").objectReferenceValue = visionSystem;
        so.FindProperty("commandHandler").objectReferenceValue = commandHandler;
        so.FindProperty("mapYaw").floatValue = 45f;
        so.FindProperty("frameScreenInset").floatValue = 0f;
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(viewGo);
        EditorSceneManager.MarkSceneDirty(viewGo.scene);
        Selection.activeGameObject = viewGo;
        Debug.Log("MinimapSceneSetup: minimap wired under Canvas. Save the scene (Ctrl+S).");
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : Undo.AddComponent<T>(go);
    }

    private static RectTransform GetOrCreateChild(RectTransform parent, string childName)
    {
        Transform t = parent.Find(childName);
        if (t == null)
        {
            var go = new GameObject(childName, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Setup Minimap");
            t = go.transform;
            t.SetParent(parent, false);
        }
        return (RectTransform)t;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localEulerAngles = Vector3.zero;
    }
}
#endif
