using static WKRebarGun.MainCode;
using UnityEngine;

namespace WKRebarGun
{
    public class RebarAmmoSpriteController : MonoBehaviour
    {
        public SpriteRenderer spriteRef;

        public SpriteRenderer sprite;

        string lastSprite;

        public void OnEnable()
        {
            if(spriteRef) spriteRef.enabled = false;
            lastSprite = "";
        }

        public void Update()
        {
            if (lastSprite == spriteRef.sprite.name) return;
            lastSprite = spriteRef.sprite.name;
            Sprite sprite = null;
            switch (spriteRef.sprite.name.Replace("FlaregunAmoSpin_", "").ToLower())
            {
                case "0":
                    sprite = FetchFromBundle<Sprite>("Sprites/Item_Hands_Flaregun_Ammo_0.png");
                    break;
                case "2":
                    sprite = FetchFromBundle<Sprite>("Sprites/Item_Hands_Flaregun_Ammo_1.png");
                    break;
            }
            this.sprite.sprite = sprite;
        }
    }
}
