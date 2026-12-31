using System;
using System.Collections.Generic;
using System.IO;
using CatCard.UI;
using TMPro;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace CatCard.EditorTools
{
    internal static class CompanionCatalogChecks
    {
        internal const string Path = "Assets/Configs/Companions.asset";

        internal static void Validate()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (!settings) throw new InvalidDataException("缺少 Addressables 设置。");
            var entries = new List<AddressableAssetEntry>();
            settings.GetAllAssets(entries, false);
            entries.RemoveAll(entry => entry.address != CompanionCatalog.Address);
            if (entries.Count != 1 || entries[0].AssetPath != Path)
                throw new InvalidDataException($"地址 {CompanionCatalog.Address} 必须唯一并指向 {Path}。");

            var catalog = AssetDatabase.LoadAssetAtPath<CompanionCatalog>(Path);
            var issue = FindIssue(catalog);
            if (issue != null) throw new InvalidDataException(issue);
            ValidateMenu(settings, catalog);
            ValidateCheckpoint(catalog.companions[0].id);

            // Exercise reassignment and opposite-slot rejection without changing a saved companion.
            var probe = new CatCompanion();
            foreach (var skill in catalog.skills)
            {
                probe.passiveId = probe.activeId = skill.id;
                if (catalog.PassiveFor(probe) != (skill.IsActive ? null : skill) ||
                    catalog.ActiveFor(probe) != (skill.IsActive ? skill : null))
                    throw new InvalidDataException($"技能 {skill.id} 更换后未正确匹配技能栏。");
            }
            probe.passiveId = probe.activeId = "";
            if (catalog.PassiveFor(probe) != null || catalog.ActiveFor(probe) != null)
                throw new InvalidDataException("清空技能栏后不应自动分配技能。");
        }

        private static void ValidateMenu(AddressableAssetSettings settings, CompanionCatalog catalog)
        {
            const string albumPath = "Assets/Prefabs/UI/CompanionAlbum.prefab";
            var entry = settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(albumPath));
            var album = AssetDatabase.LoadAssetAtPath<GameObject>(albumPath)?.GetComponent<CompanionAlbumUI>();
            if (entry?.address != "UI/CompanionAlbum" || !album || album.Layer != UILayer.Pop ||
                album.catalog != catalog || !album.font || !album.albumArt || !album.cardBack ||
                !album.rounded || !album.actionButton || !album.speaker || !album.mutedSpeaker || !album.paw)
                throw new InvalidDataException("伙伴图鉴地址、界面层或素材引用不完整。");

            var menu = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/MainMenu.prefab")?.GetComponent<MainMenuUI>();
            if (!menu || !menu.heading || !menu.actions || !menu.focusMark || !menu.quitButton ||
                menu.heading.GetComponentInChildren<TMP_Text>()?.text != "猫猫牌")
                throw new InvalidDataException("主菜单标题、按键组或键盘焦点缺失。");
            foreach (var key in menu.GetComponentsInChildren<TableItem>(true))
                if (key.GetComponent<UnityEngine.UI.Button>() &&
                    (!key.model || !key.model.GetComponent<MeshFilter>().sharedMesh))
                    throw new InvalidDataException($"主菜单按键 {key.name} 缺少模型。");

            var prompt = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/NewGame.prefab")?.GetComponent<NewGameUI>();
            if (!prompt || !prompt.title || !prompt.warning || !prompt.confirmText)
                throw new InvalidDataException("新游戏和退出确认框缺少文案引用。");
        }

        private static void ValidateCheckpoint(string id)
        {
            var save = JsonUtility.FromJson<PlayerProgress>("{\"version\":1}");
            if (save.AlternatePortrait || !string.IsNullOrEmpty(save.CompanionId))
                throw new InvalidDataException("旧存档必须允许未选伙伴。");
            var round = new RummyRound();
            save.CompanionId = id;
            save.AlternatePortrait = true;
            save.Remember(round, round.Hand, HandSort.Manual);
            var copy = JsonUtility.FromJson<PlayerProgress>(JsonUtility.ToJson(save));
            if (!copy.TryContinue(out _) || copy.CompanionId != id || !copy.AlternatePortrait)
                throw new InvalidDataException("续局时必须保留伙伴和造型。");
        }

        internal static string FindIssue(CompanionCatalog catalog)
        {
            if (!catalog) return $"无法读取伙伴配置 {Path}。";
            if (catalog.companions == null || catalog.companions.Length == 0) return "缺少猫咪伙伴。";
            if (catalog.skills == null || catalog.skills.Length == 0) return "缺少候选技能。";

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var skill in catalog.skills)
            {
                if (skill == null || !ValidId(skill.id)) return "技能编号不能为空或带有首尾空格。";
                if (!ids.Add(skill.id)) return $"技能编号 {skill.id} 重复。";
                if (string.IsNullOrWhiteSpace(skill.displayName) || string.IsNullOrWhiteSpace(skill.description))
                    return $"技能 {skill.id} 缺少名称或说明。";
                if (!Enum.IsDefined(typeof(CompanionEffect), skill.effect) ||
                    !Enum.IsDefined(typeof(CompanionTiming), skill.timing)) return $"技能 {skill.id} 的效果或触发时机无效。";
                if (skill.uses < 1 || skill.amount < 0 || skill.threshold < 0 || skill.cap < 0 || skill.cost < 0 ||
                    skill.factor < 0 || float.IsNaN(skill.factor) || float.IsInfinity(skill.factor))
                    return $"技能 {skill.id} 的次数须为正数，其他数值须为有限的非负数。";
                if (Unresolved(skill.Description) || Unresolved(skill.Notes))
                    return $"技能 {skill.id} 的说明或备注含未识别的占位符。";
            }

            ids.Clear();
            foreach (var cat in catalog.companions)
            {
                if (cat == null || !ValidId(cat.id)) return "伙伴编号不能为空或带有首尾空格。";
                if (!ids.Add(cat.id)) return $"伙伴编号 {cat.id} 重复。";
                if (string.IsNullOrWhiteSpace(cat.displayName)) return $"伙伴 {cat.id} 缺少名称。";
                if (!cat.portrait) return $"{cat.displayName} 缺少主立绘。";
                if (cat.useAlternatePortrait && !cat.alternatePortrait) return $"{cat.displayName} 启用了备用立绘，但尚未指定图片。";
                if (!string.IsNullOrEmpty(cat.passiveId) && catalog.PassiveFor(cat) == null)
                    return $"{cat.displayName} 的被动技能 {cat.passiveId} 不存在或类型不符。";
                if (!string.IsNullOrEmpty(cat.activeId) && catalog.ActiveFor(cat) == null)
                    return $"{cat.displayName} 的主动技能 {cat.activeId} 不存在或类型不符。";
            }
            return null;
        }

        private static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();
        private static bool Unresolved(string text) => text.Contains("{") || text.Contains("}");
    }
}
