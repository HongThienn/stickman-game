using UnityEngine;

namespace StickmanRPG.Core
{
    /// <summary>
    /// 10 nguyên tố theo thiết kế + Không hệ (None).
    /// </summary>
    public enum ElementType
    {
        None = 0,
        Kim = 1,
        Moc = 2,
        Thuy = 3,
        Hoa = 4,
        Tho = 5,
        Phong = 6,
        Bang = 7,
        Quang = 8,
        Am = 9,
        Doc = 10
    }

    public enum StatusEffectType
    {
        None = 0,
        Burn = 1,
        Slow = 2,
        Poison = 3,
        Knockback = 4,
        Shield = 5,
        ArmorPierce = 6,
        Stun = 7,
        HealOverTime = 8,
        LifeSteal = 9
    }

    public static class ElementExtensions
    {
        public static string GetDisplayNameVi(this ElementType elem)
        {
            return elem switch
            {
                ElementType.None => "Trung Tính",
                ElementType.Kim => "Kim",
                ElementType.Moc => "Mộc",
                ElementType.Thuy => "Thủy",
                ElementType.Hoa => "Hỏa",
                ElementType.Tho => "Thổ",
                ElementType.Phong => "Phong",
                ElementType.Bang => "Băng",
                ElementType.Quang => "Quang",
                ElementType.Am => "Ám",
                ElementType.Doc => "Độc",
                _ => "Không rõ"
            };
        }

        public static Color GetElementColor(this ElementType elem)
        {
            return elem switch
            {
                ElementType.None => new Color(0.863f, 0.890f, 0.933f),  // #DCE3EE
                ElementType.Kim => new Color(0.949f, 0.788f, 0.298f),   // #F2C94C
                ElementType.Moc => new Color(0.235f, 0.839f, 0.443f),   // #3CD671
                ElementType.Thuy => new Color(0.176f, 0.659f, 1.000f),  // #2DA8FF
                ElementType.Hoa => new Color(1.000f, 0.357f, 0.180f),   // #FF5B2E
                ElementType.Tho => new Color(0.761f, 0.561f, 0.298f),   // #C28F4C
                ElementType.Phong => new Color(0.306f, 0.910f, 0.722f), // #4EE8B8
                ElementType.Bang => new Color(0.400f, 0.902f, 1.000f),  // #66E6FF
                ElementType.Quang => new Color(1.000f, 0.894f, 0.420f), // #FFE46B
                ElementType.Am => new Color(0.608f, 0.318f, 0.878f),    // #9B51E0
                ElementType.Doc => new Color(0.635f, 0.302f, 0.910f),   // #A24DE8
                _ => Color.white
            };
        }
    }
}
