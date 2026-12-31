using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CatCard.EditorTools
{
    [CustomEditor(typeof(CompanionCatalog))]
    internal sealed class CompanionCatalogEditor : Editor
    {
        private int tab, catIndex, passiveIndex, activeIndex;
        private bool showGallery = true;
        private GUIStyle galleryLabel;
        private readonly Dictionary<Texture2D, RenderTexture> previews = new Dictionary<Texture2D, RenderTexture>();
        private string issue;
        private CompanionCatalog Catalog => (CompanionCatalog)target;

        [MenuItem("CatCard/猫咪伙伴配置")]
        private static void Open()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CompanionCatalog>(CompanionCatalogChecks.Path);
            if (!catalog) { Debug.LogError("未找到 " + CompanionCatalogChecks.Path); return; }
            Selection.activeObject = catalog;
            EditorGUIUtility.PingObject(catalog);
        }

        private void OnEnable()
        {
            Undo.undoRedoPerformed += Refresh;
            EditorApplication.projectChanged += ReleasePreviews;
            Refresh();
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= Refresh;
            EditorApplication.projectChanged -= ReleasePreviews;
            ReleasePreviews();
        }

        private void ReleasePreviews()
        {
            foreach (var preview in previews.Values) DestroyImmediate(preview);
            previews.Clear();
        }

        private void Refresh()
        {
            issue = CompanionCatalogChecks.FindIssue(Catalog);
            Repaint();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            if (issue != null) EditorGUILayout.HelpBox(issue, MessageType.Error);
            if (Catalog.companions == null || Catalog.skills == null ||
                Catalog.companions.Length == 0 || Catalog.skills.Length == 0 ||
                Catalog.companions.Any(c => c == null) || Catalog.skills.Any(s => s == null))
            {
                if (DrawDefaultInspector()) Refresh();
                return;
            }

            var passives = Catalog.skills.Where(s => !s.IsActive).ToArray();
            var actives = Catalog.skills.Where(s => s.IsActive).ToArray();
            int next = GUILayout.Toolbar(tab, new[] { $"伙伴 {Catalog.companions.Length}",
                $"被动 {passives.Length}", $"主动 {actives.Length}" }, GUILayout.Height(24));
            if (next != tab) { GUI.FocusControl(null); tab = next; }

            EditorGUILayout.Space(6);
            float oldWidth = EditorGUIUtility.labelWidth;
            try
            {
                EditorGUIUtility.labelWidth = 78;
                if (tab == 0) DrawCompanion(passives, actives);
                else if (tab == 1) DrawSkill(passives, ref passiveIndex);
                else DrawSkill(actives, ref activeIndex);
            }
            finally { EditorGUIUtility.labelWidth = oldWidth; }
            if (serializedObject.ApplyModifiedProperties()) Refresh();
        }

        private void DrawCompanion(CompanionSkill[] passives, CompanionSkill[] actives)
        {
            var cats = Catalog.companions;
            catIndex = Mathf.Clamp(catIndex, 0, cats.Length - 1);
            catIndex = EditorGUILayout.Popup("选择伙伴", catIndex, cats.Select(c => c.id + "   " + c.displayName).ToArray());
            showGallery = EditorGUILayout.Foldout(showGallery, "立绘一览", true);
            if (showGallery) DrawGallery(cats);
            var cat = cats[catIndex];
            var data = serializedObject.FindProperty("companions").GetArrayElementAtIndex(catIndex);
            var picture = GUILayoutUtility.GetRect(0, 144, GUILayout.ExpandWidth(true));
            if (cat.Portrait) GUI.DrawTexture(picture, PreviewArt(cat.Portrait), ScaleMode.ScaleToFit);
            EditorGUILayout.Space(4);

            Field(data, "displayName", "名字");
            Field(data, "appearance", "品种 / 花色");
            Field(data, "playStyle", "流派");
            if (cat.ShowingAlternate) Field(data, "alternateDescription", "备用图描述", "留空时沿用主立绘描述");
            else Field(data, "description", "形象描述");
            Field(data, "portrait", "主立绘");
            Field(data, "alternatePortrait", "备用立绘");
            if (cat.alternatePortrait || cat.useAlternatePortrait)
                Field(data, "useAlternatePortrait", "使用备用图");

            EditorGUILayout.Space(8);
            DrawSlot(data.FindPropertyRelative("passiveId"), passives, false);
            DrawSlot(data.FindPropertyRelative("activeId"), actives, true);
        }

        private void DrawGallery(CatCompanion[] cats)
        {
            const int height = 79;
            if (galleryLabel == null)
                galleryLabel = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter };
            int columns = Mathf.Clamp(Mathf.FloorToInt((EditorGUIUtility.currentViewWidth - 30) / 64), 2, 7);
            int rows = (cats.Length + columns - 1) / columns;
            var area = EditorGUILayout.GetControlRect(false, rows * height);
            float width = area.width / columns;
            for (int i = 0; i < cats.Length; i++)
            {
                var cell = new Rect(area.x + i % columns * width, area.y + i / columns * height,
                    width - 3, height - 3);
                var cat = cats[i];
                var tooltip = new GUIContent("", cat.id + "  " + cat.displayName + "  " + cat.playStyle);
                if (GUI.Toggle(cell, catIndex == i, tooltip, GUI.skin.button) && catIndex != i)
                {
                    GUI.FocusControl(null);
                    catIndex = i;
                }
                var image = new Rect(cell.x + 3, cell.y + 3, cell.width - 6, cell.height - 23);
                if (cat.Portrait) GUI.DrawTexture(image, PreviewArt(cat.Portrait), ScaleMode.ScaleToFit);
                var text = new Rect(cell.x, image.yMax, cell.width, 19);
                GUI.Label(text, (catIndex == i ? "· " : "") + cat.displayName, galleryLabel);
            }
        }

        // The full-size J/Q/K print originals have no mipmaps. Cache smooth thumbnails
        // in the inspector only, keeping the playing card import settings unchanged.
        private Texture PreviewArt(Texture2D image)
        {
            if (image.mipmapCount > 1 || image.height <= 144 || Event.current.type != EventType.Repaint) return image;
            if (previews.TryGetValue(image, out var preview) && preview && preview.IsCreated()) return preview;
            if (!preview)
            {
                preview = new RenderTexture(Mathf.Max(1, image.width / 2), Mathf.Max(1, image.height / 2), 0)
                {
                    hideFlags = HideFlags.HideAndDontSave, useMipMap = true, filterMode = FilterMode.Trilinear
                };
                previews[image] = preview;
            }
            var previous = RenderTexture.active;
            try { Graphics.Blit(image, preview); }
            finally { RenderTexture.active = previous; }
            return preview;
        }

        private void DrawSlot(SerializedProperty slot, CompanionSkill[] choices, bool active)
        {
            string id = slot.stringValue;
            int index = Array.FindIndex(choices, x => x.id == id);
            bool missing = index < 0 && !string.IsNullOrEmpty(id);
            var names = choices.Select(Label).Prepend("留空").ToList();
            // Preserve an unknown ID until the user explicitly fixes or clears it.
            if (missing) names.Add("无效引用  " + id);
            int current = missing ? names.Count - 1 : index + 1;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    int selected = EditorGUILayout.Popup(active ? "主动技能" : "被动技能", current, names.ToArray());
                    if (selected != current)
                    {
                        index = selected - 1;
                        slot.stringValue = index < 0 ? "" : choices[index].id;
                    }
                    using (new EditorGUI.DisabledScope(index < 0))
                    {
                        if (GUILayout.Button("编辑", GUILayout.Width(46)))
                        {
                            if (active) activeIndex = index;
                            else passiveIndex = index;
                            tab = active ? 2 : 1;
                            GUI.FocusControl(null);
                        }
                    }
                }
                if (index >= 0) Preview(choices[index]);
            }
        }

        private void DrawSkill(CompanionSkill[] choices, ref int index)
        {
            if (choices.Length == 0) { EditorGUILayout.LabelField("此类技能暂时为空"); return; }
            index = EditorGUILayout.Popup("选择技能", Mathf.Clamp(index, 0, choices.Length - 1),
                choices.Select(Label).ToArray());
            var skill = choices[index];
            var data = serializedObject.FindProperty("skills").GetArrayElementAtIndex(Array.IndexOf(Catalog.skills, skill));
            var owners = Catalog.companions.Where(c => (skill.IsActive ? c.activeId : c.passiveId) == skill.id)
                .Select(c => c.displayName).ToArray();
            EditorGUILayout.LabelField("使用伙伴", owners.Length == 0 ? "暂未分配" : string.Join("、", owners),
                EditorStyles.wordWrappedLabel);
            EditorGUILayout.Space(4);
            Field(data, "displayName", "技能名称");
            Field(data, "category", "分类");
            using (new EditorGUI.DisabledScope(true))
                Field(data, "effect", "效果类型");
            Field(data, "timing", "触发时机");
            if (skill.timing == CompanionTiming.Hand || skill.timing == CompanionTiming.Stage ||
                skill.timing == CompanionTiming.Shop) Field(data, "uses", "触发次数");

            EditorGUILayout.Space(6);
            string template = skill.description + skill.notes;
            void Tuning(string key, string label)
            {
                string token = "{" + key + "}";
                var value = data.FindPropertyRelative(key);
                if (template.Contains(token) || (key == "factor" ? value.floatValue != 0 : value.intValue != 0))
                    Field(data, key, label, "在说明或备注里使用 " + token + " 引用数值");
            }
            Tuning("amount", "效果数值");
            Tuning("threshold", skill.effect == CompanionEffect.LowRankBonus ? "点数上限" : "新牌门槛");
            Tuning("cap", "效果上限");
            Tuning("cost", "换牌消耗");
            Tuning("factor", "倍率乘数");
            Field(data, "description", "技能说明");
            Field(data, "notes", "规则备注");
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("效果预览", EditorStyles.boldLabel);
            Preview(skill);
            if (!string.IsNullOrEmpty(skill.notes)) EditorGUILayout.LabelField(skill.Notes, EditorStyles.wordWrappedLabel);
        }

        private static void Field(SerializedProperty owner, string key, string label, string tip = null) =>
            EditorGUILayout.PropertyField(owner.FindPropertyRelative(key), new GUIContent(label, tip));

        private static string Label(CompanionSkill s) => $"{s.id}   {s.displayName}  ·  {s.category}";

        private static void Preview(CompanionSkill skill) =>
            EditorGUILayout.LabelField(skill.Frequency + "  ·  " + skill.Description, EditorStyles.wordWrappedLabel);
    }
}
