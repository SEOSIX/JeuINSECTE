using System;
using UnityEngine;
using UnityEngine.UI;

namespace Moduls
{
    public class EncyclopediaCell : MonoBehaviour
    {
        [Header("RefsUI")]
        [SerializeField] private Image icon;
        [SerializeField] private Button button;

        private InsectData currentInsect;

        public event Action<InsectData> OnCellClicked;

        private void Awake()
        {
            if (button == null)
                button = GetComponent<Button>();

            if (button != null)
                button.onClick.AddListener(HandleClick);
        }

        void Update()
        {
            if (!currentInsect.isUnlocked)
            {
                Color lockColor = Color.black;
                icon.color = lockColor;
            }
            else
            {
                Color lockColor = Color.white;
                icon.color = lockColor;
            }
        }
        public void SetupInsectEncyclopedia(InsectData bug)
        {
            currentInsect = bug;

            if (icon != null)
                icon.sprite = bug.insectIcon;
        }

        private void HandleClick()
        {
            if (currentInsect != null)
                OnCellClicked?.Invoke(currentInsect);
        }
    }
}