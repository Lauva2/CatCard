using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class ResultUI : UIBase, IPointerClickHandler
    {
        public Button again, menu, replay, replayBest;
        public TMP_Text title, stageName, score, target, againText;
        public TMP_Text bestHand, bestPoints, bestMultiplier, remaining;
        public CanvasGroup card;
        public Image stamp, crown, kitten;

        protected override void OnCreate()
        {
            replay.onClick.AddListener(() => Game.ReplayResult(false));
            replayBest.onClick.AddListener(() => Game.ReplayResult(true));
            again.onClick.AddListener(Game.Next);
            menu.onClick.AddListener(Game.ReturnToMenu);
        }

        protected override void OnOpen(object data)
        {
            var r = Game.Round;
            bool passed = r.Status == RoundStatus.Passed;
            bool finished = passed && r.Stage == RummyRound.Locations.Length - 1;
            bool scored = r.BestScore > 0;
            stageName.text = (r.Stage + 1).ToString("00") + "   " + RummyRound.Locations[r.Stage];
            title.text = !passed ? "未过关" : finished ? "全部通关" : "顺利过关";
            score.text = r.Score.ToString();
            target.text = r.Target.ToString();
            replay.interactable = Game.Progress.Replays.Latest != null;
            replayBest.gameObject.SetActive(scored && replay.interactable);
            Connect(menu, again, replay);
            Connect(replay, menu, again);
            Connect(again, replay, menu);
            Connect(replayBest, menu, again);
            bestHand.text = r.BestCombination;
            bestPoints.text = scored ? r.BestScore + " 分" : "暂无";
            bestMultiplier.text = scored ? "× " + r.BestMultiplier : "暂无";
            remaining.text = r.Hands + " 次";
            againText.text = !passed ? "重试本关" : finished ? "再来一局" : "下一关";
            StopAllCoroutines();
            kitten.enabled = !passed;
            crown.enabled = false;
            stamp.enabled = false;
            // The same buttons are reused each round. Block keyboard submit as well as clicks in flight.
            card.interactable = card.blocksRaycasts = false;
            StartCoroutine(Land(passed, finished));
        }

        private void Connect(Button button, Button left, Button right)
        {
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = left,
                selectOnRight = right,
                selectOnUp = button != replayBest && replayBest.isActiveAndEnabled ? replayBest : null,
                selectOnDown = button == replayBest ? replay : null
            };
        }

        private IEnumerator Land(bool passed, bool finished)
        {
            const float landing = .26f, imprint = .46f;
            var paper = card.transform;
            bool landed = false, stamped = false;
            double start = Time.unscaledTimeAsDouble;
            while (true)
            {
                float elapsed = (float)(Time.unscaledTimeAsDouble - start);
                float lift = Mathf.Clamp01(1 - elapsed / landing);
                float settle = Mathf.Clamp01((elapsed - landing) / .14f);
                float bounce = Mathf.Sin(Mathf.PI * settle) * (1 - settle);
                card.alpha = Mathf.SmoothStep(0, 1, elapsed / .1f);
                paper.localPosition = new Vector3(14 * lift * lift, 54 * lift * (2 - lift) + 6 * bounce, 0);
                paper.localScale = Vector3.one * (1 + .045f * lift);
                paper.localRotation = Quaternion.Euler(-6 * lift, 0, -3.5f * lift + .4f * bounce);
                if (!landed && elapsed >= landing)
                {
                    landed = true;
                    Game.Sound.Settle(Game.Table.Surface, 0, false);
                    card.interactable = card.blocksRaycasts = true;
                    again.Select();
                }

                if (passed)
                {
                    // One press leaves the mark on the paper. Only the final table earns a crown.
                    float press = Mathf.Clamp01((imprint - elapsed) / .11f);
                    float release = Mathf.Clamp01((elapsed - imprint) / .13f);
                    stamp.enabled = press < 1;
                    stamp.color = new Color(1, 1, 1, 1 - press);
                    stamp.rectTransform.localScale = Vector3.one *
                        (1 + .45f * press - .045f * Mathf.Sin(Mathf.PI * release));
                    if (!stamped && elapsed >= imprint)
                    {
                        stamped = true;
                        crown.enabled = finished;
                        Game.Sound.TapKey();
                    }
                    if (release >= 1) yield break;
                }
                else if (settle >= 1) yield break;
                yield return null;
            }
        }

        // Clicking the paper clears Unity's selection. Keep keyboard navigation in this popup.
        public void OnPointerClick(PointerEventData eventData)
        {
            if (card.blocksRaycasts) again.Select();
        }
    }
}
