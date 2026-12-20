using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using UnityEngine;
using static WKRebarGun.MainCode;

namespace WKRebarGun
{
    public class EvilKillThePlayer : MonoBehaviour
    {
        FXManager.FXData data;
        float t = 0;
        public void Start()
        {
            data = new();
            data.affectColor = true;
            data.affectHSV = true;
            data.hsv = new(0, 2f, 1);
            data.worldTint = new(1, 0.2f, 0.2f, 1);
            data.invert = 0.1f;
            data.screenWarp = new(0.25f, 0.25f, 0.25f, 0.25f);
            data.worldWarp = new(0.5f, 0.5f, 0.5f, 0.5f);
            InvokeRepeating("Damage", 0, 0.2f);
            player.SetPlayerRotation(player.GetCameraTargetRotation().eulerAngles + UnityEngine.Random.insideUnitSphere * 45f * Time.deltaTime);
        }
        public void LateUpdate()
        {
            player.SetPlayerRotation(player.GetCameraTargetRotation().eulerAngles + UnityEngine.Random.insideUnitSphere * 45f * Time.deltaTime);
            player.SetCrouched(true);
            t += Time.deltaTime;
            FXManager.FXZoneStore store = new();
            store.blend = Mathf.Min(t/2f, 1f);
            store.priority = 16;
            store.data = data;
            FXManager.fxZones.Enqueue(store, 16);
        }

        public void Damage()
        {
            Damageable.DamageInfo info = new();
            info.position = player.transform.position;
            info.force = new();
            info.type = "bleed";
            info.amount = 0.5f;
            player.Damage(info);
        }
    }
}
