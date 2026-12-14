using UnityEngine;

namespace WoodburySpectatorSync.Coop
{
    // Sample a network target on packet receipt, then advance its visible position
    // at the rendering rate. Keep camera, interaction and vehicle anchors separate.
    internal sealed class TravelerPosition
    {
        private Vector3 _target, _position;
        private bool _ready;

        public void SetTarget(Vector3 target, bool snap)
        {
            if (!_ready || snap || (target - _target).sqrMagnitude > 4f) _position = target;
            _target = target;
            _ready = true;
        }

        public Vector3 Advance(float dt)
        {
            float blend = 1f - (float)System.Math.Exp(-20f * Mathf.Clamp(dt, 0f, .1f));
            _position += (_target - _position) * blend;
            return _position;
        }
    }

    internal sealed class PlayerAirborneSampler
    {
        private bool _airborne;
        public bool Sample(bool grounded, bool controlsMovement, float verticalSpeed, bool reset)
        {
            if (reset || grounded || !controlsMovement) _airborne = false;
            if (!grounded && controlsMovement && Mathf.Abs(verticalSpeed) > 0.15f) _airborne = true;
            return _airborne;
        }
    }

    internal sealed class PlayerMotionSampler
    {
        private Vector3 _position, _velocity;
        private float _time;
        private bool _hasSample;
        public Vector3 Sample(Vector3 position, float now, bool changedSource)
        {
            float elapsed = now - _time;
            var delta = position - _position;
            if (!_hasSample || changedSource || elapsed < 0f || elapsed > 0.5f || delta.sqrMagnitude > 4f)
            {
                _position = position; _time = now; _hasSample = true;
                return _velocity = Vector3.zero;
            }
            // Keep accumulating short samples; high frame rates must not erase movement.
            if (elapsed < 0.02f) return _velocity;
            _velocity = Vector3.ClampMagnitude(delta / elapsed, 20f);
            _position = position; _time = now;
            return _velocity;
        }
    }
}
