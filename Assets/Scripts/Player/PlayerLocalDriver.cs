using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// The single place where the local player's frame runs in a fixed order: poll input, aim the
    /// camera, then move the body. One poll per frame, one order, no race between modules.
    /// </summary>
    [DefaultExecutionOrder(-100)]   // Poll input before every other Update reads InputHub
    public class PlayerLocalDriver : MonoBehaviour
    {
        private PlayerNet _net;
        private PlayerMotor _motor;
        private PlayerCamera _cam;
        private CharacterVisual _visual;
        private PlayerInventory _inv;

        private void Awake()
        {
            _net = GetComponent<PlayerNet>();
            _motor = GetComponent<PlayerMotor>();
            _cam = GetComponent<PlayerCamera>();
            _visual = GetComponent<CharacterVisual>();
            _inv = GetComponent<PlayerInventory>();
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
            // The camera still gets look input so the player can steer the canopy.
            if (_net.Deploy.Value != PlayerFlight.ModeGround)
            {
                float airDt = Time.deltaTime;
                if (_cam != null) _cam.Tick(airDt, _motor);
                if (_cam != null) _motor.Yaw = _cam.YawDeg;
                return;
            }

            float dt = Time.deltaTime;
            if (_cam != null) { _cam.Tick(dt, _motor); _motor.Yaw = _cam.YawDeg; }

            // Heal button / H key: use the best available medicine.
            if (InputHub.HealPressed && _inv != null)
            {
                if (_inv.FirstAids.Value > 0) _inv.UseMedServerRpc(true);
                else if (_inv.Bandages.Value > 0) _inv.UseMedServerRpc(false);
            }

            _motor.Tick(dt);
        }
    }
}
