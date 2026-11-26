using UnityEngine;

namespace LegsNotArms.Rigging;

public sealed class RigBones
{
    private const float ShoulderOffset = -0.3f;
    private const float ForearmLength  = 0.3816895f;

    private readonly float originalLeftY;
    private readonly float originalRightY;

    private RigBones(GorillaIK ik)
    {
        Head = ik.headBone;
        Body = ik.bodyBone;

        LeftShoulder = ik.leftUpperArm.parent;
        LeftUpperArm = ik.leftUpperArm;
        LeftLowerArm = ik.leftLowerArm;
        LeftHand     = ik.leftHand;

        RightShoulder = ik.rightUpperArm.parent;
        RightUpperArm = ik.rightUpperArm;
        RightLowerArm = ik.rightLowerArm;
        RightHand     = ik.rightHand;

        originalLeftY  = LeftShoulder.localPosition.y;
        originalRightY = RightShoulder.localPosition.y;
    }

    public Transform Head { get; }
    public Transform Body { get; }

    public Transform LeftShoulder { get; }
    public Transform LeftUpperArm { get; }
    public Transform LeftLowerArm { get; }
    public Transform LeftHand     { get; }

    public Transform RightShoulder { get; }
    public Transform RightUpperArm { get; }
    public Transform RightLowerArm { get; }
    public Transform RightHand     { get; }

    public static bool TryDidCanCreate(VRRig rig, out RigBones bones)
    {
        bones = null;

        if (!rig || !rig.TryGetComponent(out GorillaIK ik))
            return false;

        if (!ik.leftUpperArm        || !ik.rightUpperArm ||
            !ik.leftLowerArm        || !ik.rightLowerArm ||
            !ik.leftHand            || !ik.rightHand     ||
            !ik.leftUpperArm.parent ||
            !ik.rightUpperArm.parent)
            return false;

        bones = new RigBones(ik);

        return true;
    }

    public void Apply()
    {
        Y(LeftShoulder,  originalLeftY  + ShoulderOffset);
        Y(RightShoulder, originalRightY + ShoulderOffset);
    }

    public void Restore()
    {
        Y(LeftShoulder,  originalLeftY);
        Y(RightShoulder, originalRightY);
    }

    public void AlignDaHandsPwettyPwease()
    {
        Vector3 offset = Vector3.up * ForearmLength;

        if (LeftLowerArm && LeftHand)
            LeftHand.position = LeftLowerArm.TransformPoint(offset);

        if (RightLowerArm && RightHand)
            RightHand.position = RightLowerArm.TransformPoint(offset);
    }

    private static void Y(Transform bone, float y)
    {
        if (!bone)
            return;

        Vector3 position = bone.localPosition;

        position.y = y;

        bone.localPosition = position;
    }
}