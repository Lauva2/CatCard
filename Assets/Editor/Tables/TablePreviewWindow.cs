using UnityEditor;
using UnityEngine;

namespace CatCard.EditorTools
{
    // Inspect the same FBX, material and timing as the player, in an isolated
    // preview scene. No need to play through the preceding rounds to test a prop.
    public sealed class TablePreviewWindow : EditorWindow
    {
        internal static readonly string[] Models = { "Desk", "Scratcher", "Blanket", "MoonlitSill" };
        private static readonly string[] Titles = { "木桌", "猫抓板", "针织毯", "月夜窗台" };
        private const float Aspect = 16f / 9;
        private PreviewRenderUtility preview;
        private Tabletop table;
        private int selected = 1;
        private bool moving = true, props = true, window = true, atmosphere = true;
        private Vector2? pressedAt;
        private Vector3 focus;
        private float windowAmount, airAmount;
        private double lastDraw;
        private float pitch = 69.65f, yaw, distance = 14.72f;

        [MenuItem("CatCard/Tabletop Preview")]
        private static void Open()
        {
            var editor = GetWindow<TablePreviewWindow>("桌面预览");
            editor.minSize = new Vector2(565, 346);
        }

        private void OnEnable() => wantsMouseMove = true;
        private void OnDisable() => Release();
        private void OnProjectChange() { Release(); Repaint(); }

        private void Release()
        {
            preview?.Cleanup();
            preview = null;
            table = null;
            pressedAt = null;
        }

        private void Update()
        {
            if (moving && hasFocus && EditorApplication.timeSinceStartup - lastDraw > 1.0/30) Repaint();
        }

