using System;
using UnityEngine;

namespace WoodburySpectatorSync.Coop
{
    internal struct CharacterAnimationFrame
    {
        public Vector3 LeftThigh, RightThigh, LeftKnee, RightKnee, LeftArm, RightArm, LeftElbow, RightElbow;
        public Vector3 LeftFoot, RightFoot, Chest, HipOffset, HipEuler;
        public float GroundedWeight;
    }

    // Shared, deterministic animation curves. Inputs come from the validated network pose,
    // never from this machine's keyboard or the NPC's story animator.
    internal static class CharacterAnimation
    {
        // Radians per second. Take shorter steps at low speed instead of freezing
        // midway through a full-length stride while the player inches forward.
        internal static float CycleRate(float speed) =>
            Math.Min(15f, 5.3f + Math.Max(0f, speed) * 2f) * Unit(speed / .65f);
        internal static CharacterAnimationFrame Evaluate(float forward, float strafe, float phase, float idleTime,
            float crouch, float seated, float airborne, float run, float turn = 0)
        {
            crouch = Unit(crouch) * (1f - Unit(seated)); seated = Unit(seated); airborne = Unit(airborne) * (1f - seated);
            run = Unit(run); turn = Math.Max(-1f, Math.Min(1f, turn));
            float speed = (float)Math.Sqrt(forward * forward + strafe * strafe);
            float moving = Unit(speed / 1.5f) * (1f - seated) * (1f - airborne);
            float wave = (float)Math.Sin(phase), liftL = Math.Max(0f, wave), liftR = Math.Max(0f, -wave);
            float stride = moving * (29f + 17f * run) * (1f - crouch * 0.55f);
            float direction = speed > 0.01f ? forward / speed : 0f;
            float side = speed > 0.01f ? strafe / speed : 0f;
            float left = wave * stride, right = -left;
            float support = (float)Math.Cos(phase) * moving;
            float armSwing = left * (direction * .68f + Math.Abs(side) * .32f);
            float reach = Math.Abs(side) * moving * 9f;
            float tuck = airborne * 25f;
            float breath = (float)Math.Sin(idleTime * 1.8f);
            return new CharacterAnimationFrame {
                LeftThigh = new Vector3(left * direction - crouch * 34f - seated * 78f - tuck, 0, -left * side),
                RightThigh = new Vector3(right * direction - crouch * 34f - seated * 78f - tuck * 0.7f, 0, -right * side),
                LeftKnee = new Vector3(liftR * moving * (35f + run * 30f) + crouch * 65f + seated * 82f + airborne * 55f, 0, 0),
                RightKnee = new Vector3(liftL * moving * (35f + run * 30f) + crouch * 65f + seated * 82f + airborne * 42f, 0, 0),
                LeftArm = new Vector3(-armSwing - seated * 20f - airborne * 22f, 0, -airborne * 16f - reach),
                RightArm = new Vector3(armSwing - seated * 20f - airborne * 22f, 0, airborne * 16f + reach),
                LeftElbow = new Vector3(-12f - run * moving * 48f - seated * 55f - crouch * 15f, 0, 0),
                RightElbow = new Vector3(-12f - run * moving * 48f - seated * 55f - crouch * 15f, 0, 0),
                LeftFoot = new Vector3(-liftR * moving * 15f - crouch * 20f, 0, 0),
                RightFoot = new Vector3(-liftL * moving * 15f - crouch * 20f, 0, 0),
                Chest = new Vector3(crouch * 14f + run * moving * 8f + breath * 0.65f, wave * moving * 3f - turn * 4f, -side * moving * 3f - turn * moving * 5f),
                HipEuler = new Vector3(0, -wave * direction * moving * 4f + turn * 4f, support * 1.5f),
                GroundedWeight = (1f - seated) * (1f - airborne),
                HipOffset = new Vector3(-support * .028f,
                    -crouch * .28f - wave * wave * moving * (.055f + run * .027f) * (1f - crouch)
                        + breath * .0025f, -crouch * .055f)
            };
        }

