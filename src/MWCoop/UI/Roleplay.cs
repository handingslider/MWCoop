using MWCoop.Net;
using UnityEngine;

namespace MWCoop
{
    // Six bits libres du U16 de Gestures : 3 pour le rôle et 3 pour les mains.
    // Le relais de l'hôte impose l'auteur, le rappel périodique couvre les arrivées tardives.
    static class Roleplay
    {
        public enum Action { None, Wave, HandsUp, Point, Card, Radio, Kit, Sign }
        // Octet facultatif après l'état historique de Gestures.
        public enum Posture { Standing, Kneeling, Lying }
        static Posture posture;
        static int role;
        static Action action;
        static float until;
        public static void Reset() { role = 0; action = Action.None; posture = Posture.Standing; }
        public static bool CanPose(PlayerState st)
        {
            return st.Speed >= 0f && st.Speed <= .3f &&
                (st.Flags & (PlayerSync.F_Dead | PlayerSync.F_Sleep | PlayerSync.F_Seated | PlayerSync.F_Crouch |
                             PlayerSync.F_Carry | PlayerSync.F_Drink | PlayerSync.F_Smoke)) == 0;
        }
        public static void CheckPosture(int gestures)
        {
            if (posture != Posture.Standing && (Session.Me == null || !CanPose(Session.Me.State) || Cuffs.Local ||
                (gestures & (Gestures.G_Down | Gestures.G_Held | Gestures.G_Push | Gestures.G_Piss)) != 0))
                posture = Posture.Standing;
        }
        public static int Bits
        {
            get
            {
                if (Time.realtimeSinceStartup >= until) action = Action.None;
                return (role << 10) | ((int)action << 13) | ((int)posture << 16);
            }
        }
        public static Action ActionOf(int bits) { return (Action)((bits >> 13) & 7); }
        public static Posture PostureOf(int bits) { return (Posture)(bits >> 16); }

        static readonly string[][] labels = {
            new[] { "Animations", "Roles", "Items", "Stop", "Wave", "Hands up", "Point ahead",
                "No role", "Mechanic", "Medic", "Police officer", "Taxi driver", "Journalist", "Shopkeeper", "Rally driver",
                "Put away", "ID card", "Walkie-talkie", "First aid kit", "Stop sign",
                "Gestures last 6 s · Move to leave a pose", "Shown next to your name for this session",
                "Handcuffs and props · Use on foot with empty hands", "Active", "Select" },
            new[] { "Animations", "Rôles", "Objets", "Arrêter", "Saluer", "Mains en l’air", "Montrer du doigt",
                "Sans rôle", "Mécanicien", "Médecin", "Policier", "Chauffeur de taxi", "Journaliste", "Commerçant", "Pilote de rallye",
                "Ranger", "Carte d’identité", "Talkie-walkie", "Trousse de secours", "Panneau STOP",
                "Gestes de 6 s · Marchez pour quitter une pose", "Affiché à côté du pseudo pour cette partie",
                "Menottes et accessoires · À pied, les mains libres", "Actif", "Choisir" },
            new[] { "Анимации", "Роли", "Предметы", "Остановить", "Помахать рукой", "Руки вверх", "Указать вперёд",
                "Без роли", "Механик", "Медик", "Полицейский", "Таксист", "Журналист", "Продавец", "Гонщик",
                "Убрать", "Удостоверение", "Рация", "Аптечка", "Знак «Стоп»",
                "Жесты длятся 6 с · Движение отменяет позу", "Роль видна рядом с именем до конца игры",
                "Наручники и реквизит · Пешком, со свободными руками", "Активно", "Выбрать" }
        };
        static string[] Text { get { return labels[Lang.Fr ? 1 : Lang.Ru ? 2 : 0]; } }
        public static string Title(int page) { return page == 3 ? Cuffs.T("Van", "Fourgon", "Фургон") : Text[page]; }
        public static string Help(int page) { return Text[20 + page]; }
        public static string Label(int page, int row)
        {
            if (page == 0 && row == 4) return Cuffs.T("Kneel", "Se mettre à genoux", "Встать на колени");
            if (page == 0 && row == 5) return Cuffs.T("Lie down", "S’allonger", "Лечь");
            return Text[(page == 0 ? 3 : page == 1 ? 7 : 15) + row];
        }
        public static string Status(bool active) { return Text[active ? 23 : 24]; }

        public static string RoleOf(PlayerInfo p)
        {
            Gestures.Remote g = Gestures.Of(p.Id);
            int id = p.Local ? role : g == null ? 0 : (g.Bits >> 10) & 7;
            return id == 0 ? null : Label(1, id);
        }

        public static string DisplayName(PlayerInfo p)
        {
            string title = RoleOf(p);
            if (title == null) return p.Name;
            Gestures.Remote g = Gestures.Of(p.Id);
            if (g == null) return p.Name;
            if (g.RoleName != title || g.BaseName != p.Name)
            {
                g.RoleName = title;
                g.BaseName = p.Name;
                g.Caption = p.Name + " · " + title;
            }
            return g.Caption;
        }

        public static int Current(int page)
        {
            if (page == 1) return role;
            if (page == 0 && posture != Posture.Standing) return 3 + (int)posture;
            int a = (int)ActionOf(Bits);
            return page == 0 ? (a <= 3 ? a : 0) : Mathf.Max(0, a - 3);
        }

        public static void Choose(int page, int row)
        {
            if (Replay.Depth != 0 || !Session.Active) return;
            if (page == 1) { role = row; return; }
            if (row == 0 && Current(page) == 0) return;
            posture = Posture.Standing;
            if (page == 0 && (row == 4 || row == 5))
            {
                action = Action.None;
                posture = (Posture)(row - 3);
                return;
            }
            action = row == 0 ? Action.None : (Action)(page == 0 ? row : row + 3);
            until = page == 0 ? Time.realtimeSinceStartup + 6f : float.PositiveInfinity;
        }
    }

