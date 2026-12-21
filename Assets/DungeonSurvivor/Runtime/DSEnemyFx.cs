using UnityEngine;

public static class DSEnemyFx
{
    static Vector3 CamPos { get { return Camera.main != null ? Camera.main.transform.position : Vector3.zero; } }

    static Quaternion Toward(Vector3 from)
    {
        Vector3 d = CamPos - from;
        return d.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(d) : Quaternion.identity;
    }

    static Vector3 Ground(Vector3 p) { return new Vector3(p.x, 0.02f, p.z); }

    static void At(DSEnemyActor a, string fx, string bone, float scale)
    {
        Vector3 p = a.Bone(bone).position;
        DSFx.Spawn(fx, p, Toward(p), scale);
    }

    static void OnGround(DSEnemyActor a, string fx, float scale, float forward)
    {
        Vector3 p = Ground(a.transform.position + a.transform.forward * forward);
        DSFx.Spawn(fx, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), scale);
    }

    static void Thorns(DSEnemyActor a, float scale, float forward)
    {
        Vector3 p = Ground(a.transform.position + a.transform.forward * forward);
        DSFx.Spawn("Thorns_Decal", p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), scale);
    }

    public static void Handle(DSEnemyActor a, string clipFull, string evt)
    {
        string prefix = a.character + "_";
        string clip = clipFull.StartsWith(prefix) ? clipFull.Substring(prefix.Length) : clipFull;
        float sc = Mathf.Max(0.7f, a.bodyHeight / 1.7f);

        if (evt == "RoarStart")
        {
            At(a, "Roar_Wave", "VFX_Mouth", sc);
            DSShake.Add(0.015f * sc, 0.7f);
            return;
        }

        switch (a.character)
        {
            case "Goblin": Goblin(a, clip, evt, sc); break;
            case "FungalOgre": Ogre(a, clip, evt, sc); break;
            case "BlindAssassin": Assassin(a, clip, evt, sc); break;
            case "CinderElemental": Cinder(a, clip, evt, sc); break;
            case "SkeletonArcher": Archer(a, clip, evt, sc); break;
            case "Spellcaster": Caster(a, clip, evt, sc); break;
        }
    }

    static void Goblin(DSEnemyActor a, string clip, string evt, float sc)
    {
        switch (clip)
        {
            case "MacheteSlash":
                if (evt.StartsWith("Hit")) { At(a, "Hit_Blade", "VFX_WeaponTip_R", 1f); DSShake.Add(0.02f, 0.15f); }
                break;
            case "Punch":
                if (evt == "Hit") { At(a, "Hit_Blade", "VFX_Hand_L", 0.9f); DSShake.Add(0.02f, 0.15f); }
                break;
            case "JumpAttack":
                if (evt == "TakeOff") OnGround(a, "Dust_Land", 0.8f, 0f);
                else if (evt == "Land")
                {
                    OnGround(a, "Dust_Land", 1.1f, 0.8f);
                    At(a, "Hit_Blade", "VFX_WeaponTip_R", 1.3f);
                    DSShake.Add(0.06f, 0.25f);
                }
                break;
        }
    }

    static void Ogre(DSEnemyActor a, string clip, string evt, float sc)
    {
        switch (clip)
        {
            case "ClubSmashCombo":
                if (evt == "Hit1" || evt == "Hit2") { At(a, "Hit_Blade", "VFX_WeaponTip_R", 2.2f); DSShake.Add(0.05f, 0.25f); }
                else if (evt == "GroundImpact")
                {
                    Vector3 p = Ground(a.Bone("VFX_WeaponTip_R").position);
                    DSFx.Spawn("Shockwave_Red", p, Quaternion.identity, 0.9f);
                    DSFx.Spawn("Dust_Land", p, Quaternion.identity, 1.6f);
                    DSShake.Add(0.12f, 0.4f);
                }
                else if (evt == "Hit3") At(a, "Hit_Blade", "VFX_WeaponTip_R", 2.6f);
                break;
            case "LeapSlam":
                if (evt == "TakeOff") OnGround(a, "Dust_Land", 1.6f, 0f);
                else if (evt == "SlamImpact")
                {
                    OnGround(a, "Shockwave_Red", 1.7f, 0.6f);
                    OnGround(a, "Dust_Land", 2.2f, 0.6f);
                    Thorns(a, 1.5f, 0.6f);
                    DSShake.Add(0.2f, 0.6f);
                    DSFx.CameraLight(new Color(1f, 0.1f, 0.05f), 5f, 12f, 0.5f);
                    DSScreenFx.Tint(new Color(1f, 0.05f, 0.05f), 0.25f, 0.04f, 0.05f, 0.5f);
                }
                break;
            case "Tackle":
                if (evt == "ChargeStart") OnGround(a, "Dust_Land", 1.5f, 0f);
                else if (evt == "Hit")
                {
                    At(a, "Hit_Blade", "VFX_ChestFront", 3.2f);
                    DSShake.Add(0.15f, 0.45f);
                    DSScreenFx.Tint(new Color(1f, 0.6f, 0.55f), 0.45f, 0.02f, 0.03f, 0.35f);
                }
                break;
            case "GasAOE":
                if (evt == "GasStart")
                {
                    a.SetLive("gas", DSFx.Attach("Gas_Green", a.Bone("VFX_Chest"), sc));
                    OnGround(a, "Dust_Land", 1.8f, 0f);
                    Thorns(a, 1.8f, 0f);
                    Camera cam = Camera.main;
                    if (cam != null)
                        a.SetLive("gasScreen", DSFx.Spawn("Gas_Screen", cam.transform.position + cam.transform.forward * 1.6f, cam.transform.rotation, 1f, cam.transform));
                    DSScreenFx.Tint(new Color(0.3f, 0.9f, 0.15f), 0.4f, 0.5f, 0.9f, 0.9f);
                    DSFx.CameraLight(new Color(0.35f, 1f, 0.2f), 3f, 9f, 2.2f);
                    DSShake.Add(0.03f, 1.5f);
                }
                else if (evt == "GasEnd")
                {
                    a.StopAllLive();
                }
                break;
        }
    }

    static void Assassin(DSEnemyActor a, string clip, string evt, float sc)
    {
        switch (clip)
        {
            case "DaggerCombo":
                if (evt == "Hit1" || evt == "Hit3") At(a, "Hit_Blade", "VFX_WeaponTip_R", 1f);
                else if (evt == "Hit2") At(a, "Hit_Blade", "VFX_WeaponTip_L", 1f);
                else if (evt == "Hit4") { At(a, "Hit_Blade", "VFX_WeaponTip_R", 1.4f); At(a, "Hit_Blade", "VFX_WeaponTip_L", 1.4f); DSShake.Add(0.05f, 0.25f); }
                break;
            case "StepSlash":
                if (evt == "Step") OnGround(a, "Dust_Land", 0.6f, 0f);
                else if (evt == "Hit") At(a, "Hit_Blade", "VFX_WeaponTip_R", 1.2f);
                break;
            case "BladeKickCombo":
                if (evt == "Hit1" || evt == "Hit4") At(a, "Hit_Blade", "VFX_WeaponTip_R", 1f);
                else if (evt == "Hit2") At(a, "Hit_Blade", "VFX_WeaponTip_L", 1f);
                else if (evt == "Hit3") { At(a, "Hit_Lightning", "VFX_Foot_R", 1f); DSShake.Add(0.04f, 0.2f); }
                else if (evt == "Hit5") { At(a, "Hit_Lightning", "VFX_Foot_L", 1.2f); DSShake.Add(0.05f, 0.25f); }
                break;
            case "SpinningKicks":
                if (evt == "Hit1") At(a, "Hit_Lightning", "VFX_Foot_R", 1.2f);
                else if (evt == "Hit2") { At(a, "Hit_Lightning", "VFX_Foot_L", 1.5f); OnGround(a, "Dust_Land", 0.8f, 0f); DSShake.Add(0.05f, 0.25f); }
                break;
            case "PerilousSweep":
                if (evt == "Telegraph") At(a, "Warning_Flash", "VFX_Head", 1.2f);
                else if (evt == "Hit") { At(a, "Hit_Lightning", "VFX_Foot_R", 1.4f); OnGround(a, "Dust_Land", 0.9f, 0.5f); DSShake.Add(0.06f, 0.3f); }
                break;
            case "PerilousThrust":
                if (evt == "Telegraph") At(a, "Warning_Flash", "VFX_Head", 1.2f);
                else if (evt == "Lunge") OnGround(a, "Dust_Land", 0.7f, 0f);
                else if (evt == "Hit") { At(a, "Hit_Blade", "VFX_WeaponTip_R", 1.7f); DSShake.Add(0.06f, 0.3f); }
                break;
            case "ButterflyLeap":
            case "DiveStrike":
            case "DiveKick":
            case "WireDiveStrike":
            case "WireDiveKick":
                if (evt == "TakeOff" && !clip.StartsWith("Wire")) OnGround(a, "Dust_Land", 0.8f, 0f);
                else if (evt == "Hit")
                {
                    if (clip.EndsWith("Kick")) At(a, "Hit_Lightning", "VFX_Foot_R", 1.5f);
                    else At(a, "Hit_Blade", "VFX_WeaponTip_R", 1.5f);
                    DSShake.Add(0.07f, 0.3f);
                }
                else if (evt == "Land")
                {
                    OnGround(a, "Dust_Land", 1.2f, 0.3f);
                    Thorns(a, 1.3f, 0.3f);
                }
                break;
            case "WireLeap":
                if (evt == "TakeOff") OnGround(a, "Dust_Land", 0.7f, 0f);
                break;
        }
    }

    static void Cinder(DSEnemyActor a, string clip, string evt, float sc)
    {
        Camera cam = Camera.main;
        switch (clip)
        {
            case "FireBreath":
                if (evt == "BreathStart")
                {
                    GameObject g = DSFx.Attach("FireBreath", a.Bone("VFX_Mouth"), sc, true);
                    if (g != null)
                    {
                        var f = g.GetComponent<DSFollow>();
                        f.sweepFrom = -3.5f; f.sweepTo = 3.5f; f.sweepSeconds = 1.25f;
                    }
                    a.SetLive("breath", g);
                    DSScreenFx.Tint(new Color(1f, 0.42f, 0.32f), 0.5f, 0.35f, 0.85f, 0.7f);
                    DSFx.CameraLight(new Color(1f, 0.5f, 0.25f), 4f, 11f, 2f);
                    DSShake.Add(0.03f, 1.5f);
                    if (cam != null)
                        a.SetLive("breathScreen", DSFx.Spawn("Flame_Screen", cam.transform.position + cam.transform.forward * 1.5f, cam.transform.rotation, 1f, cam.transform));
                }
                else if (evt == "BreathEnd") a.StopAllLive();
                break;
            case "FireTornado":
                if (evt == "TornadoCharge")
                {
                    At(a, "Embers_Charge", "VFX_Hand_L", 1f);
                    At(a, "Embers_Charge", "VFX_Hand_R", 1f);
                }
                else if (evt == "TornadoSpawn")
                {
                    Vector3 toPlayer = a.FlatDirectionTo(CamPos);
                    float dist = Vector3.Distance(new Vector3(CamPos.x, 0f, CamPos.z), a.transform.position);
                    Vector3 p = Ground(a.transform.position + toPlayer * Mathf.Min(4.5f, dist * 0.6f));
                    GameObject g = DSFx.Spawn("FireTornado", p, Quaternion.identity, 1.3f);
                    DSFx.StopAfter(g, 4.2f);
                    DSFx.CameraLight(new Color(1f, 0.5f, 0.2f), 3.5f, 10f, 3.5f);
                    DSScreenFx.Tint(new Color(1f, 0.5f, 0.2f), 0.18f, 0.5f, 2.5f, 1.0f);
                    DSShake.Add(0.05f, 2f);
                }
                break;
            case "FireSwordCombo":
                if (evt == "SwordForm")
                {
                    a.SetLive("sword", DSFx.Attach("FireSword", a.Bone("VFX_FireSword_R"), 1f));
                    At(a, "Hit_Fire", "VFX_Hand_R", 0.7f);
                }
                else if (evt.StartsWith("Hit"))
                {
                    Transform s = a.Bone("VFX_FireSword_R");
                    Vector3 p = s.position + s.up * 0.9f;
                    DSFx.Spawn("Hit_Fire", p, Toward(p), 1.5f);
                    DSFx.CameraLight(new Color(1f, 0.5f, 0.2f), 3f, 8f, 0.3f);
                    DSShake.Add(0.05f, 0.25f);
                }
                else if (evt == "SwordVanish")
                {
                    At(a, "Hit_Fire", "VFX_FireSword_R", 1f);
                    a.StopAllLive();
                }
                break;
        }
    }

    static void Archer(DSEnemyActor a, string clip, string evt, float sc)
    {
        if (clip == "ArrowShoot" && evt == "Release")
        {
            Transform tip = a.Bone("VFX_WeaponTip_L");
            Vector3 target = CamPos + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.35f, 0.15f), 0f);
            GameObject g = DSFx.Spawn("Arrow_Red", tip.position, Quaternion.LookRotation(target - tip.position), 1f);
            if (g != null)
            {
                var pr = g.GetComponent<DSProjectile>();
                if (pr != null) { pr.target = target; pr.speed = 38f; }
            }
            DSFx.Spawn("Ring_Burst", tip.position, Toward(tip.position), 0.5f);
        }
        else if (clip == "BowMelee" && evt == "Hit")
        {
            At(a, "Hit_Blade", "VFX_WeaponTip_L", 1f);
        }
    }

    static void Caster(DSEnemyActor a, string clip, string evt, float sc)
    {
        Vector3 target = CamPos + Vector3.down * 0.25f;
        switch (clip)
        {
            case "TeleportStart":
                if (evt == "TeleportCharge") At(a, "Teleport_Purple", "VFX_Chest", 1f);
                else if (evt == "Vanish")
                {
                    At(a, "Teleport_Purple", "VFX_Chest", 2f);
                    a.SetMeshVisible(false);
                }
                break;
            case "TeleportEnd":
                if (evt == "Appear")
                {
                    a.SetMeshVisible(true);
                    At(a, "Teleport_Purple", "VFX_Chest", 2f);
                }
                else if (evt == "Land") OnGround(a, "Ring_Burst", 1.2f, 0f);
                break;
            case "StaffLightRay":
                if (evt == "RayStart")
                {
                    Transform orb = a.Bone("VFX_StaffOrb");
                    GameObject g = DSFx.Spawn("Beam_Purple", orb.position, Quaternion.identity);
                    if (g != null)
                    {
                        var b = g.GetComponent<DSBeam>();
                        b.fromT = orb; b.toP = target; b.width = 0.6f; b.life = 1.1f;
                    }
                    a.SetLive("orb", DSFx.Attach("Orb_Glow", orb, 1.2f));
                    DSFx.CameraLight(new Color(0.7f, 0.4f, 1f), 3f, 8f, 1.2f);
                    DSScreenFx.Tint(new Color(0.75f, 0.5f, 1f), 0.2f, 0.15f, 0.7f, 0.5f);
                    DSShake.Add(0.025f, 1.0f);
                }
                else if (evt == "RayEnd") a.StopAllLive();
                break;
            case "HaloBarrage":
                if (evt.StartsWith("Ray") && evt != "RaysEnd")
                {
                    int n;
                    if (!int.TryParse(evt.Substring(3), out n)) n = 1;
                    Transform ring = a.Bone("VFX_HaloRing_" + n);
                    Vector3 t = target + new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(-0.6f, 0.8f), Random.Range(0f, 0.5f));
                    GameObject g = DSFx.Spawn("Beam_Purple", ring.position, Quaternion.identity);
                    if (g != null)
                    {
                        var b = g.GetComponent<DSBeam>();
                        b.fromT = ring; b.toP = t; b.width = 0.5f; b.life = 0.5f;
                    }
                    DSFx.Spawn("Ring_Burst", ring.position, Toward(ring.position), 0.9f);
                    DSFx.Spawn("Ring_Burst", t, Toward(t), 0.7f);
                    DSFx.CameraLight(new Color(0.7f, 0.4f, 1f), 2.5f, 7f, 0.25f);
                    DSShake.Add(0.03f, 0.2f);
                }
                break;
            case "HaloRain":
                if (evt == "HaloTilted")
                {
                    a.SetLive("halo", DSFx.Attach("Orb_Glow", a.Bone("VFX_Halo"), 3f));
                    At(a, "Ring_Burst", "VFX_Halo", 3f);
                }
                else if (evt.StartsWith("RaysUp"))
                {
                    Vector3 s = a.Bone("VFX_Halo").position;
                    DSFx.Beam("Beam_Purple", s, s + Vector3.up * 30f, 1.1f, 0.8f);
                    At(a, "Ring_Burst", "VFX_Halo", 3f);
                    DSFx.CameraLight(new Color(0.7f, 0.4f, 1f), 2f, 8f, 0.3f);
                }
                else if (evt == "RaysFall")
                {
                    a.StopAllLive();
                    Vector3 fwd = new Vector3(0f, 0f, 1f);
                    for (int i = 0; i < 6; i++)
                    {
                        Vector3 p = new Vector3(CamPos.x, 0f, CamPos.z) + fwd * Random.Range(2.5f, 7f) + Vector3.right * Random.Range(-4f, 4f);
                        DSFx.Beam("Beam_Purple", p, p + Vector3.up * 40f, 1.5f, 0.95f);
                        DSFx.Spawn("Pillar_Burst", p, Quaternion.identity, 1.3f);
                    }
                    DSFx.CameraLight(new Color(0.75f, 0.45f, 1f), 5f, 14f, 0.9f);
                    DSScreenFx.Tint(new Color(0.8f, 0.6f, 1f), 0.4f, 0.05f, 0.1f, 0.8f);
                    DSShake.Add(0.1f, 0.8f);
                }
                break;
        }
    }
}
