using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using static WKRebarGun.MainCode;

namespace WKRebarGun
{
    public class BarnacleHandBarnacle : MonoBehaviour
    {
        public static BarnacleHandBarnacle instance;

        public bool canHit;

        public Image interact;

        public Image interactRef;

        public int repeatGrapples;

        public int tries = 0;

        public float 
            _maxStamina = 6f, 
            _staminaRecoveryRate = 0.5f, 
            _minimumRecoveryStamina = -1f, 
            _grappleForce = 3f, 
            _jumpStaminaDrain = 1f, 
            _grappleDistance = 10f;
        Vector3 grappleForceMult = new (0.1f, 1f, 0.1f);

        public float setStamina = -1f;

        public Transform grappleObject;

        public Vector3 relativePosition;

        public HandItem_GrapplingHook barnacle
        {
            get
            {
                return _barnacle;
            }
            set
            {
                value.curStamina = setStamina <= -1f ? maxStamina : setStamina;
                value.maxStamina = maxStamina;
                value.staminaRecoveryRate = staminaRecoveryRate;
                value.minimumRecoveryStamina = minimumRecoveryStamina;
                value.grappleForce = grappleForce;
                value.jumpStaminaDrain = jumpStaminaDrain;
                value.grappleDistance = grappleDistance;
                value.grappleForceMult = grappleForceMult;
                _barnacle = value;
            }
        }
        private HandItem_GrapplingHook _barnacle;

        public float getbuff(string id, float def = 0f, float defDivide = 0f)
        {
            if (!id.ToLower().Contains("divide"))
                return (player.curBuffs.GetBuff(id) > def ? player.curBuffs.GetBuff(id) * 0.5f : player.curBuffs.GetBuff(id));
            else
                return (player.curBuffs.GetBuff(id) >= defDivide ? player.curBuffs.GetBuff(id) : Mathf.Lerp(defDivide, player.curBuffs.GetBuff(id), 0.5f));
        }

        public float maxStamina
        {
            get
            {
                return _maxStamina *
                (
                    (
                        (1f + getbuff("addStamina"))
                        /
                        (1f + getbuff("divideStamina"))
                    )
                    *
                    (
                        1f + getbuff("addGripStrength")
                    )
                    / 
                    (
                        1f + getbuff("limitGripStrength")
                    )
                );
            }
        }
        public float staminaRecoveryRate
        {
            get
            {
                return _staminaRecoveryRate * (1f + getbuff("addStaminaRegen")) * (1f + getbuff("addGripStrength"));
            }
        }
        public float minimumRecoveryStamina
        {
            get
            {
                return _minimumRecoveryStamina;
            }
        }
        public float grappleForce
        {
            get
            {
                return _grappleForce;// * (1f + getbuff("addClimb")) / (1f + getbuff("addSlow"));
            }
        }
        public float jumpStaminaDrain
        {
            get
            {
                return _jumpStaminaDrain / (1f + getbuff("addGripStrength")) / (1f+getbuff("divideJumpStrain"));
            }
        }
        public float grappleDistance
        {
            get
            {
                return _grappleDistance;// * (1f + getbuff("addReach") + getbuff("addReach", 0));
            }
        }

        public void Awake()
        {
            instance = this;
        }

        public void Update()
        {
            if (barnacle == null) return;
            barnacle.maxStamina = maxStamina;
            barnacle.staminaRecoveryRate = staminaRecoveryRate;
            barnacle.minimumRecoveryStamina = minimumRecoveryStamina;
            barnacle.grappleForce = grappleForce;
            barnacle.jumpStaminaDrain = jumpStaminaDrain;
            barnacle.grappleDistance = grappleDistance;
            barnacle.grappleForceMult = grappleForceMult;

            interact.gameObject.SetActive(canHit);
            interact.sprite = interactRef.sprite;
            interact.color = interactRef.color;
            interact.transform.localScale = interactRef.transform.localScale;

            if (player.IsGrounded(true) || player.IsHanging())
            {
                repeatGrapples = 0;
            }
        }
    }
}
