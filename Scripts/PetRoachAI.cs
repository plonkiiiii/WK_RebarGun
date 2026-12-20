using DarkMachine.AI;
using Steamworks.Ugc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace WKRebarGun.Scripts
{
    public class PetRoachAI : AIStateComponent
    {
        public override string name
        {
            get
            {
                return "chudroachfuckingpicksupitems";
            }
        }

        AIGameEntity entity;
        Denizen denizen;
        Item_Object carryingItem, entityItem;
        List<Item_Object> allItems = new(), excludeItems = new();
        Item_Object closestItem;
        Item entityItemData;
        int tick = 0;
        float teleportTimer = 0f;
        float exitTime = 0f;
        public override void Initialize(AIGameEntity e, AIStateVariable[] variables, string[] args = null)
        {
            this.entity = e;
            this.entityItem = e.GetComponent<Item_Object>();
            this.entityItemData = this.entityItem.itemData;
            this.entityItem.itemData._OnPickupAction = (Action<Item>)Delegate.Combine(this.entityItem.itemData._OnPickupAction, new Action<Item>(this.StopCarryingItem));
            this.entity.GetComponent<Rigidbody>().excludeLayers |= LayerMask.NameToLayer("Interactable");
            this.entity.GetComponent<Rigidbody>().excludeLayers |= LayerMask.NameToLayer("Interactable No Collide");
            base.Initialize(e, variables, args);
            if (e is Denizen)
            {
                this.denizen = (Denizen)e;
            }
        }
        public override void Enter(AIGameEntity e, string[] args)
        {
            base.Enter(e, args);
            teleportTimer = 0f;
        }
        public override void Exit(AIGameEntity e, string[] args = null)
        {
            base.Exit(e, args);
            exitTime = Time.time;
        }
        public override void Execute(AIGameEntity e, string[] args = null)
        {
            base.Execute(e, args);
            if (e.transform.parent != null) e.transform.parent = null;
            teleportTimer += Time.deltaTime;
            MainCode.carryCooldown -= Time.deltaTime;
            if (MainCode.carryCooldown > 0f)
            {
                e.SetNavigationTargetPosition(ENT_Player.GetPlayer().camTransform.position);
                if (teleportTimer > 30f)
                {
                    e.transform.position = Vector3.Lerp(e.transform.position, ENT_Player.GetPlayer().camTransform.position, 0.9f);
                    teleportTimer = 0f;
                }
                return;
            }
            if (carryingItem != null)
            {
                if(excludeItems.Contains(carryingItem)) { carryingItem = null; return; }
                if(Inventory.instance.GetItems().Contains(carryingItem.itemData)) { carryingItem = null; return; }
                if(carryingItem == entityItem) { carryingItem = null; return; }
                e.SetNavigationTargetPosition(ENT_Player.GetPlayer().camTransform.position);
                carryingItem.transform.position = e.transform.position - e.transform.up*0.25f;
                carryingItem.transform.forward = e.transform.forward;
                if (teleportTimer > 30f)
                {
                    e.transform.position = Vector3.Lerp(e.transform.position, ENT_Player.GetPlayer().camTransform.position, 0.9f);
                    teleportTimer = 0f;
                }
            }
            else
            {
                if (tick % 10 == 0 || (allItems == null || allItems.Count == 0) || closestItem == null)
                {
                    allItems = new();
                    foreach (Item_Object item in GameObject.FindObjectsOfType<Item_Object>())
                    {
                        if (item == entityItem) continue;
                        if (Inventory.instance.GetItems().Contains(item.itemData)) continue;
                        if (excludeItems.Contains(item)) continue;
                        if (!e.sight.CanSeeToPosition(item.transform.position)) continue;
                        if (!item.gameObject.activeSelf || !item.gameObject.activeInHierarchy) continue;
                        allItems.Add(item);
                    }
                    float distance = 999f;
                    foreach (Item_Object item in allItems)
                    {
                        var dist = Vector3.Distance(e.sight.eyeObject.position, item.transform.position);
                        if (dist < distance)
                        {
                            distance = dist;
                            closestItem = item;
                        }
                    }
                }
                tick++;
                if (closestItem == null) return;
                if (CL_GameManager.gMan)
                {
                    CL_GameManager.gMan.allowScores = false;
                }
                e.SetNavigationTargetPosition(closestItem.transform.position);
                if (teleportTimer > 30f)
                {
                    e.transform.position = Vector3.Lerp(e.transform.position, closestItem.transform.position, 0.9f);
                    teleportTimer = 0f;
                }
                if (Vector3.Distance(e.sight.eyeObject.position, closestItem.transform.position) < 2f)
                {
                    teleportTimer = 0f;
                    carryingItem = closestItem;
                    carryingItem.itemData._OnPickupAction = (Action<Item>)Delegate.Combine(carryingItem.itemData._OnPickupAction, new Action<Item>(this.StopCarryingItem));
                    if (carryingItem.TryGetComponent<Rigidbody>(out Rigidbody rb))
                    {
                        rb.isKinematic = true;
                    }
                }
            }
        }

        public void StopCarryingItem(Item item)
        {
            excludeItems.Add(item.GetDropObject(false));
            if (item != this.entityItemData)
            {
                if (item.GetDropObject(false) == null) return;
                if (item.GetDropObject(false) != carryingItem) return;
            }
            if (!carryingItem) return;
            if (carryingItem && carryingItem.TryGetComponent<Rigidbody>(out Rigidbody rb))
            {
                rb.isKinematic = false;
            }
            foreach (Collider c in carryingItem.GetComponentsInChildren<Collider>(true))
            {
                c.enabled = true;
            }
            excludeItems.Add(carryingItem);
            MainCode.carryCooldown = 10f;
            teleportTimer = 0f;
            carryingItem = null;
        }
    }
}
