using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class RulesUI : UIBase
    {
        public Button dismiss;
        protected override void OnCreate() => dismiss.onClick.AddListener(Hide);
    }
}
