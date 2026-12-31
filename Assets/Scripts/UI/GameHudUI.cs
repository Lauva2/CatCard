using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class GameHudUI : UIBase
    {
        public TMP_Text stageName, score, target, pile, feedback;
        public TMP_Text context, combination, baseScore, multiplier;
        public Button pause;
        public RectTransform pointTag;
        public TMP_Text addedPoints, gain;
        public Transform scorePage, basePage, multiplierPage;
        private const float BonusTime = .245f;
        private double nextBeat;
        private ScoreTier tier;
        private TableItem counter;
        private Vector2 baseHome, factorHome;
        private Color gainInk;
        private CanvasGroup pointOpacity;
        private static readonly Color32 PaperGold = new Color32(255, 218, 132, 255);
        private static readonly Color32 BaseInk = new Color32(160, 226, 255, 255);
        private static readonly Color32 FactorInk = new Color32(255, 173, 140, 255);
        private bool proposing, counting, noMove;
        private ScoredPlay shown;
        private float rewardTime;

        protected override void OnCreate()
        {
            pause.onClick.AddListener(Game.Pause);
            // The hand-lettered number font has no infinity sign.
            if (Game.Practice != null) target.font = stageName.font;
            pointOpacity = pointTag.GetComponent<CanvasGroup>();
            counter = score.GetComponentInParent<TableItem>(true);
            baseHome = baseScore.rectTransform.anchoredPosition;
            factorHome = multiplier.rectTransform.anchoredPosition;
            gainInk = gain.color;
        }

        public void Refresh()
        {
            var r = Game.Round;
            if (r == null) return;
            stageName.text = "0" + (r.Stage + 1) + "   " + RummyRound.Locations[r.Stage];
            stageName.transform.parent.gameObject.SetActive(!r.IsPractice);
            pause.gameObject.SetActive(Game.Replay == null);
            target.text = r.IsPractice ? "∞" : r.Target.ToString();
            pile.text = r.Pile.Count.ToString();
            if (counting) return;
            // A restored game can start with a nonzero total. Only the landing
            // animation needs to keep the old number until the count-up starts.
            if (!Game.Table.PlayingCards) score.text = r.Score.ToString();
            noMove = false;
            ShowCombination();
        }

        private void ShowCombination()
        {
            var r = Game.Round;
            proposing = Game.Table.Proposing;
            shown = proposing ? Game.Table.Preview : r.LastPlay;
            bool run = false, set = false;
            if (shown == null && !proposing)
            {
                foreach (var group in r.Table)
                {
                    if (RummyRules.IsRun(group)) run = true;
                    else set = true;
                }
            }
            bool landing = Game.Table.PlayingCards;
            context.text = proposing ? "出牌预览" : landing ? "本次出牌" : shown != null ? "上次出牌" : "场上组合";
            if (shown != null && shown.Moved) context.text += " · 重组";
            combination.text = shown?.Combination ?? (run && set ? "顺子 + 同点组" :
                run ? "顺子" : set ? "同点组" : "未成组");
            baseScore.text = landing ? "0" : (shown?.BaseScore ?? 0).ToString();
            multiplier.text = landing ? "1" : (shown?.Multiplier ?? 1).ToString();
            Message("");
        }

        private void Message(string text)
        {
            combination.enabled = true;
            gain.text = "";
            context.enabled = text.Length == 0;
            feedback.text = text;
            feedback.color = PaperGold;
            rewardTime = 0;
        }

        // The solver commits once. Replay that exact layout from top left to
        // bottom right, paying only the cards that have just left the hand.
        internal IEnumerator CountPlay()
        {
            var play = Game.Round.LastPlay;
            var table = Game.Table;
            int points = 0, beat = 0, factor = 1;
            int remaining = RummyRules.Count(play.Mask);
            tier = play.Multiplier >= 6 ? ScoreTier.Chord : play.Multiplier >= 4 ? ScoreTier.Gold :
                play.Multiplier >= 2 ? ScoreTier.Warm : ScoreTier.Paper;
            counting = true;
            nextBeat = Time.unscaledTimeAsDouble;
            Message("计分中");
            baseScore.text = "0";
            multiplier.text = "1";
            foreach (var group in play.Groups)
            {
                foreach (int id in group)
                {
                    if (!table.WasPlayed(id)) continue;
                    int value = RummyRules.PipValue(id);
                    points += value;
                    float duration = Mathf.Max(.145f, .217f - .012f * beat);
                    yield return Tick(baseScore, points, beat++, duration, ScoreCue.Card, id, --remaining == 0);
                }
            }
            if (play.Run)
            {
                points += RummyRules.TypeBonus;
                Message("顺子 +" + RummyRules.TypeBonus);
                yield return Tick(baseScore, points, beat++, .27f, ScoreCue.Run);
            }
            if (play.Set)
            {
                points += RummyRules.TypeBonus;
                Message("同点组 +" + RummyRules.TypeBonus);
                yield return Tick(baseScore, points, beat++, .27f, ScoreCue.Set);
            }
            int built = play.Multiplier - 1 - (play.Moved ? 1 : 0) - (play.Dual ? 1 : 0);
            if (built > 0)
            {
                factor += built;
                Message((play.Formed > 1 ? "多组 +" : "成组 +") + built + " 倍");
                yield return Tick(multiplier, factor, beat++, BonusTime, ScoreCue.Formation);
            }
            if (play.Dual)
            {
                Message("双牌型 +1 倍");
                yield return Tick(multiplier, ++factor, beat++, BonusTime, ScoreCue.Dual);
            }
            if (play.Moved)
            {
                Message("重组 +1 倍");
                yield return Tick(multiplier, ++factor, beat, BonusTime, ScoreCue.Regroup, play.MovedCard);
            }

            Debug.Assert(remaining == 0 && points == play.BaseScore && factor == play.Multiplier);
            yield return Gather();
        }

        // Close the two hinged leaves towards the brass ×. Its cross and the
        // hinge rings stay mounted, while the text follows the free ends.
        private void Fold(float amount)
        {
            float size = 1 + .2f * amount;
            // Both leaves lean right in perspective because the pair sits off-centre.
            basePage.localRotation = Quaternion.Euler(-11 * amount, 0, -3.5f * amount);
            multiplierPage.localRotation = Quaternion.Euler(-11 * amount, 0, 5.3f * amount);
            basePage.localScale = multiplierPage.localScale = Vector3.one * (1 + .025f * amount);
            baseScore.rectTransform.localScale = multiplier.rectTransform.localScale = Vector3.one * size;
            baseScore.rectTransform.anchoredPosition = baseHome + new Vector2(4.1f, 2.2f) * amount;
            multiplier.rectTransform.anchoredPosition = factorHome + new Vector2(-4.1f, 2.2f) * amount;
        }

        private IEnumerator Gather()
        {
            double start = Time.unscaledTimeAsDouble;
            float seconds = (.108f + .015f * (int)tier) / Game.PlaybackSpeed;
            if (tier != ScoreTier.Paper)
                Game.Table.CountGroups(new ScoreBeat(ScoreCue.Award, start, seconds + ScoreBeat.AwardTail / Game.PlaybackSpeed, tier: tier));

            var title = combination.rectTransform;
            var home = title.anchoredPosition;
            float endSize = context.fontSize / combination.fontSize;
            while (Time.unscaledTimeAsDouble < start + seconds)
            {
                float t = (float)((Time.unscaledTimeAsDouble - start) / seconds);
                float u = Mathf.SmoothStep(0, 1, t);
                Fold(u);
                feedback.alpha = 1 - Mathf.Clamp01(2.6f * t);
                title.anchoredPosition = Vector2.Lerp(home, context.rectTransform.anchoredPosition, u);
                title.localScale = Vector3.one * Mathf.Lerp(1, endSize, u);
                yield return null;
            }
            Fold(1);
            title.localScale = Vector3.one;
            title.anchoredPosition = home;
            feedback.alpha = 1;
        }

        internal IEnumerator BankScore()
        {
            var r = Game.Round;
            var play = r.LastPlay;
            Message("");
            context.text = combination.text;
            combination.enabled = false;
            gain.text = "+" + play.Total;
            Game.Sound.Score(tier);

            const float rollTime = .34f;
            int previous = r.Score - play.Total;
            float pop = .15f + .038f * (int)tier;
            float elapsed = 0;
            while (true)
            {
                float t = Mathf.Clamp01(elapsed / rollTime);
                float u = 1 - t;
                int current = r.Score - Mathf.RoundToInt(play.Total * u * u * u);
                if (previous < r.Target && current >= r.Target) counter.ReachGoal();
                if (current != previous) score.text = current.ToString();
                previous = current;
                TurnPage(scorePage, score, t);

                // One crisp impact, then a small, damped return to the rest pose.
                float release = Mathf.SmoothStep(0, 1, elapsed / .135f);
                Fold(1 - release);
                float p = Mathf.Clamp01(elapsed / .285f);
                float burst = Mathf.Sin(p * Mathf.PI * 2) * (1 - p) * (1 - p);
                float size = 1 - .26f * (1 - Mathf.SmoothStep(0, 1, elapsed / .065f)) + pop * 1.5f * burst;
                gain.rectTransform.localScale = Vector3.one * size;
                gain.color = Color.Lerp(new Color(1, .97f, .73f), gainInk, release);
                if (t >= 1) break;
                yield return null;
                elapsed += Time.unscaledDeltaTime * Game.PlaybackSpeed;
            }
            yield return new WaitForSecondsRealtime(.20f / Game.PlaybackSpeed);
            counting = false;
            rewardTime = .65f;
        }

        // One beat owns the tag, the turn of the page and the note. No
        // free-running popups can outlive their card or overlap the next one.
        private IEnumerator Tick(TMP_Text label, int value, int beat, float duration, ScoreCue cue, int card = -1, bool last = false)
        {
            // Carry frame rounding into the next beat. A slow frame must
            // never erase the following card or shorten it beyond recognition.
            double start = Time.unscaledTimeAsDouble;
            duration /= Game.PlaybackSpeed;
            duration -= Mathf.Clamp((float)(start - nextBeat), 0, duration * .18f);
            float hold = last ? (beat > 0 ? .067f : .033f) / Game.PlaybackSpeed : 0;
            var clock = new ScoreBeat(cue, start, duration, hold);
            nextBeat = clock.End;
            bool factor = label == multiplier;
            var leaf = factor ? multiplierPage : basePage;
            label.text = value.ToString();
            Vector2 anchor = default;
            float size = 1;
            Vector3 orientation = Vector3.one;
            if (card >= 0)
            {
                anchor = Game.Table.CountCard(card, clock, out size, out bool below);
                // Flip the paper pointer for the bottom row and keep the type upright.
                if (below) orientation.y = -1;
                addedPoints.rectTransform.localScale = orientation;
                addedPoints.text = factor ? "+1 倍" : "+" + RummyRules.PipValue(card);
                addedPoints.fontSize = factor ? 21 : 27;
                pointTag.gameObject.SetActive(true);
            }
            else Game.Table.CountGroups(clock);
            if (factor || card < 0) feedback.color = factor ? FactorInk : BaseInk;
            Game.Sound.Point(beat, anchor.x, factor || card < 0, last);
            bool contactPending = card >= 0;
            while (Time.unscaledTimeAsDouble < nextBeat)
            {
                float t = clock.Progress(Time.unscaledTimeAsDouble);
                if (contactPending && t >= ScoreBeat.Touchdown)
                {
                    Game.Sound.Settle(Game.Table.Surface, anchor.x, last || factor);
                    contactPending = false;
                }
                if (card >= 0)
                {
                    float rise = Mathf.SmoothStep(0, 1, t / .36f);
                    float release = Mathf.SmoothStep(0, 1, (t - .76f) / .24f);
                    pointOpacity.alpha = 1 - release;
                    pointTag.anchoredPosition = anchor + Vector2.up * ((-7 + 8 * rise + 5 * release) * size * orientation.y);
                    float pulse = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .58f));
                    pointTag.localScale = orientation * (size * (1 + .095f * pulse - .13f * release));
                }
                TurnPage(leaf, label, t);
                yield return null;
            }
            // A frame may cross the entire touch-down interval.
            if (contactPending) Game.Sound.Settle(Game.Table.Surface, anchor.x, last || factor);
            TurnPage(leaf, label, 1);
            if (card >= 0) pointTag.gameObject.SetActive(false);
        }

        // Each sheet has its own hinge between the brass rings. Keep the TMP
        // value facing the player as the front edge catches the room light.
        private static void TurnPage(Transform leaf, TMP_Text label, float t)
        {
            float pulse = Mathf.Sin(Mathf.PI * t);
            leaf.localRotation = Quaternion.AngleAxis(-13 * pulse, Vector3.right);
            label.rectTransform.localScale = Vector3.one * (1 + .14f * pulse);
        }

        private void Update()
        {
            if (!Game || Game.Round == null) return;
            pause.interactable = Game.Ready;
            if (Game.IsBlocked || counting) return;
            // A drag can change the proposed layout without changing the real hand.
            if (proposing != Game.Table.Proposing || (proposing && shown != Game.Table.Preview))
                ShowCombination();
            if (rewardTime > 0)
            {
                rewardTime = Mathf.Max(0, rewardTime - Time.unscaledDeltaTime * Game.PlaybackSpeed);
                gain.alpha = Mathf.Clamp01(rewardTime / .16f);
                if (rewardTime == 0) ShowCombination();
            }
            var r = Game.Round;
            if (!noMove && rewardTime == 0 && !r.HasMoves && r.Selected == 0 && Game.Ready)
            {
                Message(r.IsPractice ? (r.Pile.Count > 0 && r.Hand.Count > 0 ? "请换牌" : "本次练习结束") :
                    r.CanRedraw ? "重抽消耗 1 次出牌" : "请换牌");
                noMove = true;
            }
        }
    }
}
