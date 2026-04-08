using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

[InitializeOnLoad]
public static class ProjectWindowVFXPreview
{
    private static PreviewRenderUtility activePreviewUtility;
    private static GameObject currentPreviewObject;
    private static string hoveredGuid;
    private static double lastUpdateTime;

    // Cache lưu trữ ảnh tĩnh (để tránh tụt khung hình khi kéo cửa sổ)
    private static Dictionary<string, Texture2D> staticThumbnailsCache = new Dictionary<string, Texture2D>();
    // Utility bí mật để tạo ảnh tĩnh lúc ban đầu
    private static PreviewRenderUtility staticThumbUtility;

    static ProjectWindowVFXPreview()
    {
        EditorApplication.projectWindowItemOnGUI += OnProjectWindowGUI;
        EditorApplication.update += OnEditorUpdate;
    }

    private static void OnProjectWindowGUI(string guid, Rect selectionRect)
    {
        // View Grid (Biểu tượng lớn) mới tính, dạng List (Nhỏ) thì bỏ qua
        if (selectionRect.height < 40) return;

        string assetPath = AssetDatabase.GUIDToAssetPath(guid);
        if (string.IsNullOrEmpty(assetPath) || !assetPath.EndsWith(".prefab")) return;

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null) return;

        ParticleSystem[] psArray = prefab.GetComponentsInChildren<ParticleSystem>();
        if (psArray == null || psArray.Length == 0) return;

        Event e = Event.current;
        bool isHovering = selectionRect.Contains(e.mousePosition);

        // Vùng hình vuông chứa Icon nằm phía trên chữ tên File
        Rect imageRect = new Rect(selectionRect.x, selectionRect.y, selectionRect.width, selectionRect.width);

        if (!isHovering)
        {
            // ===== NẾU KHÔNG HOVER CHUỘT =====
            
            if (hoveredGuid == guid)
            {
                CleanupPreview();
                hoveredGuid = null;
            }

            // Sinh ảnh tĩnh hoặc lấy từ Cache
            Texture2D staticThumb = GetOrGenerateStaticThumbnail(guid, prefab);
            if (staticThumb != null)
            {
                // Xóa mờ cái khung xám Unity mặc định, vẽ ảnh tĩnh mới đè lên
                EditorGUI.DrawRect(imageRect, new Color(0.15f, 0.15f, 0.15f, 1f));
                GUI.DrawTexture(imageRect, staticThumb, ScaleMode.ScaleToFit);
            }
        }
        else
        {
            // ===== NẾU ĐANG CHỈ CHUỘT VÀO =====
            
            if (hoveredGuid != guid)
            {
                hoveredGuid = guid;
                SetupPreview(prefab);
            }

            if (activePreviewUtility != null && currentPreviewObject != null)
            {
                activePreviewUtility.BeginPreview(imageRect, GUIStyle.none);
                activePreviewUtility.camera.Render();
                Texture previewTexture = activePreviewUtility.EndPreview();
                
                EditorGUI.DrawRect(imageRect, new Color(0.15f, 0.15f, 0.15f, 1f));
                GUI.DrawTexture(imageRect, previewTexture, ScaleMode.ScaleToFit);
                
                if (e.type == EventType.Repaint)
                {
                    EditorApplication.RepaintProjectWindow();
                }
            }
        }

        // Vẽ nút Play nhỏ ở góc Icon cho biết đây là FX
        Rect iconRect = new Rect(imageRect.x + imageRect.width - 24, imageRect.y + 4, 20, 20);
        GUI.Box(iconRect, "►", EditorStyles.helpBox);
    }

    private static Texture2D GetOrGenerateStaticThumbnail(string guid, GameObject prefab)
    {
        // Trả về ảnh có sẵn nếu từng tính toán cho FX này rồi
        if (staticThumbnailsCache.TryGetValue(guid, out Texture2D tex) && tex != null)
        {
            return tex;
        }

        if (staticThumbUtility == null)
            staticThumbUtility = new PreviewRenderUtility();

        GameObject obj = staticThumbUtility.InstantiatePrefabInScene(prefab);
        
        staticThumbUtility.camera.transform.position = new Vector3(0, 0, -8f);
        staticThumbUtility.camera.transform.LookAt(Vector3.zero);
        staticThumbUtility.camera.clearFlags = CameraClearFlags.SolidColor;
        staticThumbUtility.camera.backgroundColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        staticThumbUtility.ambientColor = Color.white;

        ParticleSystem[] particleSystems = obj.GetComponentsInChildren<ParticleSystem>();
        foreach (var p in particleSystems)
        {
            p.Play(true);
            // THUẬT TOÁN ĐỈNH CAO: Tua lố đi 0.5s (~ 30 frames) để hạt nở tung ra chứ không chụp hình lúc t=0
            p.Simulate(0.5f, true, true);
        }

        // Render ra kết quả độ phân giải 128x128
        staticThumbUtility.BeginPreview(new Rect(0, 0, 128, 128), GUIStyle.none);
        staticThumbUtility.camera.Render();
        Texture result = staticThumbUtility.EndPreview();

        // Chuyển RenderTexture sang Texture2D để có thể vứt cái object mẫu đi (tiết kiệm bộ nhớ siêu sâu)
        RenderTexture rt = result as RenderTexture;
        Texture2D finalTex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        finalTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        finalTex.Apply();
        RenderTexture.active = null;

        Object.DestroyImmediate(obj);

        // Lưu vào bộ nhớ tam cache
        staticThumbnailsCache[guid] = finalTex;
        return finalTex;
    }

    private static void SetupPreview(GameObject prefab)
    {
        CleanupPreview();

        activePreviewUtility = new PreviewRenderUtility();
        currentPreviewObject = activePreviewUtility.InstantiatePrefabInScene(prefab);
        
        activePreviewUtility.camera.transform.position = new Vector3(0, 0, -8f);
        activePreviewUtility.camera.transform.LookAt(Vector3.zero);
        activePreviewUtility.camera.clearFlags = CameraClearFlags.SolidColor;
        activePreviewUtility.camera.backgroundColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        activePreviewUtility.ambientColor = Color.white;
        
        ParticleSystem[] particleSystems = currentPreviewObject.GetComponentsInChildren<ParticleSystem>();
        foreach (var p in particleSystems)
        {
            p.Play(true);
        }
        lastUpdateTime = EditorApplication.timeSinceStartup;
    }

    private static void OnEditorUpdate()
    {
        if (currentPreviewObject != null && activePreviewUtility != null)
        {
            double timeSinceStartup = EditorApplication.timeSinceStartup;
            float deltaTime = (float)(timeSinceStartup - lastUpdateTime);
            lastUpdateTime = timeSinceStartup;

            ParticleSystem[] particleSystems = currentPreviewObject.GetComponentsInChildren<ParticleSystem>();
            foreach (var ps in particleSystems)
            {
                ps.Simulate(deltaTime, true, false);
            }
        }
    }

    private static void CleanupPreview()
    {
        if (activePreviewUtility != null)
        {
            activePreviewUtility.Cleanup();
            activePreviewUtility = null;
        }
        currentPreviewObject = null;
    }
}