    public static partial class Menu
    {
        static int previousTab;
        const int RolePages = 4;
        static bool VanTab { get { return tab == tabsFr.Length + 3; } }
        static bool RoleMenu { get { return tab >= tabsFr.Length; } }
        static string TabTitle { get { return RoleMenu ? Roleplay.Title(tab - tabsFr.Length) : tabs[tab]; } }
        static readonly string[] roleIcons = { "apparence", "joueurs", "voiture", "voiture" };

        static void RoleRail(Rect r)
        {
            float x = r.x + Style.Px(12), w = r.width - Style.Px(24);
            var title = new Rect(x, r.y + Style.Px(10), w, Style.Px(34));
            Style.Frame(title);
            Style.MenuLabel(title, "Roleplay", 22, Kit.Ink, TextAnchor.MiddleCenter);
            for (int i = 0; i < RolePages; i++)
            {
                var row = new Rect(x, title.yMax + Style.Px(34 + i * 54), w, Style.Px(46));
                bool active = tab == tabsFr.Length + i;
                if (Kit.Button(row, Roleplay.Title(i), active ? 1 : 0, active && sel < 0, true, roleIcons[i]))
                    SetTab(tabsFr.Length + i);
            }
        }

        static void RoleRows()
        {
            if (VanTab && !Cuffs.Local) { VanRows(); return; }
            int page = tab - tabsFr.Length, current = Roleplay.Current(page);
            if (Cuffs.Local)
            {
                string seconds = Mathf.CeilToInt(Session.Me.CuffedUntil - Time.realtimeSinceStartup) + " s";
                if (ActionRow("joueurs", Cuffs.RemoveLabel, seconds, Cuffs.RemoveLabel, true))
                {
                    Cuffs.Request(Session.Me, false);
                    return;
                }
                if (page != 1) return;
            }
            else if (page == 2) CuffRows();
            if (page == 1)
            {
                Header(Cuffs.T("Outfits", "Tenues", "Одежда"));
                UniformRows();
                Header(Roleplay.Title(1));
            }
            int count = page == 0 ? 6 : page == 1 ? 8 : 5;
            for (int i = 1; i <= count; i++)
            {
                int row = i % count;
                bool pose = page == 0 && row >= 4;
                string help = pose ? Cuffs.T("Stand still to start · Move or select Stop to get up",
                    "À l’arrêt · Marchez ou choisissez Arrêter pour vous relever",
                    "Остановитесь · Чтобы встать, начните движение или нажмите «Остановить»") : Roleplay.Help(page);
                if (ActionRow(roleIcons[page], Roleplay.Label(page, row), pose && row != current ? help : Roleplay.Status(row == current),
                    help, !pose || Roleplay.CanPose(Session.Me.State)))
                {
                    Roleplay.Choose(page, row);
                    if (page == 0 && row != 0) Hide();
                }
            }
        }

        static void CuffRows()
        {
            string title = Cuffs.T("Handcuffs", "Menottes", "Наручники");
            string help = Cuffs.T("On foot within 2 m · 30 s · F4 to release yourself",
                "À pied à moins de 2 m · 30 s · F4 pour se libérer",
                "Пешком в радиусе 2 м · 30 с · F4 для освобождения").Replace("F4", Keys.Label(Keys.Roleplay));
            bool found = false;
            foreach (PlayerInfo p in Session.Players.Values)
            {
                if (!Cuffs.Nearby(Session.Me, p)) continue;
                found = true;
                bool locked = Cuffs.Active(p);
                int wait = Mathf.CeilToInt(p.CuffCooldown - Time.realtimeSinceStartup);
                if (ActionRow("joueurs", (locked ? Cuffs.RemoveLabel : title) + " · " + p.Name,
                    wait > 0 ? wait + " s" : help, help, wait <= 0)) Cuffs.Request(p, !locked);
            }
            if (!found) ActionRow("joueurs", title, help, help, false);
        }

        static void UniformRows()
        {
            int worn = Uniforms.Current;
            string help = Cuffs.T("Shirt and trousers · F5 to see your outfit",
                "Haut et pantalon · F5 pour voir la tenue", "Куртка и брюки · F5 для просмотра").Replace("F5", Keys.Label(Keys.View));
            for (int i = 0; i < Uniforms.Count; i++)
            {
                string name;
                switch (i)
                {
                    case 0: name = Cuffs.T("ТЦК · Field", "ТЦК · Terrain", "ТЦК · Полевая"); break;
                    case 1: name = Cuffs.T("ТЦК · Winter", "ТЦК · Hiver", "ТЦК · Зимняя"); break;
                    case Uniforms.Offnik: name = Cuffs.T("Offnik · Tracksuit", "Offnik · Survêtement", "Офник · Спортивный костюм"); break;
                    case Uniforms.Rider17: name = Cuffs.T("Junior pit biker", "Pilote junior de pit bike", "Малый питбайкер") + " #17 · Stone Island"; break;
                    default: name = Cuffs.T("Junior pit biker", "Pilote junior de pit bike", "Малый питбайкер") + " #27 · Stone Island"; break;
                }
                if (ActionRow("apparence", name, Roleplay.Status(worn == i), help, true)) Uniforms.Wear(i);
            }
            if (worn >= 0 && ActionRow("apparence", Cuffs.T("Restore outfit", "Remettre la tenue", "Вернуть одежду"),
                help, help, true)) Uniforms.Wear(-1);
        }
    }
}
