using MWCoop.Net;
using UnityEngine;
using static MWCoop.Cuffs;

namespace MWCoop
{
    public static partial class Menu
    {
        static int actorSlot, viewSlot, stageStep = 1;
        static readonly float[] steps = { .01f, .1f, 1f };
        static int Adjust(string name, string value)
        {
            int d = Item(name, value, true, T("Left / Right", "Gauche / Droite", "Влево / вправо"), false);
            return d == -1 || d == 1 ? d : 0;
        }
        static void StageRows(bool view)
        {
            string help = Staging.Help(view);
            if ((!view && !Session.IsHost) || Local || Replay.Depth != 0 || PlayerSync.LocalCamera == null)
            { Para(help, Style.Dim); return; }
            Staging.Slot[] list = view ? Staging.Views : Staging.Actors;
            int i = view ? viewSlot : actorSlot;
            Staging.Slot a = list[i];
            int d = Adjust(Staging.Title(view), "#" + (i + 1) + (a == null ? T(" · Empty", " · Libre", " · Свободно") : ""));
            if (d != 0)
            {
                i = (i + d + list.Length) % list.Length;
                if (view) viewSlot = i; else actorSlot = i;
                a = list[i];
            }
            Transform eye = PlayerSync.LocalCamera;
            string place = view ? T("Save current view", "Enregistrer la vue", "Сохранить текущий вид") :
                T("Place in front of me", "Placer devant moi", "Поставить передо мной");
            if (ActionRow(view ? "apparence" : "joueurs", place, help, help, true))
            {
                if (a == null) list[i] = a = new Staging.Slot { Skin = Session.Me.Skin ?? "" };
                a.Pos = eye.position;
                a.Yaw = eye.eulerAngles.y;
                if (view) a.Pitch = Mathf.DeltaAngle(0, eye.eulerAngles.x);
                else
                {
                    a.Pos += Quaternion.Euler(0, a.Yaw, 0) * Vector3.forward * 2.5f;
                    a.Yaw = Mathf.Repeat(a.Yaw + 180, 360);
                    float drop = 1.7f, nearest = 11f;
                    foreach (RaycastHit hit in Physics.RaycastAll(a.Pos, Vector3.down, 10f))
                        if (hit.collider != null && !hit.collider.isTrigger && hit.distance < nearest)
                            nearest = drop = hit.distance;
                    a.Pos -= Vector3.up * drop;
                    Staging.Changed(i);
                }
            }
            if (a == null) return;
            if (!view)
            {
                string keys = Keys.Label(Keys.DroneForward) + Keys.Label(Keys.DroneLeft) + Keys.Label(Keys.DroneBack) + Keys.Label(Keys.DroneRight)
                    + T(" · Mouse · Exit: ", " · Souris · Quitter : ", " · Мышь · Выход: ") + Keys.Label(Keys.Drone);
                if (!Ajouts.Drone) keys = T("Enable drone camera in the launcher", "Activez la caméra drone dans le lanceur", "Включите камеру дрона в лаунчере");
                if (ActionRow("joueurs", T("Take control", "Prendre le contrôle", "Взять управление"), keys, keys, Ajouts.Drone))
                {
                    if (DroneCam.Control(i)) Hide();
                    else Hud.Toast(T("Move closer and leave the driver’s seat", "Approchez-vous et quittez le volant", "Подойдите ближе и выйдите из-за руля"));
                    return;
                }
            }
            if (view && ActionRow("apparence", T("Watch", "Regarder", "Смотреть"), help, help, Ajouts.Drone))
            {
                if (DroneCam.Watch(a.Pos, a.Yaw, a.Pitch)) Hide();
                else Hud.Toast(T("Move closer and leave the driver’s seat", "Approchez-vous et quittez le volant", "Подойдите ближе и выйдите из-за руля"));
                return;
            }
            Vector3 before = a.Pos;
            float angle = a.Yaw;
            string skin = a.Skin;
            int role = a.Role;
            if (!view)
            {
                d = Adjust(Roleplay.Title(1), Uniforms.RoleName(a.Role));
                if (d != 0) a.SelectRole((a.Role + Uniforms.ActorRoles + d) % Uniforms.ActorRoles);
            }
            stageStep = (stageStep + 3 + Adjust(T("Step", "Pas", "Шаг"), steps[stageStep] + " m")) % 3;
            float step = steps[stageStep], turn = stageStep == 0 ? 1 : stageStep == 1 ? 5 : 15;
            a.Pos.x += step * Adjust("X", a.Pos.x.ToString("F2"));
            a.Pos.y += step * Adjust(T("Y · Height", "Y · Hauteur", "Y · Высота"), a.Pos.y.ToString("F2"));
            a.Pos.z += step * Adjust("Z", a.Pos.z.ToString("F2"));
            a.Yaw = Mathf.Repeat(a.Yaw + turn * Adjust(T("Rotation", "Rotation", "Поворот"), a.Yaw.ToString("F0") + "°"), 360);
            if (view) a.Pitch = Mathf.Clamp(a.Pitch + turn * Adjust(T("Tilt", "Inclinaison", "Наклон"), a.Pitch.ToString("F0") + "°"), -90, 90);
            else
            {
                if (a.Role != 0 && ActionRow("apparence", T("Reset role outfit", "Rétablir la tenue du rôle", "Вернуть форму роли"),
                    Uniforms.RoleName(a.Role), help, true)) a.SelectRole(a.Role);
                LoadSkins();
                Looks.Look look = Looks.Parse(a.Skin);
                int uniform = Uniforms.Identify(a.Skin);
                if (skins != null && skins.Count > 0)
                {
                    int k = skins.IndexOf(look.Shirt);
                    d = Adjust(T("Shirt", "Haut", "Верх"), uniform >= 0 ? Uniforms.Name(uniform) : k < 0 ? look.Shirt : skinLabels[k]);
                    if (d != 0) { look.Shirt = skins[(Mathf.Max(0,k) + d + skins.Count) % skins.Count]; a.Skin = Looks.Compose(look); }
                }
                for (int f = 0; f < LookRows; f++)
                {
                    string v = Looks.Get(look, f);
                    int pants = f == 1 ? Uniforms.IdentifyPants(v) : -1;
                    d = Adjust(Looks.PartName(f), pants >= 0 ? Uniforms.Name(pants) : Looks.Label(f, v));
                    if (d == 0) continue;
                    var choices = Looks.Choices(f);
                    choices.Remove("perso");
                    Looks.Set(look, f, choices[(Mathf.Max(0, choices.IndexOf(v)) + d + choices.Count) % choices.Count]);
                    a.Skin = Looks.Compose(look);
                }
                if (before != a.Pos || angle != a.Yaw || role != a.Role || skin != a.Skin) Staging.Changed(i);
            }
            if (ActionRow("apparence", T("Delete", "Supprimer", "Удалить") + " #" + (i + 1), help, help, true))
            {
                a.Clear(); list[i] = null;
                if (!view) Staging.Changed(i);
            }
        }
    }
}