        // One foot moves backwards relative to the body at walking speed while
        // planted. The other rolls off its toe, clears the ground and lands heel first.
        internal static Vector3 StepOffset(float phase, bool left, float forward, float strafe, float crouch, float run, out float toe)
        {
            toe = 0f;
            float speed = (float)Math.Sqrt(forward * forward + strafe * strafe);
            if (speed < .08f) return Vector3.zero;
            const float pi = (float)Math.PI;
            float t = (phase + (left ? 0f : pi)) % (2f * pi);
            if (t < 0f) t += 2f * pi;
            if (t > 1.5f * pi) t -= 2f * pi;
            float u = Unit(t / pi - .5f);
            float stride = u > 0f ? 2f * Smooth(u) - 1f : -2f * t / pi;
            float lift = 4f * u * (1f - u);
            float moving = Smooth(Unit((speed - .08f) / .45f));
            float extension = Math.Min(.39f + .065f * Unit(run), .5f * pi * speed / CycleRate(speed));
            extension *= moving * (1f - Unit(crouch) * .26f);
            toe = moving * lift * (28f + 13f * Unit(run) - 53f * u) * forward / speed;
            float height = moving * lift * (.092f + .099f * Unit(run) - .035f * Unit(crouch)) + Math.Abs(toe) * .002f;
            // Keep the inside ankle clear of the supporting leg during sidesteps.
            float lateral = stride * extension * strafe / speed;
            lateral = left ? Math.Min(lateral, .073f) : Math.Max(lateral, -.073f);
            return new Vector3(lateral, height, stride * extension * forward / speed);
        }

        internal static float ContactWeight(float phase, bool left, float speed, float seated, float airborne)
        {
            float stance = Smooth(Unit(.5f + (float)Math.Cos(phase) * (left ? 1f : -1f) * 1.6f));
            float moving = Smooth(Unit((speed - .08f) / .45f));
            return (1f - moving * (1f - stance)) * (1f - Unit(seated)) * (1f - Unit(airborne));
        }

        // x/y are the proximal and distal bends, z is finger spread about the
        // left/right axis. The thumb opposes the other digits across the palm.
        internal static Vector3 FingerPose(int digit, float grip, float point, float swing)
        {
            float g = Smooth(Unit(grip)), p = Smooth(Unit(point));
            float motion = Math.Max(-1f, Math.Min(1f, swing));
            if (digit == 4) return new Vector3(16f + 21f * g + 6f * p, 10f + 29f * g, -24f + 31f * g - 8f * p);
            float rest = 7f + digit * 3f + motion * 3f;
            float proximal = rest + (49f + 4f * digit - rest) * g;
            float distal = rest + (67f + 3f * digit - rest) * g;
            float pointing = digit == 0 ? 1f : 20f + 5f * digit;
            return new Vector3(proximal + (pointing - proximal) * p, distal + (pointing - distal) * p,
                (digit - 1.5f) * (2f + 2f * p - 1.6f * g));
        }

        internal static Vector3 GripPoint(Vector3 item, bool left, bool shared, float crouch)
        {
            // First-person prop pivots can sit inside the head or well past arm
            // reach. Preserve the observed pose inside a useful carrying range.
            float side = left ? -1f : 1f;
            float drop = Unit(crouch) * .28f;
            float x = shared ? Mathf.Clamp(item.x, -.04f, .04f) + side * .17f :
                side * Mathf.Clamp(item.x * side, .10f, .42f);
            return new Vector3(x, Mathf.Clamp(item.y, .86f - drop, (shared ? 1.32f : 1.55f) - drop),
                Mathf.Clamp(item.z, shared ? .33f : .18f, .55f));
        }
        internal static float GroundCorrection(float baseline, float left, float right, float weight) =>
            (baseline - Math.Min(left, right)) * Unit(weight);
        private static float Unit(float value) => Math.Max(0f, Math.Min(1f, value));
        private static float Smooth(float value) => value * value * (3f - 2f * value);
    }
}
