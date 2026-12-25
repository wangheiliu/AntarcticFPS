using UnityEngine;
using UnityEngine.UIElements;

namespace Game.GUI.CoreFeatures
{
    public static class UIUtils
    {
        public static void ChangeBorderColors(VisualElement element, Color color)
        {
            element.style.borderLeftColor = color;
            element.style.borderBottomColor = color;
            element.style.borderTopColor = color;
            element.style.borderRightColor = color;
        }
    }
}

