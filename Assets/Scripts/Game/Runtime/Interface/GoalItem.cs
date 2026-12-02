using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Interface.Runtime
{
    public class GoalItem : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text count;
        [SerializeField] private InterfaceTheme theme;

        public void Show(Sprite sprite, int remaining)
        {
            icon.sprite = sprite;
            count.text = remaining.ToString();
            count.color = remaining == 0 ? theme.Easy : theme.Text;
        }
    }
}
