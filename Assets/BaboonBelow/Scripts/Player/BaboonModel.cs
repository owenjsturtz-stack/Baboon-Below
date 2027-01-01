using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The baboon body: follows a head and two hands. Used for you, your friends and the Mandrill King.</summary>
    public sealed class BaboonModel
    {
        class Finger
        {
            public Transform[] bones = new Transform[2];
            public Quaternion[] rest = new Quaternion[2];
            public Vector3[] axis = new Vector3[2];
            public float bend;
        }

        class ArmBones
        {
            public Transform upperArm, lowerArm, hand;
            public Quaternion upperRestRotation, lowerRestRotation, handRestRotation, fromAim;
            public Vector3 upperRestPosition, lowerRestPosition, handRestPosition;
            public float upperLength, lowerLength, side;
            public Finger thumb, index, middleFinger;
        }

        public readonly Transform root, head;
        public readonly SkinnedMeshRenderer skin;
        public readonly Material material;
        public readonly float scale;
        public readonly bool local;
        readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        readonly Quaternion headRest;
        readonly ArmBones[] arms = new ArmBones[2];
        readonly Transform[] tail = new Transform[4];
        readonly Quaternion[] tailRest = new Quaternion[4];
        readonly Transform body;
        readonly Vector3 bodyScale;
        Vector3 lastPos, lean;
        float tailWag, nextLit;
        Transform hatModel;
        int hatId = -1;
        public Vector3 headOffset = new Vector3(0, -.10f, -.10f);
        public float turnSpeed = 8;
        public float wrist = .055f;
        public float elbowOut = .6f;
        /// <summary>Players have arms that are long enough for every reach, so they never have to stretch. For the last bit the shoulder leans towards the hand.</summary>
        public float longer = 1;
        public float shrug = 0;
        public Vector3 Bone(string name) => bones[name].position;
        public Transform BoneT(string name) => bones[name];
        public BaboonModel(Transform parent, bool local, string model = "Baboon", float scale = 1)
        {
            this.local = local;
            this.scale = scale;
            root = new GameObject(model).transform;
            root.SetParent(parent, false);
            var instantiate = Object.Instantiate(Resources.Load<GameObject>("Models/" + model), root);
            instantiate.transform.localPosition = Vector3.zero;
            instantiate.name = "model";
            foreach (var target in instantiate.GetComponentsInChildren<Transform>(true))
                bones[target.name] = target;
            material = AssetLoader.Char(model, true);
            material.SetFloat(ShaderIds.TintOn, 0);
            foreach (var skinnedMeshRenderer in instantiate.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skinnedMeshRenderer.name.Contains("LOD1") || skinnedMeshRenderer.name.Contains("LOD2"))
                {
                    skinnedMeshRenderer.gameObject.SetActive(false);
                    continue;
                }

                skin = skinnedMeshRenderer;
                if (local)
                    skinnedMeshRenderer.gameObject.layer = GameConstants.Mine;
                skinnedMeshRenderer.sharedMaterial = material;
                skinnedMeshRenderer.updateWhenOffscreen = false;
                skinnedMeshRenderer.quality = SkinQuality.Bone2;
                Helpers.Plain(skinnedMeshRenderer);
                skinnedMeshRenderer.localBounds = new Bounds(skinnedMeshRenderer.localBounds.center,
                    skinnedMeshRenderer.localBounds.size * 2.2f);
            }

            head = bones["Head"];
            headRest = Quaternion.Inverse(root.rotation) * head.rotation;
            arms[0] = Make("L", -1);
            arms[1] = Make("R", 1);
            body = bones["Body"];
            bodyScale = body.localScale;
            for (int i = 0; i < 4; i++)
            {
                if (bones.TryGetValue("Tail" + (i + 1), out var target))
                {
                    tail[i] = target;
                    tailRest[i] = target.localRotation;
                }
            }

            if (model == "Baboon" && bones.ContainsKey("Chest"))
            {
                bind = new Matrix4x4[5];
                for (int i = 0; i < 5; i++)
                    bind[i] = bones[gearBone[i]].worldToLocalMatrix * root.localToWorldMatrix;
                for (int i = 0; i < 2; i++)
                    wristAt[i] = root.InverseTransformPoint(bones[i == 0 ? "Hand_L" : "Hand_R"].position);
            }

            root.localScale = Vector3.one * scale;
            if (local)
                head.localScale = Vector3.one * .0001f;
        }

        ArmBones Make(string text, float side)
        {
            var weaponHand = new ArmBones
            {
                upperArm = bones["UpperArm_" + text],
                lowerArm = bones["LowerArm_" + text],
                hand = bones["Hand_" + text],
                side = side
            };
            weaponHand.upperRestRotation = weaponHand.upperArm.localRotation;
            weaponHand.lowerRestRotation = weaponHand.lowerArm.localRotation;
            weaponHand.handRestRotation = weaponHand.hand.localRotation;
            weaponHand.upperRestPosition = weaponHand.upperArm.localPosition;
            weaponHand.lowerRestPosition = weaponHand.lowerArm.localPosition;
            weaponHand.handRestPosition = weaponHand.hand.localPosition;
            weaponHand.upperLength = Vector3.Distance(weaponHand.upperArm.position, weaponHand.lowerArm.position);
            weaponHand.lowerLength = Vector3.Distance(weaponHand.lowerArm.position, weaponHand.hand.position);
            weaponHand.fromAim = Quaternion.Inverse(root.rotation * Quaternion.LookRotation(Vector3.right * side, Vector3.up))
                * weaponHand.hand.rotation;
            weaponHand.thumb = FindFinger("Thumb", text);
            weaponHand.index = FindFinger("Index", text);
            weaponHand.middleFinger = FindFinger("Middle", text);
            return weaponHand;
        }

        Finger FindFinger(string name, string text)
        {
            var finger = new Finger();
            finger.bones[0] = bones[name + "1_" + text];
            finger.bones[1] = bones[name + "2_" + text];
            var direction = Vector3.Cross(finger.bones[1].position - finger.bones[0].position, -root.up).normalized;
            for (int i = 0; i < 2; i++)
            {
                finger.rest[i] = finger.bones[i].localRotation;
                finger.axis[i] = finger.bones[i].parent.InverseTransformDirection(direction);
            }

            return finger;
        }

        public void Look(Color fur, bool tinted, int hatIndex)
        {
            material.SetColor(ShaderIds.Tint, fur);
            material.SetFloat(ShaderIds.TintOn, tinted ? 1 : 0);
            if (hatIndex == hatId)
                return;
            hatId = hatIndex;
            if (hatModel)
                Object.Destroy(hatModel.gameObject);
            hatModel = null;
            if (local || hatIndex <= 0)
                return;
            var hat = Cosmetics.Hats[Mathf.Clamp(hatIndex, 0, Cosmetics.Hats.Length - 1)];
            if (hat.mesh == null)
                return;
            hatModel = Helpers.NewObject("hat", head, AssetLoader.Mesh(hat.mesh), AssetLoader.Char(hat.textureSet)).transform;
            float bs = Mathf.Max(1e-4f, head.lossyScale.x / Mathf.Max(1e-4f, root.lossyScale.x));
            hatModel.localRotation = Quaternion.Inverse(headRest) * Quaternion.Euler(hat.rotation);
            hatModel.localPosition = Quaternion.Inverse(headRest) * hat.position / bs;
            hatModel.localScale = Vector3.one * (hat.size / bs);
        }

        // armor hangs on the bones exactly where it was modelled on the body
        readonly Transform[] gear = new Transform[5];
        readonly int[] gearIs = new int[4];
        Matrix4x4[] bind;
        readonly Vector3[] wristAt = new Vector3[2];
        static readonly string[] gearBone = { "Head", "Chest", "LowerArm_L", "Chest", "LowerArm_R" };
        /// <summary>Puts armor on: helmet, chest, bracers, charm.</summary>
        public void Wear(int[] v)
        {
            if (bind == null)
                return;
            for (int i = 0; i < 4; i++)
            {
                if (gearIs[i] == v[i])
                    continue;
                gearIs[i] = v[i];
                Hang(i, i, v[i]);
                if (i == 2)
                    Hang(i, 4, v[i]);
            }
        }

        void Hang(int slot, int k, int value)
        {
            if (gear[k])
                Object.Destroy(gear[k].gameObject);
            gear[k] = null;
            if (value == 0 || local && slot != 2)
                return;
            var matrix = bind[k];
            Vector3 lp = Vector3.zero;
            Vector3 ls = Vector3.one;
            var lr = Quaternion.identity;
            if (slot == 3)
            {
                lp = new Vector3(0, .47f, .165f);
                lr = Quaternion.Euler(12, 0, 0);
                ls *= .95f;
            }
            else if (k == 4)
            {
                ls.x = -1;
            }

            var group = Helpers.NewObject("gear", bones[gearBone[k]], AssetLoader.Mesh(ArmorPiece.FromNumber(value).Type.mesh),
                AssetLoader.Char("Gear")).transform;
            group.localPosition = matrix.MultiplyPoint3x4(lp);
            group.localRotation = matrix.rotation * lr;
            group.localScale = ls * matrix.lossyScale.x;
            gear[k] = group;
        }

        /// <summary>Hangs a thing on the chest bone, placed as if it were modelled on the body.</summary>
        public void OnChest(Transform group, Vector3 place, Quaternion rot)
        {
            if (bind == null)
            {
                group.SetParent(root, false);
                group.localPosition = place;
                group.localRotation = rot;
                return;
            }

            var matrix = bind[1];
            group.SetParent(bones["Chest"], false);
            group.localPosition = matrix.MultiplyPoint3x4(place);
            group.localRotation = matrix.rotation * rot;
            group.localScale = Vector3.one * matrix.lossyScale.x;
        }

        /// <summary>Straps a thing around the wrist. Its y axis points to the hand, its z axis to where I see it from above.</summary>
        public void OnWrist(Transform thing, int hand, float beforeHand)
        {
            var along = hand == 0 ? Vector3.left : Vector3.right;
            var matrix = bind[hand == 0 ? 2 : 4];
            thing.SetParent(bones[hand == 0 ? "LowerArm_L" : "LowerArm_R"], false);
            thing.localPosition = matrix.MultiplyPoint3x4(wristAt[hand] - along * beforeHand);
            thing.localRotation = matrix.rotation * Quaternion.LookRotation(Vector3.up * .8f + Vector3.forward, along);
            thing.localScale = Vector3.one * matrix.lossyScale.x;
        }

        public void Show(bool on)
        {
            if (root.gameObject.activeSelf != on)
                root.gameObject.SetActive(on);
        }

        public void Pose(Vector3 hp, Quaternion hr, Vector3 lp, Quaternion lr, Vector3 rp, Quaternion rr, Vector4 fl, Vector4 fr,
            float deltaTime)
        {
            var front = (hr * Vector3.forward).Flat();
            if (front.sqrMagnitude > .05f)
                root.rotation = Quaternion.Slerp(Quaternion.LookRotation(root.forward.Flat().normalized), Quaternion.LookRotation(front),
                    Helpers.Damp(turnSpeed, deltaTime));
            var vector = deltaTime > 0 ? (hp - lastPos) / deltaTime : Vector3.zero;
            lastPos = hp;
            if (vector.sqrMagnitude > 400)
                vector = Vector3.zero;
            lean = Vector3.Lerp(lean, Quaternion.Inverse(root.rotation) * vector, Helpers.Damp(5, deltaTime));
            float tilt = Mathf.Clamp(lean.z * 3.2f, -16, 24);
            float roll = Mathf.Clamp(-lean.x * 2.5f, -14, 14);
            root.rotation = root.rotation * Quaternion.Euler(tilt, 0, roll);
            if (!local)
                head.localScale = Vector3.one;
            float clamp = Mathf.Clamp(lean.y * .035f, -.10f, .12f);
            body.localScale = Vector3.Scale(bodyScale, new Vector3(1 - clamp * .5f, 1 + clamp, 1 - clamp * .5f));
            head.rotation = hr * headRest;
            root.position += hp + hr * (headOffset * scale) - head.position;
            tailWag += deltaTime * (2.5f + Mathf.Min(6, vector.magnitude));
            for (int i = 0; i < 4; i++)
            {
                if (tail[i])
                    tail[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(tailWag - i * .7f) * (7 + 3 * i)) * tailRest[i];
            }

            Solve(arms[0], lp, lr, fl, deltaTime);
            Solve(arms[1], rp, rr, fr, deltaTime);
            if (Time.time > nextLit)
            {
                nextLit = Time.time + .1f;
                BB.Atmosphere.Probe(hp, material);
            }
        }

        void Solve(ArmBones weaponHand, Vector3 target, Quaternion src, Vector4 fin, float deltaTime)
        {
            float size = scale;
            var handRot = src * Quaternion.Euler(0, 0, weaponHand.side > 0 ? -90 : 90) * weaponHand.fromAim;
            var wristP = target + src * new Vector3(0, 0, -wrist * size);
            weaponHand.upperArm.localPosition = weaponHand.upperRestPosition;
            weaponHand.upperArm.localRotation = weaponHand.upperRestRotation;
            weaponHand.lowerArm.localRotation = weaponHand.lowerRestRotation;
            weaponHand.hand.localRotation = weaponHand.handRestRotation;
            weaponHand.lowerArm.localPosition = weaponHand.lowerRestPosition;
            weaponHand.hand.localPosition = weaponHand.handRestPosition;
            var sh = weaponHand.upperArm.position;
            var reach = wristP - sh;
            float dist = Mathf.Max(reach.magnitude, .001f);
            var direction = reach / dist;
            float l1 = weaponHand.upperLength * size * longer;
            float l2 = weaponHand.lowerLength * size * longer;
            float full = (l1 + l2) * .999f;
            if (dist > full && shrug > 0)
            {
                float m = Mathf.Min(dist - full, shrug * size);
                sh += direction * m;
                dist -= m;
                weaponHand.upperArm.position = sh;
            }

            if (GameManager.testing && local)
                TestSettings.CountArmLength(dist, full);
            float st = Mathf.Max(1, dist / full);
            l1 *= st;
            l2 *= st;
            float distance = Mathf.Max(dist, Mathf.Abs(l1 - l2) + .001f);
            var bend = Vector3.ProjectOnPlane(root.right * (weaponHand.side * elbowOut) - root.up - root.forward * .5f, direction);
            if (bend.sqrMagnitude < 1e-4f)
                bend = Vector3.ProjectOnPlane(-root.forward, direction);
            bend.Normalize();
            float al = (distance * distance + l1 * l1 - l2 * l2) / (2 * distance);
            float ou = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - al * al));
            var el = sh + direction * al + bend * ou;
            weaponHand.upperArm.rotation = Quaternion.FromToRotation(weaponHand.lowerArm.position - sh,
                el - sh) * weaponHand.upperArm.rotation;
            weaponHand.lowerArm.position = el;
            weaponHand.lowerArm.rotation = Quaternion.FromToRotation(weaponHand.hand.position - el,
                wristP - el) * weaponHand.lowerArm.rotation;
            var ax = (wristP - el).normalized;
            var dq = handRot * Quaternion.Inverse(weaponHand.hand.rotation);
            float ang = 2 * Mathf.Atan2(Vector3.Dot(new Vector3(dq.x, dq.y, dq.z), ax), dq.w) * Mathf.Rad2Deg;
            weaponHand.lowerArm.rotation = Quaternion.AngleAxis(Mathf.DeltaAngle(0, ang) * .5f, ax) * weaponHand.lowerArm.rotation;
            weaponHand.hand.position = wristP;
            weaponHand.hand.rotation = handRot;
            Curl(weaponHand.thumb, fin.x, 45, deltaTime);
            Curl(weaponHand.index, fin.y, 84, deltaTime);
            Curl(weaponHand.middleFinger, fin.z, 84, deltaTime);
        }

        static void Curl(Finger finger, float t, float deg, float deltaTime)
        {
            finger.bend = Mathf.MoveTowards(finger.bend, Mathf.Clamp01(t), deltaTime * 10);
            for (int i = 0; i < 2; i++)
                finger.bones[i].localRotation = Quaternion.AngleAxis(deg * finger.bend, finger.axis[i]) * finger.rest[i];
        }

        public void Destroy()
        {
            Object.Destroy(root.gameObject);
            Object.Destroy(material);
        }
    }
}
