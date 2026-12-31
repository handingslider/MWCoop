using MWCoop.Net;
using UnityEngine;

namespace MWCoop
{
    static class Cuffs
    {
        const int Duration = 30;
        static float Now { get { return Time.realtimeSinceStartup; } }
        public static bool Active(PlayerInfo p) { return p != null && p.CuffedBy >= 0 && p.CuffedUntil > Now; }
        public static bool Local { get { return Session.Active && Active(Session.Me); } }
        public static string T(string en, string fr, string ru) { return Lang.Fr ? fr : Lang.Ru ? ru : en; }
        public static string RemoveLabel { get { return T("Remove handcuffs", "Retirer les menottes", "Снять наручники"); } }

        static bool OnFoot(PlayerInfo p)
        {
            return p.Level == 1 && (p.Local ? PlayerSync.InGame : p.StateTime > 0 && Now - p.StateTime < 3f)
                && (p.State.Flags & (PlayerSync.F_Dead | PlayerSync.F_Seated | PlayerSync.F_Sleep)) == 0;
        }

        public static bool Nearby(PlayerInfo a, PlayerInfo b)
        {
            // La comparaison positive écarte aussi les coordonnées NaN et infinies.
            return a != b && OnFoot(a) && OnFoot(b) && (a.State.Feet - b.State.Feet).sqrMagnitude <= 4f;
        }

        public static void Request(PlayerInfo target, bool lockHands)
        {
            if (!Session.Active || Replay.Depth != 0) return;
            if (Session.IsHost) Apply(Session.Me, target, lockHands);
            else Session.SendToHost(new NetWriter(Msg.Cuffs).U8(0).U8(target.Id).Bool(lockHands), true);
        }

        static void Apply(PlayerInfo actor, PlayerInfo target, bool lockHands)
        {
            if (!Session.IsHost || Replay.Depth != 0 || actor == target && lockHands) return;
            if (actor != target)
            {
                if (Now < actor.NextCuffRequest || Active(actor) || !Nearby(actor, target)) return;
                actor.NextCuffRequest = Now + 0.75f;
            }
            if (lockHands)
            {
                if (Active(target) || Now < target.CuffCooldown) return;
                Set(target, actor.Id, Duration);
            }
            else
            {
                if (target.CuffedBy < 0) return;
                Set(target, -1, 0);
            }
            Session.Broadcast(State(target), true);
        }

        static void Set(PlayerInfo p, int owner, int seconds)
        {
            bool changed = p.CuffedBy != owner;
            p.CuffedBy = owner;
            p.CuffedUntil = Now + seconds;
            if (owner < 0) p.CuffCooldown = Now + 10f;
            if (!p.Local || !changed) return;
            Hud.Toast(owner < 0 ? T("Handcuffs removed", "Menottes retirées", "Наручники сняты") :
                T("Handcuffed for 30 s. Release via ", "Menotté 30 s. Pour se libérer, ", "Наручники на 30 с. Снять через ") + Keys.Label(Keys.Roleplay));
        }

        static NetWriter State(PlayerInfo p)
        {
            int seconds = Mathf.Clamp(Mathf.CeilToInt(p.CuffedUntil - Now), 0, Duration);
            return new NetWriter(Msg.Cuffs).U8(1).U8(p.Id).U8(seconds).U8(p.CuffedBy < 0 ? 0 : p.CuffedBy);
        }

        public static void Snapshot(Peer peer)
        {
            foreach (PlayerInfo p in Session.Players.Values)
                if (Active(p)) Session.T.SendReliable(peer, State(p).ToArray());
        }

        public static void Receive(Peer from, NetReader r)
        {
            int kind = r.U8(), id = r.U8();
            PlayerInfo p, actor;
            if (!Session.Players.TryGetValue(id, out p)) return;
            if (Session.IsHost)
            {
                if (kind != 0 || !Session.Players.TryGetValue(from.Id, out actor)) return;
                int value = r.U8();
                if (value <= 1) Apply(actor, p, value == 1);
            }
            else if (kind == 1)
            {
                int seconds = r.U8(), owner = r.U8();
                if (seconds > Duration || seconds != 0 && (owner == id || !Session.Players.ContainsKey(owner))) return;
                Set(p, seconds == 0 ? -1 : owner, seconds);
            }
        }

        public static void Tick()
        {
            if (!Session.Active) return;
            foreach (PlayerInfo p in Session.Players.Values)
            {
                if (p.CuffedBy < 0) continue;
                PlayerInfo owner;
                if (!Active(p) || !Session.Players.TryGetValue(p.CuffedBy, out owner) ||
                    Session.IsHost && (!OnFoot(p) || owner.Level != 1))
                {
                    Set(p, -1, 0);
                    if (Session.IsHost) Session.Broadcast(State(p), true);
                }
            }
        }

        public static void Reset()
        {
            foreach (PlayerInfo p in Session.Players.Values)
            {
                if (p.CuffedBy < 0) continue;
                p.CuffedBy = -1;
                p.CuffedUntil = 0;
                if (Session.IsHost && Session.Active) Session.Broadcast(State(p), true);
            }
        }
    }
}