        private void OnGUI()
        {
            int next = GUILayout.Toolbar(selected, Titles);
            if (next != selected) { selected = next; Release(); }
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                props = GUILayout.Toggle(props, "道具", EditorStyles.toolbarButton);
                window = GUILayout.Toggle(window, "窗光", EditorStyles.toolbarButton);
                atmosphere = GUILayout.Toggle(atmosphere, "氛围", EditorStyles.toolbarButton);
                moving = GUILayout.Toggle(moving, "动画", EditorStyles.toolbarButton);
                if (GUILayout.Button("落牌反应", EditorStyles.toolbarButton) && table) { moving = true; table.React(); }
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("游戏视角", EditorStyles.toolbarButton)) { focus = Vector3.zero; pitch = 69.65f; yaw = 0; distance = 14.72f; }
                if (GUILayout.Button("斜视", EditorStyles.toolbarButton)) { focus = Vector3.zero; pitch = 39; yaw = 21; distance = 19.2f; }
                if (GUILayout.Button("定位预制体", EditorStyles.toolbarButton))
                    EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>(Path));
            }
            var rect = GUILayoutUtility.GetRect(0, 4096, 0, 4096, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (rect.width <= 0 || rect.height <= 0) return;
            if (rect.width > Aspect * rect.height)
            {
                rect.x += (rect.width - rect.height * Aspect) / 2;
                rect.width = rect.height * Aspect;
            }
            else
            {
                rect.y += (rect.height - rect.width / Aspect) / 2;
                rect.height = rect.width / Aspect;
            }
            var ev = Event.current;
            if (rect.Contains(ev.mousePosition))
            {
                var p = Rect.PointToNormalized(rect, ev.mousePosition);
                p.y = 1 - p.y;
                if (ev.type == EventType.MouseMove && moving && table)
                    table.Watch(Vector2.Scale(p - Vector2.one * .5f, new Vector2(1600, 900)), 0);
                if (ev.type == EventType.MouseDown && ev.button == 0) pressedAt = ev.mousePosition;
                if (ev.type == EventType.MouseUp && ev.button == 0 && pressedAt.HasValue && table &&
                    (pressedAt.Value - ev.mousePosition).sqrMagnitude < 16 &&
                    table.TryTap(preview.camera.ViewportPointToRay(p)))
                {
                    moving = true;
                    Repaint();
                }
                EditorGUIUtility.AddCursorRect(rect, MouseCursor.Orbit);
                if (ev.type == EventType.MouseDrag && ev.button == 0)
                {
                    if (pressedAt.HasValue && (pressedAt.Value - ev.mousePosition).sqrMagnitude >= 16) pressedAt = null;
                    yaw += ev.delta.x * .42f;
                    pitch = Mathf.Clamp(pitch - ev.delta.y * .38f, 12, 89);
                    ev.Use(); Repaint();
                }
                if (ev.type == EventType.MouseDrag && ev.button == 2 && preview != null)
                {
                    var offset = new Vector2(ev.delta.x / rect.width, -ev.delta.y / rect.height);
                    if (OnTable(p - offset, out var previous) && OnTable(p, out var current))
                        MoveFocus(previous - current);
                    ev.Use(); Repaint();
                }
                if (ev.type == EventType.ScrollWheel && preview != null)
                {
                    float nextDistance = Mathf.Clamp(distance * Mathf.Exp(ev.delta.y * .038f), 2.8f, 32);
                    if (OnTable(p, out var hit))
                        MoveFocus((hit - focus) * (1 - nextDistance / distance));
                    distance = nextDistance;
                    ev.Use(); Repaint();
                }
            }
            if (ev.type == EventType.MouseUp) pressedAt = null;
            if (ev.type != EventType.Repaint) return;
            var before = Shader.GetGlobalVector("_CatWindow");
            var lamp = Shader.GetGlobalVector("_CatLamp");
            var room = Shader.GetGlobalVector("_CatRoom");
            try
            {
                if (preview == null) Initialize();
                preview.BeginPreview(rect, GUIStyle.none);
                Render();
                GUI.DrawTexture(rect, preview.EndPreview(), ScaleMode.StretchToFill, false);
            }
            finally
            {
                Shader.SetGlobalVector("_CatWindow", before);
                Shader.SetGlobalVector("_CatLamp", lamp);
                Shader.SetGlobalVector("_CatRoom", room);
            }
        }

        private string Path => "Assets/Prefabs/Tables/" + Models[selected] + ".prefab";

        private bool OnTable(Vector2 viewport, out Vector3 point)
        {
            var ray = preview.camera.ViewportPointToRay(viewport);
            bool hit = new Plane(Vector3.up, 0).Raycast(ray, out var depth);
            point = ray.GetPoint(depth);
            return hit;
        }

        private void MoveFocus(Vector3 delta)
        {
            focus.x = Mathf.Clamp(focus.x + delta.x, -8, 8);
            focus.z = Mathf.Clamp(focus.z + delta.z, -4, 5);
        }

        private void Initialize()
        {
            preview = new PreviewRenderUtility();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            table = preview.InstantiatePrefabInScene(source).GetComponent<Tabletop>();
            windowAmount = table.windowLight;
            airAmount = table.atmosphere;
            preview.lights[0].intensity = 1;
            preview.lights[0].shadows = LightShadows.Soft;
            preview.lights[1].intensity = 0;
            table.Show(preview.lights[0], Aspect);
            table.Tick(1.4f, Aspect);
            lastDraw = EditorApplication.timeSinceStartup;
        }

        private void Render()
        {
            var camera = preview.camera;
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            camera.transform.SetPositionAndRotation(focus + rotation * Vector3.back * distance, rotation);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.11f, .082f, .08f);
            camera.nearClipPlane = .07f;
            camera.farClipPlane = 52;
            camera.aspect = Aspect;
            camera.fieldOfView = 34;
            table.props.gameObject.SetActive(props);
            table.windowLight = window ? windowAmount : 0;
            table.atmosphere = atmosphere ? airAmount : 0;
            double now = EditorApplication.timeSinceStartup;
            table.Tick(moving ? Mathf.Min((float)(now - lastDraw), .055f) : 0, Aspect);
            lastDraw = now;
            preview.Render(false, false);
        }
    }
}
