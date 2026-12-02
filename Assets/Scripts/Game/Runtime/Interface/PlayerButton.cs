using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Interface.Runtime
{
    public class PlayerButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text label;
        [SerializeField] private InterfaceTheme theme;

        public void Bind(string playerName, Action onClick)
        {
            label.text = playerName;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick());
        }

        public void SetSelected(bool selected)
        {
            background.sprite = selected ? theme.ButtonActive : theme.ButtonIdle;
            label.color = selected ? theme.ActiveText : theme.Text;
        }
    }
}
