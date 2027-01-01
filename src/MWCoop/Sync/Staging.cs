using MWCoop.Net;
using UnityEngine;
using static MWCoop.Cuffs;

namespace MWCoop
{
    // Figurants partagés sans IA ni FSM ; les cadrages restent privés.
    static class Staging
    {
        internal class Slot
        {
            public Vector3 Pos;
            public float Yaw, Pitch;
            public string Skin = "";
            public int Role;
            Looks.Look original;
            internal void SelectRole(int role)
            {
                if (Role == 0 && role != 0) original = Looks.Parse(Skin);
                Skin = Uniforms.Dress(Skin, role, original);
                Role = role;
                if (role == 0) original = null;
            }
            public Avatar Model;
            public string Applied;
            public Vector3 Offset;
            public float Retry, WalkUntil;
            public bool Walking;
            public void Clear()
            {
                if (Model != null) Model.Destroy();
                Model = null;
            }
        }
        internal static readonly Slot[] Actors = new Slot[12], Views = new Slot[12];
        static readonly int[] revisions = new int[12];
        static int dirty;
        static float nextMotion;
        // Les poses intermédiaires peuvent se perdre ; la dernière passe en fiable.
        internal static void Motion(int i)
        {
            if (Time.realtimeSinceStartup < nextMotion || Session.RemoteCount == 0 || Replay.Depth != 0) return;
            nextMotion = Time.realtimeSinceStartup + .08f;
            Session.Broadcast(Packet(i), false);
        }
        static float next;
        internal static string Title(bool view) { return view ? T("Cameras", "Caméras", "Камеры") : T("NPCs", "Figurants", "НПС"); }
        internal static string Help(bool view)
        {
            return view ? T("Local views · Exit: ", "Vues locales · Quitter : ", "Личные камеры · Выход: ") + Keys.Label(Keys.Drone)
                : T("Host only · Shared for this session", "Hôte uniquement · Pour cette partie", "Только хост · На время игры");
        }
        internal static void Reset()
        {
            for (int i = 0; i < Actors.Length; i++)
            {
                if (Actors[i] != null) Actors[i].Clear();
                Actors[i] = Views[i] = null;
            }
            System.Array.Clear(revisions, 0, revisions.Length);
            dirty = 0; next = nextMotion = 0;
        }
        internal static void Changed(int i) { dirty |= 1 << i; }
        static NetWriter Packet(int i)
        {
            Slot a = Actors[i];
            var w = new NetWriter(Msg.SceneActor).U8(i).I32(++revisions[i]).Bool(a != null);
            return a == null ? w : w.Vec(a.Pos).F32(a.Yaw).U8(a.Role).Str(a.Skin);
        }
        internal static void Snapshot(Peer p)
        {
            if (!Session.IsHost) return;
            for (int i = 0; i < Actors.Length; i++) Session.T.SendReliable(p, Packet(i).ToArray());
        }
        internal static void Receive(NetReader r)
        {
            int i = r.U8();
            if (Session.IsHost || i >= Actors.Length) return;
            int rev = r.I32();
            if (rev <= revisions[i]) return;
            Slot a = Actors[i];
            if (!r.Bool()) { revisions[i] = rev; if (a != null) a.Clear(); Actors[i] = null; return; }
            Vector3 pos = r.Vec(); float yaw = r.F32(); int role = r.U8(); string skin = r.Str();
            if (pos.sqrMagnitude > 1e10f || Mathf.Abs(yaw) > 360 || role >= Uniforms.ActorRoles || skin.Length > 512) return;
            revisions[i] = rev;
            if (a == null) Actors[i] = a = new Slot();
            else if (a.Pos != pos) a.WalkUntil = Time.realtimeSinceStartup + .18f;
            a.Pos = pos; a.Yaw = yaw; a.Role = role; a.Skin = skin;
        }
        internal static void Update()
        {
            if (!Session.Active || !PlayerSync.InGame) return;
            float now = Time.realtimeSinceStartup;
            bool built = false;
            for (int i = 0; i < Actors.Length; i++)
            {
                if (Session.IsHost && Replay.Depth == 0 && now >= next && (dirty & (1 << i)) != 0)
                {
                    Session.Broadcast(Packet(i), true);
                    dirty &= ~(1 << i); next = now + .2f;
                }
                Slot a = Actors[i];
                if (a == null) continue;
                if (a.Model == null || a.Model.Root == null || (a.Applied != a.Skin && !a.Model.MatchesBody(a.Skin)))
                {
                    if (built || now < a.Retry) continue;
                    built = true; a.Clear();
                    a.Model = Avatar.CreatePreview("MWCoop-NPC-" + i, 0, Avatar.BodyForSkin(a.Skin));
                    if (a.Model == null) { a.Retry = now + 2; continue; }
                    a.Applied = null;
                }
                Avatar m = a.Model;
                Transform t = m.Root.transform;
                if (a.Applied != a.Skin)
                {
                    m.PreviewSkin(a.Skin); a.Applied = a.Skin;
                    t.rotation = Quaternion.identity; t.position = a.Pos;
                    m.PoseStanding(0);
                    Bounds b = m.BodyBounds;
                    Vector3 off = new Vector3(b.center.x, b.min.y, b.center.z) - a.Pos;
                    a.Offset = off.sqrMagnitude < 9 ? off : Vector3.zero;
                }
                bool walking = now < a.WalkUntil;
                if (walking || a.Walking) m.PoseStanding(walking ? now : 0, walking);
                a.Walking = walking;
                t.rotation = Quaternion.Euler(0, a.Yaw, 0);
                t.position = a.Pos - t.rotation * a.Offset;
            }
        }
        internal static void Labels(Camera cam, float far)
        {
            foreach (Slot a in Actors)
            {
                if (a == null || a.Role == 0 || a.Model == null || a.Model.Root == null) continue;
                Vector3 p = cam.WorldToScreenPoint(a.Model.HeadPosition);
                if (p.z < .5f || p.z > far) continue;
                string label = Uniforms.RoleName(a.Role);
                float w = Style.Width(label, 15) + Style.Px(20), h = Style.Px(26);
                Rect r = new Rect(p.x - w / 2, Screen.height - p.y - h, w, h);
                Style.Round(r, h / 2, new Color(0,0,0,.7f));
                Style.Text(r, label, 15, TextAnchor.MiddleCenter, Style.White);
            }
        }
    }
}
