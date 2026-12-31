using UnityEngine;
using Act = MWCoop.Roleplay.Action;

namespace MWCoop
{
    public partial class Avatar
    {
        // Accessoires purement visuels, enfants de l'avatar. Aucun objet du monde à répliquer.
        GameObject[] props;
        GameObject visibleProp;
        bool propWanted;
        float roleWeight;
        Transform cuffLeft, cuffRight, chain;

        void HideProp()
        {
            if (cuffLeft != null && cuffLeft.gameObject.activeSelf) ShowCuffs(false);
            if (visibleProp != null) visibleProp.SetActive(false);
            visibleProp = null;
        }

        void ShowCuffs(bool show)
        {
            cuffLeft.gameObject.SetActive(show);
            cuffRight.gameObject.SetActive(show);
            chain.gameObject.SetActive(show);
        }

        Transform Bracelet(Transform hand)
        {
            Transform ring = new GameObject("RP bracelet").transform;
            ring.SetParent(hand, false);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f * Mathf.Deg2Rad;
                Part(ring, Color.gray, .048f * Mathf.Cos(a), .048f * Mathf.Sin(a), 0, .014f, .035f, .034f);
                ring.GetChild(i).localRotation = Quaternion.Euler(0, 0, i * 36f);
            }
            return ring;
        }

        void CuffPose()
        {
            Transform l = Bone("hand_left"), r = HandRight, a = Bone("arm_left"), b = Bone("arm_right");
            Transform chest = Bone("spine_upper"), root = Root.transform;
            if (l == null || r == null || a == null || b == null || chest == null) return;
            Vector3 center = chest.position + root.forward * .34f - root.up * .24f;
            ArmTo(false, center - root.right * .065f, 1f);
            ArmTo(true, center + root.right * .065f, 1f);
            if (cuffLeft == null)
            {
                cuffLeft = Bracelet(l);
                cuffRight = Bracelet(r);
                chain = new GameObject("RP chaine").transform;
                chain.SetParent(root, false);
                Part(chain, Color.gray, 0, 0, 0, .016f, .016f, 1f);
            }
            if (visibleProp != null) HideProp();
            if (!cuffLeft.gameObject.activeSelf) ShowCuffs(true);
            propWanted = true;
            cuffLeft.LookAt(a);
            cuffRight.LookAt(b);
            chain.position = (l.position + r.position) * .5f;
            chain.LookAt(r);
            chain.localScale = new Vector3(1, 1, Vector3.Distance(l.position, r.position));
        }

        void RolePose(Act action)
        {
            if (cuffLeft != null && cuffLeft.gameObject.activeSelf) ShowCuffs(false);
            if (action == Act.None) { roleWeight = 0; return; }
            Transform right = Bone("shoulder_right"), left = Bone("shoulder_left"), hand = HandRight;
            if (right == null || left == null || hand == null) return;
            Transform root = Root.transform;
            Vector3 x = root.right, y = root.up, z = root.forward;
            Vector3 target = right.position + z * 0.48f;
            roleWeight = Mathf.MoveTowards(roleWeight, 1f, Time.deltaTime * 6f);
            switch (action)
            {
                case Act.Wave:
                    target = right.position + y * 0.48f + z * 0.2f + x * (0.14f + 0.22f * Mathf.Sin(Time.time * 8f));
                    break;
                case Act.HandsUp:
                    target = right.position + y * 0.55f + x * 0.24f;
                    ArmTo(false, left.position + y * 0.55f - x * 0.24f, roleWeight);
                    break;
                case Act.Point: target += z * 0.22f; break;
                case Act.Radio: target = right.position + y * 0.04f + z * 0.22f - x * 0.09f; break;
                case Act.Kit: target -= y * 0.3f; break;
                case Act.Card: target += y * 0.07f; break;
            }
            ArmTo(true, target, roleWeight);
            if (action < Act.Card) return;
            int index = (int)action - (int)Act.Card;
            if (props == null) props = new GameObject[4];
            if (props[index] == null) props[index] = MakeProp(action);
            if (visibleProp != props[index])
            {
                HideProp();
                visibleProp = props[index];
                visibleProp.SetActive(true);
            }
            propWanted = true;
            visibleProp.transform.position = hand.position + z * 0.055f;
            visibleProp.transform.rotation = root.rotation;
        }

        static void Part(Transform parent, Color color, float x, float y, float z, float w, float h, float d)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.layer = parent.gameObject.layer;
            Collider collider = part.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            part.transform.SetParent(parent, false);
            part.transform.localScale = new Vector3(w, h, d);
            part.transform.localPosition = new Vector3(x, y, z);
            var block = new MaterialPropertyBlock();
            block.SetColor("_Color", color);
            part.GetComponent<Renderer>().SetPropertyBlock(block);
        }

        GameObject MakeProp(Act action)
        {
            var obj = new GameObject("RP " + action);
            Transform p = obj.transform;
            p.SetParent(Root.transform, false);
            Color red = new Color(0.85f, 0.06f, 0.04f), ink = new Color(0.08f, 0.1f, 0.14f);
            switch (action)
            {
                case Act.Card:
                    Part(p, Color.white, 0, .055f, 0, .15f, .095f, .006f);
                    Part(p, Color.blue, 0, .09f, .004f, .15f, .02f, .003f);
                    Part(p, ink, .04f, .043f, .004f, .04f, .05f, .003f);
                    for (int i = 0; i < 3; i++) Part(p, ink, -.025f, .06f - i * .014f, .004f, .07f, .005f, .003f);
                    break;
                case Act.Radio:
                    Part(p, ink, 0, .04f, 0, .07f, .16f, .045f);
                    Part(p, ink, .024f, .19f, 0, .01f, .15f, .01f);
                    Part(p, Color.green, 0, .086f, .023f, .05f, .025f, .003f);
                    break;
                case Act.Kit:
                    Part(p, ink, 0, -.03f, 0, .11f, .08f, .025f);
                    Part(p, red, 0, -.15f, 0, .29f, .2f, .12f);
                    Part(p, Color.white, 0, -.15f, .061f, .13f, .04f, .004f);
                    Part(p, Color.white, 0, -.15f, .061f, .04f, .13f, .004f);
                    break;
                case Act.Sign:
                    Part(p, ink, 0, .08f, 0, .025f, .36f, .025f);
                    Part(p, red, 0, .31f, 0, .28f, .28f, .025f);
                    Part(p, Color.white, 0, .31f, .014f, .21f, .05f, .005f);
                    break;
            }
            return obj;
        }
    }
}
