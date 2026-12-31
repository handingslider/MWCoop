using MWCoop.Net;
using UnityEngine;

namespace MWCoop
{
    public static partial class Menu
    {
        static int vanRevision = -1;
        static int paint, lettering;
        static string inscription = "";
        const string SignField = "mwcoop-van";

        static void VanRows()
        {
            if (vanRevision != VanPaint.Revision)
            {
                vanRevision = VanPaint.Revision;
                paint = VanPaint.Paint;
                lettering = VanPaint.Ink;
                inscription = VanPaint.Text;
            }
            bool edit = Session.IsHost;
            Header(Cuffs.T("Body colour", "Carrosserie", "Цвет кузова"));
            VanSwatches(ref paint, edit);
            Header(Cuffs.T("Lettering on both sides", "Inscription sur les deux côtés", "Надпись на обоих бортах"));
            var input = new Rect(0, cy - scroll, cw, Style.Px(40));
            cy += Style.Px(48);
            Style.FieldBack(input, fieldFocused);
            if (edit)
            {
                GUI.SetNextControlName(SignField);
                inscription = GUI.TextField(input, inscription, VanPaint.Limit, Style.Field(16));
                fieldFocused = GUI.GetNameOfFocusedControl() == SignField;
            }
            else Style.Text(input, inscription, 16, TextAnchor.MiddleCenter, Kit.Ink);
            VanSwatches(ref lettering, edit);
            var sample = new Rect(0, cy - scroll, cw, Style.Px(72));
            Style.Round(sample, Style.Px(8), VanPaint.Colors[paint]);
            string text = VanPaint.Clean(inscription);
            int size = 26;
            while (size > 11 && Style.Width(text, size) > sample.width - Style.Px(16)) size--;
            Style.Text(sample, text, size, TextAnchor.MiddleCenter, VanPaint.Colors[lettering]);
            cy += Style.Px(84);
            if (!edit) return;
            string hintText = Cuffs.T("Shared with everyone in this session", "Visible par tous pendant cette partie", "Видно всем в этой сессии");
            bool contrast = text.Length == 0 || paint != lettering;
            string sub = contrast ? VanPaint.Model : Cuffs.T("Pick two different colours", "Choisissez deux couleurs différentes", "Выберите два разных цвета");
            if (ActionRow("voiture", Cuffs.T("Apply", "Appliquer", "Применить"), sub, hintText,
                contrast)) VanPaint.Commit(paint, lettering, text);
            if (ActionRow("synchro", Cuffs.T("Restore original", "Peinture d’origine", "Вернуть заводской вид"),
                VanPaint.Model, hintText, true)) VanPaint.Commit(-1, 0, "");
            if (Event.current.type == EventType.MouseDown && !input.Contains(Event.current.mousePosition))
                GUIUtility.keyboardControl = 0;
        }

        static void VanSwatches(ref int choice, bool enabled)
        {
            float slot = cw / VanPaint.Colors.Length;
            for (int i = 0; i < VanPaint.Colors.Length; i++)
            {
                var r = new Rect(i * slot + 2, cy - scroll + 2, slot - 4, Style.Px(32));
                if (choice == i) Style.Round(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), Style.Px(7), Kit.Ice);
                Style.Round(r, Style.Px(6), VanPaint.Colors[i]);
                if (enabled && Event.current.type == EventType.MouseDown && Event.current.button == 0 && r.Contains(Event.current.mousePosition))
                {
                    choice = i;
                    GUIUtility.keyboardControl = 0;
                    Event.current.Use();
                }
            }
            cy += Style.Px(42);
        }
    }
}
