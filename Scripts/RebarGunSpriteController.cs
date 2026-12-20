using static WKRebarGun.MainCode;
using UnityEngine;
using static UnityEngine.ParticleSystem;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine.UIElements;

namespace WKRebarGun
{
    public class RebarGunSpriteController : MonoBehaviour
    {
        public SpriteRenderer spriteRef;

        public SpriteRenderer sprite;

        string lastSprite;

        public void Start()
        {
            string comment = "This makes it disable scores ONLY if the gun is picked up. I don't really think it's that much of an issue to have scores enabled if the player never picks up the gun, because if they don't pick it up it's pretty much the same as if the gun mod isn't even installed.";
            if (CL_GameManager.gMan)
                CL_GameManager.gMan.allowScores = false;
        }

        public void OnEnable()
        {
            if(spriteRef) spriteRef.enabled = false;
            lastSprite = "";

/*            GetComponentInParent<UT_EventController>().events[0].playEvents = new();
            GetComponentInParent<UT_EventController>().events[0].playEvents.AddListener(this.PlayFireParticles);*/
        }
        bool recoiled = false;
        public void Update()
        {
            if (lastSprite == spriteRef.sprite.name) return;
            lastSprite = spriteRef.sprite.name;
            Sprite sprite = null;
            recoiled = false;
            firePart.transform.localPosition = new Vector3(0.427f, 0.654f, 0.4908f);
            switch (spriteRef.sprite.name.Replace("Flaregun_", "").ToLower())
            {
                case "cocked":
                    sprite = FetchFromBundle<Sprite>("Sprites/1.png");
                    break;
                case "idle_cocked":
                    sprite = FetchFromBundle<Sprite>("Sprites/4.png");
                    recoiled = true;
                    break;
                case "idle_uncocked":
                    sprite = FetchFromBundle<Sprite>("Sprites/3.png");
                    recoiled = true;
                    break;
                case "recoil":
                    sprite = FetchFromBundle<Sprite>("Sprites/2.png");
                    firePart.transform.localPosition = new Vector3(0.0321f, 1.0605f, 0.2912f);
                    break;
                case "uncocked":
                    sprite = FetchFromBundle<Sprite>("Sprites/1.png");
                    break;
            }
            transform.localPosition = recoiled ? new Vector3(0.4468f, 0.2759f, 0) : new Vector3(0.3741f, 0.2759f, 0); //0.4468 0.2759 0
            transform.localEulerAngles = recoiled ? new Vector3(0, 0, 30.2798f) : new Vector3(0, 0, 5.2724f); //0 0 30.2798
            this.sprite.sprite = sprite;
        }

        public ParticleSystem firePart, firePart2;
        public GameObject bulletPart, hitPart;

        LayerMask lm
        {
            get
            {
                if (_lm == 0 || _lm == default(LayerMask))
                {
                    var shoot = CL_AssetManager.GetItemObjectPrefab("Item_Rebar").itemData.handItemAsset as HandItem_Shoot;
                    var obj = shoot.projectile;
                    var projectile = obj.GetComponent<Projectile>();
                    _lm = projectile.hitMask; //LayerMask.NameToLayer("Default") | LayerMask.NameToLayer("Interactable") | LayerMask.NameToLayer("World") | LayerMask.NameToLayer("Creature") | LayerMask.NameToLayer("CreaturePassthrough") | LayerMask.NameToLayer("Platform");
                }
                return _lm;
            }
        }

        LayerMask _lm;

        LayerMask lm2
        {
            get
            {
                if (_lm2 == 0 || _lm2 == default(LayerMask))
                {
                    _lm2 = LayerMask.NameToLayer("Default") | LayerMask.NameToLayer("World") | LayerMask.NameToLayer("Platform");
                }
                return _lm2;
            }
        }

        LayerMask _lm2;

        public List<AudioClip> hitWeakSpotSounds, hitDamageSounds, hitKillSounds;

        public float hitDamageSoundSpacial = 1;

        public List<GameObject> hitObjects = new();

        public void PlayFireParticles(Vector3 position, Vector3 forward)
        {
            foreach (ParticleSystem system in firePart.GetComponentsInChildren<ParticleSystem>())
            {
                system.Play();
            }
            firePart.Play();
            firePart2.Play();
            GameObject bullet = Instantiate(bulletPart.gameObject, firePart.transform.position, Quaternion.identity);
            bullet.transform.forward = forward;
            Destroy(bullet, 3f);
            hitObjects = new();
            if (Physics.Raycast(position, forward, out RaycastHit hit, 32768f, lm2))
            {
                HitInteraction(hit);
            }
        }

        public void HitInteraction(RaycastHit hit)
        {
            if (hitObjects.Contains(hit.transform.gameObject)) return;
            hitObjects.Add(hit.transform.gameObject);
            Debug.Log($"Hit {hit.transform}");
            DEN_Teeth teeth = null;
            DEN_Teeth_Animator teetha = null;
            if (!hit.transform.TryGetComponent<DEN_Teeth_Animator>(out teetha))
                if (hit.transform.GetComponentInParent<DEN_Teeth_Animator>() != null)
                {
                    teetha = hit.transform.GetComponentInParent<DEN_Teeth_Animator>();
                }
            if (teetha) teeth = teetha.teeth;
            if(teeth)
            {
                Damageable.DamageInfo damageInfo = Damageable.DamageInfo.CreateDamageInfo(999999, "flare");
                damageInfo.sourceEntity = ENT_Player.GetGameEntity(ENT_Player.GetPlayer().gameObject);
                damageInfo.position = hit.point;
                teeth.Damage(damageInfo);
            }
        }
    }
}
