using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// The single place where the local player's frame runs in a fixed order: poll input, aim the
    /// camera, then move the body. One poll per frame, one order, no race between modules.
    /// </summary>
    public class PlayerLocalDriver : MonoBehaviour
    {
        private PlayerNet _net;
        private PlayerMotor _motor;
        private PlayerCamera _cam;
        private CharacterVisual _visual;

        private void Awake()
        {
            _net = GetComponent<PlayerNet>();
            _motor = GetComponent<PlayerMotor>();
            _cam = GetComponent<PlayerCamera>();
            _visual = GetComponent<CharacterVisual>();
        }

        private void Update()
        {
            if (_net == null || !_net.IsOwner || _net.IsBot.Value) return;

            InputHub.Poll();

            if (_cam != null && _cam.Cam == null)
            {
                _cam.Bind(Camera.main);
            }

            if (_visual != null && _cam != null)
            {
                _visual.SetVisible(!(_cam.FirstPerson && _net.IsAlive) && _net.Deploy.Value != PlayerFlight.ModePlane);
            }

            if (!_net.IsAlive)
            {
                // Ground deaths hand Camera.main to DeathCamera; elsewhere keep the body view.
                if (_cam != null && _net.Deploy.Value != PlayerFlight.ModeGround) _cam.Apply(_motor);
                return;
            }

            // While the flight system owns the body (plane, freefall, chute) the ground motor is out.
            if (_net.Deploy.Value != PlayerFlight.ModeGround)
            {
                if (_cam != null) _cam.Apply(_motor);
                return;
            }

            float dt = Time.deltaTime;
            if (_cam != null) { _cam.Tick(dt, _motor); _motor.Yaw = _cam.YawDeg; }
            _motor.Tick(dt);
        }
    }
}
