using UnityEngine;

namespace MamieCuisine.Data
{
    /// <summary>
    /// Centralized sprite configuration for the Map UI theme.
    /// Assign all sprites in the Inspector. Referenced by MapNodeUI,
    /// CoteIvoireMapUI, and LevelInfoPopupUI at runtime.
    /// </summary>
    [CreateAssetMenu(fileName = "MapSpriteConfig", menuName = "Mamie Cuisine/Map Sprite Config")]
    public class MapSpriteConfig : ScriptableObject
    {
        [Header("Background")]
        public Sprite bgPageWarm;
        public Sprite bgGradientTop;
        public Sprite cornerFoldSubtle;
        public Sprite zoneDividerModern;
        public Sprite zoneAccentLine;
        public Sprite zoneAccentDots;

        [Header("Node Cards")]
        public Sprite nodeCardUnlocked;
        public Sprite nodeCardLocked;
        public Sprite nodeCardCurrentGlow;
        public Sprite nodePhotoMask;

        [Header("Stars")]
        public Sprite starFilled;
        public Sprite starEmpty;

        [Header("Node Badges & Stamps")]
        public Sprite badgeLevelNumber;
        public Sprite stampCheck;
        public Sprite stampGold;

        [Header("Decorations")]
        public Sprite decoPiment;
        public Sprite decoPlantain;
        public Sprite decoAttieke;
        public Sprite decoLeaf;
        public Sprite mamieMiniHappy;

        [Header("FX")]
        public Sprite particleSpark;
        public Sprite confettiCircle;
        public Sprite badgeNew;
        public Sprite progressRing;
        public Sprite pathDot;
        public Sprite pathDotDone;

        [Header("Nav Bar")]
        public Sprite navbarBg;
        public Sprite iconRecettes;
        public Sprite iconBoutique;
        public Sprite iconBonus;
        public Sprite iconEvents;
        public Sprite navIndicator;
        public Sprite navBadge;

        [Header("Header")]
        public Sprite headerBg;
        public Sprite iconCauris;
        public Sprite counterPillBg;
        public Sprite iconHeart;
        public Sprite iconSettings;

        [Header("Popup")]
        public Sprite popupBg;
        public Sprite btnPlay;
        public Sprite btnClose;
        public Sprite backdrop;

        [Header("Social")]
        public Sprite btnShare;
        public Sprite shareCardBg;
        public Sprite avatarDefault;
    }
}
