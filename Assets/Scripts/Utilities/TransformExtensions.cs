using UnityEngine;

namespace NutriPick.Utilities
{
    public static class TransformExtensions
    {
        public static Transform FindDeepChild(this Transform parent, string name)
        {
            if (parent == null || string.IsNullOrEmpty(name))
                return null;

            foreach (var child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                    return child;
            }

            return null;
        }
    }
}
