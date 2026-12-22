using UnityEngine;

namespace HotelPlay
{
    public sealed class HotelCast : ScriptableObject
    {
        public Transform shadowSource;
        public Mesh snowball, snowBoss, cat;
        public Mesh orderCase, present;
        public Mesh[] busProps;
        public Mesh trashBag, trashTowel, trashBox, recycler, travelBag;
        public Material propPalette;
        public GameObject female;
        public GameObject manager, cleaner, clerk, banknote, car, sign, vip;
        public Texture2D driveMap, packPage, gemPage, vipPage, noAdsPage;
        public UnityEngine.Video.VideoClip introMovie;
        public Texture2D vipPopup, gem, noAdsIcon, candy;
        public RemoteData economy;
        public Mesh paper, carpet, luggage;
        public Texture2D luggageIcon, luggagePopup, parkingIcon;
        public Material carpetMaterial;
        public Texture2D carpetIcon, carpetPopup;
        public AnimationClip sleep,typing;
        public RuntimeAnimatorController playerMotion,guestMotion,cleanerMotion,supplierMotion,deskMotion;
        public GameObject[] visitors;
        public AnimationClip idle, run, walk, clean;
        public Font font;
        public AudioClip coin, finish, unlock;
        public Shader ground;
        public AudioClip music;
        public Texture2D[] roomPreviews, hotelTextures, hotelIcons, wishIcons;
        public Texture2D hudAtlas, moneyBag, expand, bike, pony, vehicle, wallpaper, space;
        public Material[] hotelSurfaces;
        public Mesh[] transports;
        public Material transportMaterial;
        public Texture2D starBorder, star, bank, gear, symbols, rollIcon, staffIcon, speedIcon, roomIcon, upgradeIcon, wcIcon, soundIcon, musicIcon, suitcase;
    }
}
