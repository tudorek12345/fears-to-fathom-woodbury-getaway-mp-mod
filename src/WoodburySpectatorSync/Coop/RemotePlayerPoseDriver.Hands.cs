using UnityEngine;
using WoodburySpectatorSync.Net;

namespace WoodburySpectatorSync.Coop
{
    internal sealed partial class RemotePlayerPoseDriver
    {
        private struct HandPose
        {
            public Vector3 Wrist, SolvedPalm;
            public Quaternion WristRotation, GripRotation;
            public float Weight, Point;
        }

        private HandPose _leftGrip, _rightGrip;

        // The modeled fingers wrap towards the palm from the end of the wrist.
        private static Vector3 PalmOffset(bool left) => new Vector3(left ? .043f : -.043f, -.082f, .002f);

        private void ApplyHands(bool fresh, Transform planchette, float blend)
        {
            var flags = _state.PoseFlags;
            bool shared = PlayerPoseRules.Has(flags, PlayerPoseFlags.TwoHandCarry);
            bool leftTouches = planchette != null && _state.PlayerId == 1;
            bool rightTouches = planchette != null && _state.PlayerId == 0;
            ApplyHand(ref _leftGrip, _leftArm, _leftElbow, _leftHand, _leftWristRest, true,
                fresh && (shared || PlayerPoseRules.Has(flags, PlayerPoseFlags.LeftHand)), shared,
                shared ? _state.RightHandPosition : _state.LeftHandPosition,
                shared ? _state.RightHandRotation : _state.LeftHandRotation, leftTouches ? planchette : null, blend);
            ApplyHand(ref _rightGrip, _rightArm, _rightElbow, _rightHand, _rightWristRest, false,
                fresh && PlayerPoseRules.Has(flags, PlayerPoseFlags.RightHand), shared,
                _state.RightHandPosition, _state.RightHandRotation, rightTouches ? planchette : null, blend);
        }

        private void ApplyHand(ref HandPose pose, Transform upper, Transform elbow, Transform hand,
            Quaternion rest, bool left, bool held, bool shared, Vector3 item, Quaternion rotation,
            Transform planchette, float blend)
        {
            if (hand == null) return;
            float side = left ? -1f : 1f;
            bool pointing = planchette != null;
            float swing = Mathf.Sin(_phase) * side * Mathf.Clamp01(_speed / 2f) * (1f - _sit) * (1f - _air);

            if (held || pointing)
            {
                Quaternion wristRotation;
                Vector3 target;
                if (pointing)
                {
                    // The near hand extends one finger. Leave the letter window visible.
                    rotation = Quaternion.identity;
                    wristRotation = Quaternion.AngleAxis(side * 90f, Vector3.forward) * Quaternion.Euler(-90f, 0, 0);
                    target = VisualRoot.InverseTransformPoint(planchette.position) + new Vector3(side * .047f, .019f, -.158f);
                }
                else
                {
                    rotation = rotation.normalized;
                    wristRotation = _traveler != null ? rotation * Quaternion.Euler(-83f, -side * 8f, 0) : rotation;
                    target = CharacterAnimation.GripPoint(item, left, shared, _crouch);
                    if (_traveler != null) target -= wristRotation * PalmOffset(left);
                }
                // Initialise from the first valid sample. During release the sender
                // omits the hand, so retain the last goal while blending back to FK.
                float follow = pose.Weight < .001f || pointing ? 1f : blend;
                pose.Wrist = Vector3.Lerp(pose.Wrist, target, follow);
                pose.WristRotation = follow >= 1f ? wristRotation : Quaternion.Slerp(pose.WristRotation, wristRotation, follow);
                pose.GripRotation = follow >= 1f ? rotation : Quaternion.Slerp(pose.GripRotation, rotation, follow);
            }
            pose.Weight = Mathf.Lerp(pose.Weight, held || pointing ? 1f : 0f, blend);
            pose.Point = Mathf.Lerp(pose.Point, pointing ? 1f : 0f, blend);
            if (_traveler != null)
            {
                float curl = Mathf.Clamp01(pose.Weight - pose.Point) * (shared ? .75f : 1f);
                _traveler.AnimateFingers(left, curl, pose.Point, swing);
                Rotate(hand, Quaternion.Euler(-5f * swing, 0, side * (3f - 3f * swing)));
            }
            if (pose.Weight < .001f) return;
            PoseArm(upper, elbow, hand, pose.Wrist, side, pose.Weight);
            hand.rotation = Quaternion.Slerp(hand.rotation, transform.rotation * pose.WristRotation * rest, pose.Weight);
            // Update restores the skeleton before the next Animator pass. A pickup
            // callback in that interval must still see the last solved grip.
            pose.SolvedPalm = VisualRoot.InverseTransformPoint(PalmPosition(hand, left));
        }

        // Use the solved hand, so even an unreachable first-person pivot cannot
        // leave its third-person prop floating beyond the extended fingers.
        internal bool TryGetGrip(bool left, out Vector3 position, out Quaternion rotation)
        {
            position = default;
            rotation = Quaternion.identity;
            if (!_hasState || _captureActive || Time.realtimeSinceStartup - _receivedAt > .5f ||
                !PlayerPoseRules.Has(_state.PoseFlags, left ? PlayerPoseFlags.LeftHand : PlayerPoseFlags.RightHand))
                return false;
            var pose = left ? _leftGrip : _rightGrip;
            var hand = left ? _leftHand : _rightHand;
            if (hand == null || pose.Weight < .001f || pose.Point > .1f) return false;
            rotation = transform.rotation * pose.GripRotation;
            position = VisualRoot.TransformPoint(pose.SolvedPalm);
            if (!left && _leftHand != null && PlayerPoseRules.Has(_state.PoseFlags, PlayerPoseFlags.TwoHandCarry))
                position = (position + VisualRoot.TransformPoint(_leftGrip.SolvedPalm)) * .5f;
            return true;
        }

        private Vector3 PalmPosition(Transform hand, bool left)
        {
            if (_traveler == null) return hand.position;
            var rest = left ? _leftWristRest : _rightWristRest;
            return hand.position + hand.rotation * Quaternion.Inverse(rest) * PalmOffset(left);
        }
    }
}
