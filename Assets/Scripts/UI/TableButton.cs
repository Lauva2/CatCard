using UnityEngine;
using UnityEngine.UI;

namespace CatCard.UI
{
    // Keep the hit area centred as a paper control lifts and settles under the pointer.
    public sealed class TableButton : Button
    {
        private float targetScale = 1f;

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            targetScale = state == SelectionState.Pressed ? .965f :
                          state == SelectionState.Highlighted ? 1.045f : 1f;
            if (instant) transform.localScale = Vector3.one * targetScale;
        }

        private void Update()
        {
            float current = transform.localScale.x;
            if (current == targetScale) return;
            transform.localScale = Vector3.one * Mathf.MoveTowards(current, targetScale, Time.unscaledDeltaTime);
        }
    }
}
