import io

def patch(path, pairs):
    s = io.open(path, encoding='utf-8').read()
    for old, new in pairs:
        assert old in s, (path, old[:70])
        s = s.replace(old, new, 1)
    io.open(path, 'w', encoding='utf-8').write(s)
    print('patched', path)

# --- weapon sounds -----------------------------------------------------------
patch('Assets/Scripts/Combat/WeaponController.cs', [
    ("if (GameAudio.Instance != null) GameAudio.Instance.PlayReload(transform.position);",
     "if (GameAudio.Instance != null) GameAudio.Instance.PlayReload(transform.position, def.Id);"),
    ("if (GameAudio.Instance != null) GameAudio.Instance.PlayGunshot(origin, 0.85f, def.Id == ItemIds.Bolt98);",
     "if (GameAudio.Instance != null) GameAudio.Instance.PlayGunshot(origin, 0.85f, def.Id);"),
])

patch('Assets/Scripts/Bots/BotBrain.cs', [
    ("if (GameAudio.Instance != null) GameAudio.Instance.PlayGunshot(eye, 0.7f, weaponId == ItemIds.Bolt98);",
     "if (GameAudio.Instance != null) GameAudio.Instance.PlayGunshot(eye, 0.7f, weaponId);"),
])

# --- hit feedback ------------------------------------------------------------
patch('Assets/Scripts/Net/PlayerNet.cs', [
    ("""        [ClientRpc]
        private void HitFeedbackClientRpc(Vector3 point, HitZone zone)
        {
            GameAudio.Ensure();
            if (GameAudio.Instance != null) GameAudio.Instance.PlayHit(point);
        }""",
     """        [ClientRpc]
        private void HitFeedbackClientRpc(Vector3 point, HitZone zone)
        {
            GameAudio.Ensure();
            if (GameAudio.Instance == null) return;
            GameAudio.Instance.PlayHit(point);
            if (zone == HitZone.Head) GameAudio.Instance.PlayHeadshot(point);
            if (IsOwner && !IsBot.Value) GameAudio.Instance.PlayHitmarker();
        }"""),
    ("""        private void DieServer(int instigatorId)
        {
            Down.Value = false;
            Health.Value = 0f;
            MatchDirector.Instance?.ReportDeath(this, instigatorId);""",
     """        private void DieServer(int instigatorId)
        {
            Down.Value = false;
            Health.Value = 0f;
            GameAudio.Ensure();
            if (GameAudio.Instance != null)
            {
                GameAudio.Instance.PlayBodyFall(transform.position);
                var killer = MatchDirector.Instance != null ? MatchDirector.Instance.Find(instigatorId) : null;
                if (killer != null && killer.IsOwner && !killer.IsBot.Value) GameAudio.Instance.PlayKillConfirm();
            }
            MatchDirector.Instance?.ReportDeath(this, instigatorId);"""),
])

# --- loot pickup -------------------------------------------------------------
patch('Assets/Scripts/Loot/LootSpawner.cs', [
    ("""                Destroy(_nearest.gameObject);
                _nearest = null;""",
     """                GameAudio.Ensure();
                if (GameAudio.Instance != null) GameAudio.Instance.PlayPickup(_nearest.transform.position);
                Destroy(_nearest.gameObject);
                _nearest = null;"""),
])

# --- flight: parachute + plane loop -----------------------------------------
patch('Assets/Scripts/Player/PlayerFlight.cs', [
    ("""            Vector3 pos = flight.CurrentPosition + FlightController.SeatOffset((int)_net.OwnerClientId);
            SetPosition(pos, keepYaw: true);""",
     """            Vector3 pos = flight.CurrentPosition + FlightController.SeatOffset((int)_net.OwnerClientId);
            SetPosition(pos, keepYaw: true);

            if (mine)
            {
                GameAudio.Ensure();
                if (GameAudio.Instance != null) GameAudio.Instance.SetPlaneVolume(0.55f);
            }"""),
    ("""            if (mode == ModeGround)
            {
                _vy = 0f;
                _horizontal = Vector3.zero;
                return;
            }""",
     """            if (mode == ModeGround)
            {
                if (_vy < -1f && mine)
                {
                    GameAudio.Ensure();
                    if (GameAudio.Instance != null) GameAudio.Instance.PlayLand(transform.position);
                }
                if (mine)
                {
                    GameAudio.Ensure();
                    if (GameAudio.Instance != null) GameAudio.Instance.SetPlaneVolume(0f);
                }
                _vy = 0f;
                _horizontal = Vector3.zero;
                return;
            }"""),
    ("""            if (!chute && aboveGround < AutoChuteHeight)
            {
                _net.RequestDeployServerRpc(ModeChute);
                return;
            }""",
     """            if (mine)
            {
                GameAudio.Ensure();
                if (GameAudio.Instance != null) GameAudio.Instance.SetPlaneVolume(mode == ModeChute ? 0f : 0.25f);
            }

            if (!chute && aboveGround < AutoChuteHeight)
            {
                if (mine)
                {
                    GameAudio.Ensure();
                    if (GameAudio.Instance != null) GameAudio.Instance.PlayParachute(transform.position);
                }
                _net.RequestDeployServerRpc(ModeChute);
                return;
            }"""),
])

# --- footsteps by surface + landing -----------------------------------------
patch('Assets/Scripts/Player/PlayerMotor.cs', [
    ("""                    GameAudio.Ensure();
                    if (GameAudio.Instance != null)
                    {
                        bool loud = !IsCrouching && !IsProne;
                        GameAudio.Instance.PlayFootstep(transform.position, loud ? 0.5f : 0.16f);
                    }""",
     """                    GameAudio.Ensure();
                    if (GameAudio.Instance != null)
                    {
                        bool loud = !IsCrouching && !IsProne;
                        GameAudio.Instance.PlayFootstep(transform.position, loud ? 0.5f : 0.16f, SurfaceUnder());
                    }"""),
    ("""        public void Teleport(Vector3 position, float yaw)""",
     """        /// <summary>0 dirt, 1 grass, 2 concrete, 3 wood — read off whatever the controller is standing on.</summary>
        private int SurfaceUnder()
        {
            if (Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out RaycastHit hit, 1.2f, GameInfo.MaskWorld, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider is TerrainCollider) return (Mathf.PerlinNoise(transform.position.x * 0.05f, transform.position.z * 0.05f) > 0.55f) ? 1 : 0;
                return 2;
            }
            return 0;
        }

        public void Teleport(Vector3 position, float yaw)"""),
])
