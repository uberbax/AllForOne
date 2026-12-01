using System.Collections;
using System.Collections.Generic;
using DamageNumbersPro;
using UnityEngine;

public class XDdmgTrack : ComponentBehavior
{
    public static float scaleMult = 1;
    // Start is called before the first frame update
    private RObj mon;

    private float prevHp = -1;

    private Transform head;

    private const float DamageBurstWindow = .55f;
    private const float DamageSpreadStep = 12f;
    private const float DamageSpawnSpacing = .22f;
    private const int DamageSpreadPaths = 5;
    private float lastDamageNumberAt = float.NegativeInfinity;
    private int damageNumberInBurst;
    
    //
    private bool trackMana = true;
    private bool trackShield = true;
    
    private float prevMp = -1;
    private float prevShld = -1;
    
    internal void Bind(RObj owner)
    {
        if (mon == owner && mon != null) return;
        mon = owner;
        lastDamageNumberAt = float.NegativeInfinity;
        damageNumberInBurst = 0;
        head = null;
        if (mon != null && mon.visuals.TryGetValue("vis_main", out var visual) && visual != null)
            head = visual.transform.Find("head");
    }

    private void Start()
    {
        if (mon != null) return; // An event may arrive before Start.
        var holder = GetComponentInParent<ObjHolder>();
        if (holder != null) Bind(holder.obj);
    }

    public void AfterSet(string par)
    {

        if (pars.ContainsKey("mana"))
            trackMana = false;

    }

    private DamageNumber SpawnDamageNumber(Vector3 where, float damage, Vector3 direction)
    {
        var prefab = UtilsControl.Instance.prefab;
        float now = prefab.unscaledTime ? Time.unscaledTime : Time.time;
        damageNumberInBurst = now - lastDamageNumberAt <= DamageBurstWindow
            ? (damageNumberInBurst + 1) % DamageSpreadPaths
            : 0;
        lastDamageNumberAt = now;

        var motion = prefab.lerpSettings;
        bool directed = direction.sqrMagnitude > .0001f;
        if (prefab.enableLerp && (directed || damageNumberInBurst != 0))
        {
            var camera = Camera.main;
            var right = camera != null ? camera.transform.right : prefab.GetFreshRightVector();
            float offset = directed ? Vector3.Dot(direction.normalized, right) * .55f : 0f;
            if (damageNumberInBurst != 0)
            {
                // Use both sides of the original path before widening the fan.
                int side = damageNumberInBurst % 2 == 0 ? 1 : -1;
                int lane = side * ((damageNumberInBurst + 1) / 2);
                where += right * (lane * DamageSpawnSpacing);
                float spread = lane * DamageSpreadStep;
                float rise = Mathf.Max(.1f, (motion.minY + motion.maxY) * .5f);
                float angle = Mathf.Atan2(offset, rise) + spread * Mathf.Deg2Rad;
                offset = Mathf.Tan(angle) * rise;
                motion.minY = motion.maxY = rise;
            }
            motion.minX = motion.maxX = offset;
            motion.randomFlip = false;
        }
        var number = prefab.Spawn(where, damage);
        number.lerpSettings = motion;
        return number;
    }

    // Called by parameter mutations; no per-frame polling.
    public void Changed(float hpDlt, float manaDlt, float shldDlt, float msgDlt, Vector3 damageDirection = default)
    {
        if (mon == null)
        {
            var holder = GetComponentInParent<ObjHolder>();
            if (holder != null) Bind(holder.obj);
            if (mon == null) return;
        }


        Vector3 where = transform.position;
        if (head != null)
            where = head.position;
        
        if (msgDlt > 0)
        {
            mon.SetPar("show_message", 0);
            DamageNumber newDamageNumber = UtilsControl.Instance.prefabPhrase.Spawn(where);
        }

        if (hpDlt != 0)
        {
            var dlt = hpDlt;
            if (dlt < 0)
            {
                DamageNumber newDamageNumber = SpawnDamageNumber(where, dlt, damageDirection);

                if (mon.GetPar("was_crit") > 0)
                {
                    newDamageNumber.SetScale(2);
                    newDamageNumber.enableRightText = true;
                    newDamageNumber.rightText = "!";
                    mon.SetPar("was_crit", 0);
                }
                
                newDamageNumber.gameObject.transform.localScale *= scaleMult;
            }
            else
            {
                DamageNumber newDamageNumber = UtilsControl.Instance.prefabPos.Spawn(where, dlt);
                //newDamageNumber.SetColor(Color.green);
                
                if (mon.GetPar("was_crit") > 0)
                {
                    newDamageNumber.SetScale(2);
                    newDamageNumber.enableRightText = true;
                    newDamageNumber.rightText = "!";
                    mon.SetPar("was_crit", 0);
                }
                
                newDamageNumber.gameObject.transform.localScale *= scaleMult;

            }
        }
        
        //

        if (trackMana)
        {
            if (manaDlt != 0)
            {
                var dlt = manaDlt;
                DamageNumber newDamageNumber = UtilsControl.Instance.prefabMana.Spawn(where, dlt);

            }
        }
        
        //
        
        if (shldDlt != 0)
        {
            var dlt = shldDlt;
            DamageNumber newDamageNumber = UtilsControl.Instance.prefabWard.Spawn(where, dlt);

        }
        
        //prevShld = cs;
        
        
    }
}
