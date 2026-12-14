using System;
using UnityEngine;
using WoodburySpectatorSync.Coop;
using WoodburySpectatorSync.Net;

static class MotionRegression
{
    public static void Run(Action<bool, string> expect)
    {
        var visual = new TravelerPosition();
        visual.SetTarget(Vector3.zero, true);
        visual.SetTarget(Vector3.forward, false);
        float frame1 = visual.Advance(.01f).z;
        float frame2 = visual.Advance(.01f).z;
        expect(frame1 > 0 && frame2 > frame1 && frame2 < 1, "mesh advances between low-rate pose packets");
        visual.SetTarget(Vector3.zero, true);
        visual.SetTarget(Vector3.forward, false);
        expect(Math.Abs(visual.Advance(.02f).z - frame2) < .00001f, "motion smoothing is independent of frame duration");
        visual.SetTarget(Vector3.forward * 10, false);
        expect(visual.Advance(.01f).z == 10, "teleport drops interpolation history");
        visual.SetTarget(Vector3.forward * 9, true);
        expect(visual.Advance(.01f).z == 9, "scene and seat changes snap to the new origin");

        var carry = new PlayerTransformState {
            PlayerId = 0, SessionId = 1, Generation = 2, Sequence = 3,
            Rotation = Quaternion.identity, CameraRotation = Quaternion.identity,
            PoseFlags = PlayerPoseFlags.Valid | PlayerPoseFlags.RightHand | PlayerPoseFlags.TwoHandCarry,
            RightHandPosition = new Vector3(.20f, 1.15f, .34f), RightHandRotation = Quaternion.identity
        };
        expect(Protocol.TryParsePayload(Protocol.BuildPlayerTransform(carry), out var message, out _) &&
            ((PlayerTransformMessage)message).State.PoseFlags == carry.PoseFlags, "two-hand carry survives transport");
        carry.PoseFlags |= PlayerPoseFlags.LeftHand;
        carry.LeftHandRotation = Quaternion.identity;
        expect(!PlayerPoseRules.IsValid(carry), "a second held item precludes a supporting hand");
        carry.PoseFlags = PlayerPoseFlags.Valid | PlayerPoseFlags.TwoHandCarry;
        expect(!PlayerPoseRules.IsValid(carry), "two-hand carry requires a primary hand");
        var left = CharacterAnimation.GripPoint(carry.RightHandPosition, true, true, 0);
        var right = CharacterAnimation.GripPoint(carry.RightHandPosition, false, true, 0);
        expect(left.x < 0 && right.x > 0 && Math.Abs(right.x - left.x - .34f) < .001f &&
            left.y == right.y && left.z == right.z, "shared item sits between two level palms");
        left = CharacterAnimation.GripPoint(carry.RightHandPosition, true, false, 0);
        expect(left.x < 0 && left.y == carry.RightHandPosition.y && left.z == carry.RightHandPosition.z,
            "common first-person hand anchor still produces a left grip with the item offset");
        var crouch = CharacterAnimation.GripPoint(new Vector3(1, 2, 2), false, false, 1);
        expect(crouch.x <= .42f && crouch.y < 1.3f && crouch.z <= .55f, "crouched arm has a bounded reach target");

        for (int digit = 0; digit < 5; digit++)
        {
            var open = CharacterAnimation.FingerPose(digit, 0, 0, 0);
            var grip = CharacterAnimation.FingerPose(digit, 1, 0, 0);
            expect(grip.x > open.x && grip.y > open.y && grip.x < 90 && grip.y < 90,
                "grasp flexes both links on digit " + digit);
        }
        var index = CharacterAnimation.FingerPose(0, 0, 1, 0);
        var middle = CharacterAnimation.FingerPose(1, 0, 1, 0);
        expect(index.x < 3 && index.y < 3 && middle.x > 20, "planchette contact extends the index finger");

        const float pi = (float)Math.PI;
        float rate = CharacterAnimation.CycleRate(2);
        var stance = CharacterAnimation.StepOffset(0, true, 2, 0, 0, 0, out float stanceToe);
        var swing = CharacterAnimation.StepOffset(0, false, 2, 0, 0, 0, out _);
        expect(stance.y == 0 && stanceToe == 0 && swing.y > .075f &&
            CharacterAnimation.ContactWeight(0, true, 2, 0, 0) == 1, "swing ankle clears the planted foot");
        var next = CharacterAnimation.StepOffset(rate * .05f, true, 2, 0, 0, 0, out _);
        expect(Math.Abs(next.z - stance.z + .1f) < .001f, "planted ankle cancels 50ms of forward travel");
        var back = CharacterAnimation.StepOffset(rate * .05f, true, -2, 0, 0, 0, out _);
        expect(Math.Abs(back.z + next.z) < .001f, "stance reverses while backing up");
        expect(CharacterAnimation.Evaluate(-2, 0, 1.5f, 0, 0, 0, 0, 0).LeftArm.x > 0,
            "arm counter-swing follows reverse stride");
        expect(PlayerPoseRules.SelectMotion(PlayerPoseFlags.Valid, 4.2f, "Walk") == "Walk",
            "fast diagonal walking alone does not trigger sprint");
        for (int i = 0; i < 64; i++)
        {
            float phase = i * pi / 32f;
            left = CharacterAnimation.StepOffset(phase, true, 0, 3, 0, 0, out _);
            right = CharacterAnimation.StepOffset(phase, false, 0, 3, 0, 0, out _);
            var repeat = CharacterAnimation.StepOffset(phase + pi, true, 0, 3, 0, 0, out _);
            expect(left.x < .1f && right.x > -.1f && left.y >= 0 && right.y >= 0 &&
                Math.Abs(right.y - repeat.y) < .0001f, "lateral steps preserve ankle separation and alternating lift " + i);
        }
    }
}
