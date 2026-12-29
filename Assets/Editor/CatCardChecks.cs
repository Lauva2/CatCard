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
            ValidateDeck();
            ValidateRanks();
            var stock = AssetDatabase.LoadAssetAtPath<Mesh>(CardMeshBuilder.AssetPath);
            Check(stock && stock.vertices.Any(v => Mathf.Abs(v.x) < .01f && Mathf.Abs(v.y) < .01f)
                && stock.bounds.size.z > .24f, "Rebuild the flexible card mesh");
            var menuAssets = AssetDatabase.GetDependencies(scenes[0]);
            foreach (var sound in new[] { "Chirp", "Slide", "Land", "Deal", "Rustle" })
                Check(menuAssets.Contains("Assets/Audio/" + sound + ".wav"), "Missing sound: " + sound);
            foreach (var guid in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Shaders" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                Check(shader && !ShaderUtil.ShaderHasError(shader), "Shader import failed: " + path);
            }
            foreach (var table in TablePreviewWindow.Models)
                ValidateTable(table, table == "Desk" ? scenes[0] : "Assets/Scenes/MainGame.unity");

            var game = new RummyRound();
            Check(!game.Play() && !game.Swap(), "Empty selection rejected");
            var opening = game.Table;
            game.SelectHint();
            Check(game.CanPlay && game.Score == 0 && game.Hands == 4 && game.LastPlay == null &&
                game.Table == opening, "A suggested hand must not resolve the move");
            game.Clear();
            game.Toggle(14);
            Check(!game.CanPlay && !game.Play() && game.CanSwap && game.Score == 0 && game.Table == opening,
                "Incomplete selection changes no score or board");
            game.Clear();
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
            Act(game, 3); Act(game, 3); Act(game, 19, true);
            Act(game, 254); Act(game, 7, true); Act(game, 216);
            Check(game.Hands == 0 && game.Score == game.Target && game.Status == RoundStatus.Passed,
                "Final hand at exact target");
            game.Retry();
            Act(game, 3); Act(game, 3); Act(game, 224); Act(game, 120);
            Check(game.Status == RoundStatus.Failed && !game.Play(), "Hands exhausted");
            game.Retry();
            Act(game, 3); Act(game, 3); Act(game, 1, true); Act(game, 7, true); Act(game, 35, true);
            Check(!game.HasMoves && !game.CanPlay && game.CanRedraw && game.Swap(true) && game.Hands == 1,
                "No-move recovery");
            Debug.Log($"CatCard checks passed. {paths.Length} UI prefabs, 4 tables, 2D kitten, 52 printed cards, sound, scenes and scoring.");
        }

        private static void ValidateDeck()
        {
            const string path = CardDeckPreview.Path;
            var entry = AddressableAssetSettingsDefaultObject.Settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(path));
            Check(entry != null && entry.address == CardDeck.Address, "Missing deck address");
            var deck = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<CardDeck>();
            Check(deck && deck.Count == RummyRules.DeckSize && deck.GetComponentsInChildren<CardView>().Length == deck.Count,
                "Incomplete gallery");
            var back = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Cards/Back.png");
            foreach (var portrait in new[] { "J_Liaoli", "Q_Nuomi", "K_Aoliao" })
            {
                var image = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Cards/Portraits/" + portrait + ".png");
                Check(image && image.width > 0 && image.height > 0, "Missing portrait " + portrait);
            }
            var faces = new System.Collections.Generic.HashSet<Texture>();
            for (int id = 0; id < deck.Count; id++)
            {
                var view = deck[id];
                string name = RummyRules.Name(id);
                Check(view && view.CardId == id && view.transform.IsChildOf(deck.transform), "Gallery entry " + name);
                var source = PrefabUtility.GetCorrespondingObjectFromSource(view);
                Check(source && source.CardId == id && PrefabUtility.GetPrefabAssetType(source) == PrefabAssetType.Variant,
                    "Missing prefab variant for " + name);
                var paper = view.GetComponentsInChildren<MeshRenderer>().Single(r => r.enabled).sharedMaterial;
                Check(paper && paper.shader.name == "CatCard/CardPaper" && back && paper.GetTexture("_Back") == back,
                    "Missing card stock or back on " + name);
                var face = paper.GetTexture("_Face");
                var facePath = AssetDatabase.GetAssetPath(source).Replace("Prefabs/Cards/", "Art/Cards/Faces/").Replace(".prefab", ".png");
                Check(face && AssetDatabase.GetAssetPath(face) == facePath && faces.Add(face), "Incorrect print on " + name);
            }
        }

        private static void ValidateRanks()
        {
            ScoredPlay EntireHand(params int[] cards)
            {
                var moves = RummyRules.Solve(Array.Empty<int[]>(), cards.ToList(), Partners.None);
                moves.TryGetValue((1 << cards.Length) - 1, out var result);
                return result;
            }

            var low = EntireHand(0, 1, 2);
            var high = EntireHand(9, 10, 11, 12);
            var kings = EntireHand(12, 25, 38, 51);
            Check(RummyRules.DeckSize == 52 && new RummyRound().Pile.Count == 40, "Full deck deal");
            Check(low != null && low.Run && low.Points == 6, "A starts a run and scores one");
            Check(high != null && high.Run && high.Points == 40 && high.Total == 50, "10-J-Q-K run");
            Check(kings != null && kings.Set && kings.Points == 40, "Four kings");
            Check(EntireHand(12, 0, 1) == null && EntireHand(11, 12, 0) == null, "K cannot connect to A");
            Check(EntireHand(10, 24, 38) == null && EntireHand(9, 23, 37) == null, "Equal scores are not equal ranks");
            Check(EntireHand(11, 12, 13) == null && EntireHand(49, 50, 51)?.Points == 30, "Suit boundaries");
        }

        private static void ValidateTable(string name, string scene)
        {
            string path = "Assets/Prefabs/Tables/" + name + ".prefab";
            Check(AssetDatabase.GetDependencies(scene).Contains(path), scene + " lacks " + name);
            var table = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<Tabletop>();
            Check(table && table.furniture && table.props, name + " missing model anchors");
            var materials = table.furniture.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Tables/" + name + ".png");
            Check(texture && materials.Any(m => m && m.HasProperty("_TableMap") && m.GetTexture("_TableMap") == texture),
                name + " missing surface texture");
            var accents = table.props.GetComponentsInChildren<TableAccent>(true);
            Check(accents.Length > 0 && accents.All(a => a.joints.All(j => j)), name + " missing prop or joint");
            if (name == "Scratcher")
            {
                var cat = table.props.GetComponentInChildren<TableKitten>(true);
                Check(cat && cat.art && cat.body && cat.head && cat.bell && cat.mouth && cat.heart && cat.glint
                    && cat.happy && cat.asleep && cat.meow && cat.doze && cat.curl && cat.beans, "Incomplete 2D kitten");
                Check(cat.ears.Length == 2 && cat.ears.All(ear => ear && ear.IsChildOf(cat.head))
                    && cat.eyes.Length == 2 && cat.eyes.All(eye => eye && eye.transform.IsChildOf(cat.head))
                    && cat.paws.Length == 2 && cat.paws.All(paw => paw), "Kitten face or paws");
                Check(cat.mouth.sprite && cat.head.GetComponent<SpriteRenderer>() &&
                    cat.body.GetComponent<SpriteRenderer>(), "Kitten needs a face, a mouth and a body");
                var atlas = cat.mouth.sprite.texture;
                Check(new[] { cat.happy, cat.asleep, cat.meow, cat.doze, cat.curl, cat.beans }
                    .All(sprite => sprite.texture == atlas), "Kitten expression atlas");
                Check(cat.GetComponentsInChildren<Renderer>(true).All(r =>
                    r is SpriteRenderer part && part.sprite && part.sprite.texture == atlas
                    && part.sharedMaterial && part.sharedMaterial.shader.name == "CatCard/Kitten"),
                    "Check the kitten sprite atlas and material");
            }
            if (name == "MoonlitSill")
                Check(table.props.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(s => s.bones.Length == 7)
                    && accents.Any(a => a.kind == TableAccent.Kind.Tail && a.joints.Length == 7), "Tail rig");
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
