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
            ValidateControls();
            ValidateDeck();
            CompanionCatalogChecks.Validate();
            ValidateRanks();
            ValidateProgress();
            ValidateDirectedPlay();
            ValidateSessionUI();
            CollectionChecks.Validate();
            var stock = AssetDatabase.LoadAssetAtPath<Mesh>(CardMeshBuilder.AssetPath);
            Check(stock && stock.vertices.Any(v => Mathf.Abs(v.x) < .01f && Mathf.Abs(v.y) < .01f)
                && stock.bounds.size.z > .24f, "Rebuild the flexible card mesh");
            var menuAssets = AssetDatabase.GetDependencies(scenes[0]);
            foreach (var sound in new[] { "Chirp", "Slide", "Land", "Deal", "Rustle", "CollarBell",
                "CardLiftA", "CardLiftB", "CardBrushA", "CardBrushB", "CardPlaceA", "CardPlaceB", "CardStackA", "CardStackB" })
                Check(menuAssets.Contains("Assets/Audio/" + sound + ".wav"), "Missing sound: " + sound);
            foreach (var loop in new[] { "WindowBossa", "WindowRain", "GardenLeaves", "BlanketPurr", "SillCrickets" })
                Check(menuAssets.Contains("Assets/Audio/" + loop + ".ogg"), "Missing loop: " + loop);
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
            Check(game.Score == 208 && game.Status == RoundStatus.Passed &&
                game.LastPlay.Points == 32 && game.LastPlay.BaseScore == 52 &&
                game.LastPlay.Multiplier == 4 && game.LastPlay.Moved && game.LastPlay.Dual &&
                game.Table == game.LastPlay.Groups, "32 points + both meld types, multiplier 4");
            game.Advance();
            Check(game.Stage == 1 && game.Score == 0 && game.Hands == 4,
                "Stage transition");

            game = new RummyRound();
            Act(game, 3);
            Check(game.Score == 17, "Do not score old cards");
            Act(game, 27);
            Check(game.Score == 152 && game.LastPlay.Moved && game.LastPlay.Dual, "Rearrangement");
            game.Retry();
            Act(game, 25);
            Check(game.Score == 93 && game.LastPlay.MovedCard == 4, "Fresh + moved card in the same group");
            Act(game, 7);
            Check(game.Score == 155 && game.LastPlay.Multiplier == 2, "New three-card run");
            game.Retry();
            Act(game, 1); Act(game, 76, true); Act(game, 7); Act(game, 28); Act(game, 8);
            Check(game.Hands == 0 && game.Score == game.Target && game.Status == RoundStatus.Passed,
                "Final hand at exact target");
            game.Retry();
            Act(game, 3); Act(game, 1); Act(game, 1); Act(game, 224);
            Check(game.Status == RoundStatus.Failed && !game.Play(), "Hands exhausted");
            game.Retry();
            Act(game, 3); Act(game, 3); Act(game, 1, true); Act(game, 7, true); Act(game, 35, true);
            Check(!game.HasMoves && !game.CanPlay && game.CanRedraw && game.Swap(true) && game.Hands == 1,
                "No-move recovery");
            Debug.Log($"CatCard checks passed. {paths.Length} UI prefabs, 4 tables, 2D kitten, 52 printed cards, sound, scenes and scoring.");
        }

        private static void ValidateControls()
        {
            const string folder = "Assets/Prefabs/UI/";
            var hand = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Hand.prefab").GetComponent<HandUI>();
            Check(hand && hand.swap && hand.submit && hand.byRank && hand.bySuit &&
                hand.byRank != hand.bySuit && hand.rankMark && hand.suitMark && hand.tip && hand.points && hand.cardName, "Hand actions or sorting controls");
            Check(((RectTransform)hand.submit.transform).anchoredPosition.x < -200 &&
                ((RectTransform)hand.swap.transform).anchoredPosition.x > 200, "Play left, sort middle, exchange right");
            var sort = hand.byRank.transform.parent;
            Check(sort != hand.transform && sort == hand.bySuit.transform.parent &&
                sort.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text == "理牌" && t.enabled && !t.raycastTarget),
                "Rank and suit must share the sorting title");
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "GameHud.prefab").GetComponent<GameHudUI>();
            Check(hud && hud.score && hud.target && hud.combination && hud.context &&
                hud.baseScore && hud.multiplier && hud.feedback && hud.gain && hud.pointTag && hud.addedPoints &&
                hud.pointTag.GetComponent<CanvasGroup>() && hud.addedPoints.transform.IsChildOf(hud.pointTag) && !hud.pointTag.gameObject.activeSelf &&
                !hud.addedPoints.raycastTarget && !hud.gain.raycastTarget &&
                hud.basePage && hud.scorePage && hud.multiplierPage && hud.score.GetComponentInParent<TableItem>(true),
                "Missing counter fields");
            foreach (var ui in new UIBase[] { hand, hud })
            {
                var models = ui.GetComponentsInChildren<TableItem>(true);
                Check(models.Length == (ui == hand ? 5 : 4) && models.All(item => item.model && item.model.sharedMaterial &&
                    item.model.GetComponent<MeshFilter>().sharedMesh), "Missing desk object in " + ui.name);
            }
            string path = folder + "Stock.prefab";
            var entry = AddressableAssetSettingsDefaultObject.Settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(path));
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<StockUI>();
            Check(entry != null && entry.address == "UI/Stock" && view && view.total &&
                view.counts.Length == RummyRules.SuitCount && view.counts.All(n => n) &&
                view.cards.Length == RummyRules.DeckSize && !view.GetComponent<CanvasGroup>().blocksRaycasts,
                "Missing or obstructive stock inspector");
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Interface/StockFaces.png");
            for (int id = 0; id < view.cards.Length; id++)
            {
                var cell = view.cards[id];
                Check(cell && cell.texture == atlas && !cell.raycastTarget &&
                    Mathf.RoundToInt(cell.uvRect.x * RummyRules.RanksPerSuit) == RummyRules.Rank(id) - 1 &&
                    Mathf.RoundToInt((1 - cell.uvRect.yMax) * RummyRules.SuitCount) == RummyRules.Suit(id),
                    "Incorrect stock slot " + RummyRules.Name(id));
            }
        }

        private static void ValidateDeck()
        {
            const string path = CardDeckPreview.Path;
            var entry = AddressableAssetSettingsDefaultObject.Settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(path));
            Check(entry != null && entry.address == CardDeck.Address, "Missing deck address");
            var deck = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<CardDeck>();
            Check(deck && deck.Count == RummyRules.DeckSize && deck.GetComponentsInChildren<CardView>().Length == deck.Count,
                "Incomplete gallery");
            var assets = AssetDatabase.GetDependencies(path);
            Check(assets.Contains("Assets/Materials/Cards/Preview.mat"),
                "Missing preview material on the Addressable deck");
            foreach (var print in new[] { "Linen", "Slot", "Portraits/Plates", "Portraits/J_Parts",
                "Portraits/Q_Parts", "Portraits/K_Parts" })
                Check(assets.Contains("Assets/Art/Cards/" + print + ".png"), "Missing deck texture: " + print);
            foreach (var suit in new[] { "Spades", "Hearts", "Diamonds", "Clubs" })
            {
                var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Cards/Suits/" + suit + ".png");
                Check(icon && icon.width == icon.height, "Missing suit print " + suit);
            }
            var back = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Cards/Back.png");
            foreach (var portrait in new[] { "J_Liaoli", "Q_Nuomi", "K_Aoliao" })
            {
                var image = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Cards/Portraits/" + portrait + ".png");
                Check(image && image.width > 0 && image.height > 0, "Missing portrait " + portrait);
            }
            var glints = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Tables/Tap.png");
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
                Check(paper.HasProperty("_Tally") && paper.HasProperty("_Foil") && paper.HasProperty("_ScoreShade"),
                    "Missing scoring shader properties on " + name);
                var gleam = new SerializedObject(view).FindProperty("gleam").objectReferenceValue as MeshRenderer;
                Check(gleam && !gleam.enabled && gleam.sharedMaterial && gleam.sharedMaterial.mainTexture == glints &&
                    gleam.sharedMaterial.shader.name == "CatCard/Card gleam" && gleam.transform.IsChildOf(view.transform),
                    "Missing edge gleam on " + name);
                var face = paper.GetTexture("_Face");
                var facePath = AssetDatabase.GetAssetPath(source).Replace("Prefabs/Cards/", "Art/Cards/Faces/").Replace(".prefab", ".png");
                Check(face && AssetDatabase.GetAssetPath(face) == facePath && faces.Add(face), "Incorrect print on " + name);
            }
        }

        private static void ValidateProgress()
        {
            var r = new RummyRound();
            r.Toggle(17);
            Check(r.CanExtend && r.RelatedMask == 16 && r.BorrowableMask == 16UL, "Connect the two fives to the table");
            r.SelectHint();
            Check(!r.CanExtend && r.Selected == 25 && r.Score == 0, "Complete the selected five without playing");
            r.Clear();
            r.Toggle(14);
            r.SelectHint();
            Check(!r.CanExtend && r.Selected == 4, "Preserve an incomplete choice without a matching play");
            r.Clear();
            Act(r, 36, true);
            r.SelectHint();
            Check(r.Selected == 63, "Prefer a winning hand");
            var json = JsonUtility.ToJson(r.Capture());
            Check(RummyRound.TryRestore(JsonUtility.FromJson<RoundSave>(json), out var restored) &&
                restored.Selected == r.Selected && restored.Hand.SequenceEqual(r.Hand) &&
                restored.Pile.SequenceEqual(r.Pile) && restored.Play() && restored.BestScore == 208 &&
                restored.BestMultiplier == 4 && restored.Status == RoundStatus.Passed, "Resume a winning selection");
            var snapshot = restored.Capture();
            Check(RummyRound.TryRestore(snapshot, out var end) && end.BestScore == 208 &&
                end.BestCombination == restored.BestCombination && end.BestMultiplier == 4, "Restore stage records");
            snapshot.Score++;
            Check(!RummyRound.TryRestore(snapshot, out _), "Reject damaged progress");
            end.Retry();
            Check(end.BestScore == 0 && end.BestMultiplier == 0 && end.Hand.SequenceEqual(new RummyRound().Hand),
                "Retry the original deal with fresh stage records");
            var random = new RummyRound(false, 21);
            Check(random.OpeningSeed != -1 && random.OpeningSeed != new RummyRound(false, 21, random.OpeningSeed).OpeningSeed,
                "First stage changes between new games");
        }

        private static void ValidateDirectedPlay()
        {
            var round = new RummyRound(false, 7);
            Act(round, 164);
            round.Toggle(1);
            round.Toggle(27);
            round.Toggle(40);
            var first = round.Capture();
            Check(first.Version == 1 && !round.Play(16, 51) && round.Selected == first.Selected &&
                round.Hands == first.Hands && round.Score == first.Score, "Illegal target must not spend the play");
            Check(RummyRound.TryRestore(first, out var automatic), "Resume original save");
            automatic.Toggle(16);
            Check(automatic.Play() && automatic.LastPlay.Total == 90 && automatic.Capture().Version == 1,
                "Ordinary play still chooses the best score");
            Check(round.Play(16, 3) && round.LastPlay.Total == 40 && round.Score == 84 &&
                round.Table.Any(g => g.Length == 4 && g.All(id => RummyRules.Rank(id) == 4)),
                "Prefer the targeted four over the higher-scoring hearts run");
            var save = JsonUtility.FromJson<RoundSave>(JsonUtility.ToJson(round.Capture()));
            Check(save.Version == 2 && RummyRound.TryRestore(save, out var restored) &&
                restored.Score == round.Score && restored.Hand.SequenceEqual(round.Hand) &&
                restored.Table.SelectMany(g => g).SequenceEqual(round.Table.SelectMany(g => g)),
                "Resume the directed layout and score");
            var archive = new ReplayBook();
            archive.Restore(save, round.Hand.ToArray(), HandSort.Manual);
            var replay = archive.Latest.Open(false);
            Check(replay.Forward() && replay.NextDrag == 16 && replay.NextTarget == 3 &&
                replay.Forward() && replay.Round.Score == 84 && replay.Back() && replay.Round.Score == 44,
                "Step through legacy and directed plays in one replay");
            save.Version = 1;
            Check(!RummyRound.TryRestore(save, out _), "Legacy saves cannot contain a directed play");
        }

        private static void ValidateSessionUI()
        {
            T Panel<T>(string name) where T : UIBase
            {
                string path = "Assets/Prefabs/UI/" + name + ".prefab";
                var view = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<T>();
                var entry = AddressableAssetSettingsDefaultObject.Settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(path));
                Check(view && view.Layer == UILayer.Pop && entry != null && entry.address == "UI/" + name, "Popup " + name);
                return view;
            }

            var menu = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/MainMenu.prefab").GetComponent<MainMenuUI>();
            Check(menu.startButton && menu.continueButton && menu.newButton && menu.recordButton && menu.soundButton &&
                menu.practiceButton && menu.albumButton, "Menu session controls");
            var result = Panel<ResultUI>("Result");
            Check(result.card && result.stamp && result.crown && result.kitten && result.stageName && result.score &&
                result.target && result.bestHand && result.bestPoints && result.bestMultiplier && result.remaining &&
                result.again && result.menu && result.replay && result.replayBest, "Result card and stamp");
            var audio = Panel<SoundUI>("Sound");
            Check(audio.dismiss && audio.mute && audio.effects && audio.music && audio.music != audio.effects &&
                audio.music.maxValue == 100 && audio.effects.maxValue == 100 && audio.music.handleRect &&
                audio.effects.handleRect && audio.musicValue && audio.effectsValue &&
                audio.music.navigation.selectOnDown == audio.effects && audio.effects.navigation.selectOnDown == audio.mute,
                "Independent volume sliders and keyboard navigation");
            var record = Panel<RecordUI>("Record");
            Check(record.dismiss && record.replay && record.stage && record.hand && record.factor && record.plays &&
                record.runs && record.sets && record.multiple && record.dual && record.regroups, "Records book");
            var confirm = Panel<NewGameUI>("NewGame");
            Check(confirm.confirm && confirm.cancel && confirm.savedStage &&
                confirm.cancel.navigation.selectOnRight == confirm.confirm &&
                confirm.confirm.navigation.selectOnLeft == confirm.cancel, "Replace save confirmation");
        }

        private static void ValidateRanks()
        {
            ScoredPlay EntireHand(params int[] cards)
            {
                var moves = RummyRules.Solve(Array.Empty<int[]>(), cards.ToList());
                moves.TryGetValue((1 << cards.Length) - 1, out var result);
                return result;
            }

            var low = EntireHand(0, 1, 2);
            var high = EntireHand(9, 10, 11, 12);
            var kings = EntireHand(12, 25, 38, 51);
            Check(RummyRules.DeckSize == 52 && new RummyRound().Pile.Count == 40, "Full deck deal");
            Check(low != null && low.Run && low.Points == 6, "A starts a run and scores one");
            for (int id = 0; id < RummyRules.DeckSize; id++)
                Check(RummyRules.PipValue(id) == 1 + id % 13, "A through K points: " + id);
            Check(high != null && high.Run && high.Points == 46 && high.Total == 168, "10-J-Q-K run");
            Check(kings != null && kings.Set && kings.Points == 52 && kings.Total == 248, "Four kings");
            Check(low.Multiplier == 2 && EntireHand(1, 14, 27).Multiplier == 2, "Three-card melds");
            Check(EntireHand(1, 2, 3, 4, 5).Multiplier == 4 && EntireHand(1, 2, 3, 4, 5, 6, 7, 8).Multiplier == 7,
                "Long straights, including a full hand");
            Check(EntireHand(0, 1, 2, 16, 17, 18).Multiplier == 4, "Two separate runs");
            Check(EntireHand(12, 0, 1) == null && EntireHand(11, 12, 0) == null, "K cannot connect to A");
            Check(EntireHand(10, 24, 38) == null && EntireHand(9, 23, 37) == null, "Different ranks cannot form a set");
            Check(EntireHand(11, 12, 13) == null && EntireHand(49, 50, 51)?.Total == 92, "J-Q-K run and suit boundaries");
        }

        private static void ValidateTable(string name, string scene)
        {
            string path = "Assets/Prefabs/Tables/" + name + ".prefab";
            Check(AssetDatabase.GetDependencies(scene).Contains(path), scene + " lacks " + name);
            var table = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<Tabletop>();
            Check(table && table.furniture && table.props, name + " missing model anchors");
            if (name == "Scratcher" || name == "MoonlitSill")
                Check(table.skylight && table.skylight.name == "Skylight", name + " missing sky shadows");
            if (name == "Blanket" || name == "MoonlitSill")
                Check(table.reachingPaw && table.reachingPaw.name == "ReachingPaw", name + " missing guest paw");
            var materials = table.furniture.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Tables/" + name + ".png");
            Check(texture && materials.Any(m => m && m.HasProperty("_TableMap") && m.GetTexture("_TableMap") == texture),
                name + " missing surface texture");
            var tap = table.tap;
            var finish = name == "Desk" ? TableTap.Surface.Walnut : name == "Scratcher" ?
                TableTap.Surface.Cardboard : name == "Blanket" ? TableTap.Surface.Knit : TableTap.Surface.Sill;
            Check(tap != null && tap.material == finish && tap.light && tap.firm &&
                tap.light.name == "Tap" + finish + "A" && tap.firm.name == "Tap" + finish + "B" &&
                tap.volume > 0 && tap.duration > 0, name + " missing surface audio");
            Check(tap.effect && !tap.effect.enabled && tap.effect.sharedMaterial &&
                tap.effect.sharedMaterial.shader.name == "CatCard/Table tap" &&
                tap.effect.sharedMaterial.mainTexture == AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Tables/Tap.png") &&
                tap.effect.GetComponent<MeshFilter>().sharedMesh.vertexCount == TableTap.Capacity * 15 * 4,
                name + " missing impact mesh or atlas");
            var accents = table.props.GetComponentsInChildren<TableAccent>(true);
            Check(accents.Length > 0 && accents.All(a => a.joints.All(j => j)), name + " missing prop or joint");
            var threaded = new[] { TableAccent.Kind.Bell, TableAccent.Kind.Leaf, TableAccent.Kind.Mouse,
                TableAccent.Kind.Yarn, TableAccent.Kind.Feather, TableAccent.Kind.Lantern };
            Check(accents.Where(a => threaded.Contains(a.kind)).All(a => a.pathRoot &&
                a.path.Length > 1 && a.pathRadius > 0), name + " missing touch path");
            var air = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Tables/Air.mat");
            var atlasMap = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Tables/Air.png");
            var renderers = table.props.GetComponentsInChildren<Renderer>(true);
            var planes = renderers.Where(r => r.sharedMaterial == air).ToArray();
            Check(air && atlasMap && air.mainTexture == atlasMap && planes.Length > 0 &&
                planes.All(r => r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off && !r.receiveShadows),
                name + " missing air atlas or shadowless meshes");
            if (name == "Desk")
            {
                var foam = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Tables/Latte.png");
                Check(accents.Any(a => a.kind == TableAccent.Kind.Book), "Interactive notebook");
                Check(foam && accents.Any(a => a.kind == TableAccent.Kind.Cup &&
                    a.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)
                        .Any(m => m && m.IsKeywordEnabled("_PRINTED") && m.GetTexture("_Print") == foam)),
                    "Check the illustrated coffee surface and cup pivot");
            }
            if (name == "Blanket")
                Check(table.lighting == Tabletop.LightSetting.Lamplight &&
                    accents.Count(a => a.kind == TableAccent.Kind.Needle) == 2 &&
                    accents.Any(a => a.kind == TableAccent.Kind.Button), "Knitting table light, button and needles");
            if (name == "Scratcher")
            {
                Check(accents.Any(a => a.kind == TableAccent.Kind.Feather), "Feather pivot");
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
            {
                Check(renderers.OfType<SkinnedMeshRenderer>().Any(s => s.bones.Length == 7)
                    && accents.Any(a => a.kind == TableAccent.Kind.Tail && a.joints.Length == 7), "Tail rig");
                Check(accents.Count(a => a.kind == TableAccent.Kind.Lantern) == 2, "Hanging lights");
            }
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
