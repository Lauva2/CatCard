using System;
using System.IO;
using System.Linq;
using CatCard.UI;
using TMPro;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;

namespace CatCard.EditorTools
{
    public static class CatCardChecks
    {
        [MenuItem("CatCard/Validate Scenes, UI and Scoring")]
        public static void Validate()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Check(scenes.Length >= 2 && scenes[0] == "Assets/Scenes/MainMenu.unity" &&
                scenes.Contains("Assets/Scenes/MainGame.unity"), "Build scenes");
            var aa = AddressableAssetSettingsDefaultObject.Settings;
            Check(aa != null, "Addressables settings");
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UI" })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Check(paths.Length > 0, "Missing UI prefabs");
            foreach (var path in paths)
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var entry = aa.FindAssetEntry(AssetDatabase.AssetPathToGUID(path));
                Check(root.GetComponent<UIBase>() != null, path + " lacks a UIBase");
                Check(entry != null && !string.IsNullOrWhiteSpace(entry.address), "AA entry: " + path);
                Check(root.GetComponentsInChildren<UnityEngine.UI.Text>(true).Length == 0, "Non-TMP label: " + path);
                foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
                    Check(label.font != null && label.fontSharedMaterial != null, path + "/" + label.name);
            }
            var card = aa.FindAssetEntry(AssetDatabase.AssetPathToGUID("Assets/Prefabs/Cards/PlayingCard.prefab"));
            Check(card != null && card.address == "Cards/PlayingCard", "Playing card address");

            var game = new RummyRound();
            Check(!game.Play() && !game.Swap(), "Empty selection rejected");
            Act(game, 36, true); // Two of hearts and seven of diamonds
            Act(game, 63);
            Check(game.Score == 156 && game.Status == RoundStatus.Passed, "Single-hand clear");
            game.Advance(true);
            Check(game.Stage == 1 && game.Cats == Partners.Orange && game.Score == 0 && game.Hands == 4,
                "Stage transition");

            game = new RummyRound();
            Act(game, 3);
            Check(game.Score == 17, "Do not score old cards");
            Act(game, 27);
            Check(game.Score == 152 && game.LastPlay.Moved && game.LastPlay.Dual, "Rearrangement");
            game.Retry();
            Act(game, 1, true); Act(game, 24); Act(game, 7);
            Act(game, 1, true); Act(game, 51); Act(game, 1);
            Check(game.Hands == 0 && game.Score == game.Target && game.Status == RoundStatus.Passed,
                "Final hand at exact target");
            game.Retry();
            Act(game, 3); Act(game, 3); Act(game, 132); Act(game, 112);
            Check(game.Status == RoundStatus.Failed && !game.Play(), "Hands exhausted");
            game.Retry();
            Act(game, 1); Act(game, 24); Act(game, 1, true); Act(game, 1, true); Act(game, 1, true);
            Check(game.CanRedraw && game.Swap(true) && game.Hands == 1, "No-move recovery");
            Debug.Log($"CatCard checks passed. {paths.Length} UI prefabs, 3D card, build scenes and scoring.");
        }

        private static void Act(RummyRound r, int bits, bool swap = false)
        {
            for (int i = 0; i < r.Hand.Count; i++)
                if ((bits & (1 << i)) != 0) r.Toggle(r.Hand[i]);
            Check(swap ? r.Swap() : r.Play(), "Unexpected invalid action " + bits);
            Check(r.Pile.Concat(r.Hand).Concat(r.Table.SelectMany(g => g)).OrderBy(c => c)
                .SequenceEqual(Enumerable.Range(0, RummyRules.DeckSize)), "Lost or duplicated a card");
        }

        private static void Check(bool value, string reason)
        {
            if (!value) throw new InvalidDataException(reason);
        }
    }
}
