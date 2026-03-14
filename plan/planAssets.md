# Plan Assets - Mamie Cuisine
**Document exhaustif de tous les assets visuels a creer**
**Version :** 1.0 | **Date :** Mars 2026
**Contraintes :** APK < 80 Mo | RAM < 300 Mo | 30 FPS Tecno Spark 10

---

## Conventions generales

### Formats autorises
| Usage | Format | Raison |
|-------|--------|--------|
| Sprites UI, tuiles, icones | **PNG-24 avec alpha** | Transparence propre, sans artefact |
| Backgrounds sans alpha | **JPG Q85** | Compression aggressive, pas de transparence |
| Particle sprites | **PNG-24 avec alpha** | Necessite alpha pour fade |
| Fonts | **TTF ou OTF** → convertir en **TMP SDF** | Rendu vectoriel a toutes tailles |
| Spritesheets animation | **PNG-24** | Transparence + qualite |
| Textures shader (noise, gradient) | **PNG-8 ou PNG-24 niveaux de gris** | Pas besoin couleur |
| Live2D | **PNG-32** 2048x2048 | Format impose par le SDK |

### Regle d'or : Puissances de 2
Toutes les textures doivent etre en puissances de 2 pour le batching GPU :
`32 / 64 / 128 / 256 / 512 / 1024 / 2048`

### Compression Unity par plateforme
| Plateforme | Format GPU | Qualite |
|------------|------------|---------|
| Android (Vulkan/OpenGL ES 3.x) | **ETC2 RGBA** | Q50 |
| iOS (Metal) | **ASTC 6x6** | Medium |
| Fallback | RGBA 16-bit | - |
| Backgrounds (pas d'alpha) | **ETC2 RGB** / **ASTC 6x6** | Q60 |

### Espace couleur
- Tous les assets UI/sprites : **sRGB (Gamma)**
- Textures shader (normal maps, noise) : **Linear**
- Ne jamais mixer les deux dans un meme atlas

---

# SECTION 1 - TUILES DE JEU

## 1.1 Ingredients (Market + Kitchen)

> **Principe visuel :** Style illustration flat avec legere ombre portee interne, contour noir 2px, couleurs vives et saturees. Reference : Toon-shading doux. Chaque ingredient doit etre reconnaissable a 64x64px sur un ecran budget.

### Dimensions et export
| Destination | Canvas de travail | Export final | Ratio tile/canvas |
|-------------|------------------|--------------|-------------------|
| Fichier source (Illustrator/Procreate) | **512x512 px** | **256x256 px** PNG-24 | Ingredient occupe 80% du canvas |
| Dans Unity (SpriteRenderer) | - | Max size: 256 | Pixels Per Unit: 100 |

### Liste des 7 ingredients principaux

| # | Nom | Couleur dominante | Notes visuelles |
|---|-----|------------------|-----------------|
| 1 | **Tomate** | Rouge #E63946 | Tomate entiere, feuille verte au sommet, reflet blanc |
| 2 | **Oignon** | Violet #9D4EDD | Oignon brun/violet, couches visibles, tige verte |
| 3 | **Ail** | Creme #F8F0E3 | Tete d'ail complete, contour beige fonce, gousses suggerees |
| 4 | **Poisson** | Bleu-gris #4CC9F0 | Poisson entier vue laterale, ecailles suggerees, oeil noir |
| 5 | **Viande** | Brun rouge #A0522D | Morceau de viande avec os, teinte rosee, grain texture |
| 6 | **Banane Plantain** | Jaune #FFD166 | Banane courbee avec pointe noire, peluche jaune-vert |
| 7 | **Attieke** | Orange doux #F4A261 | Tas d'attieke grenu, forme de dome, grains visibles |

### Etats visuels a exporter pour chaque ingredient
```
ingredient_tomate_normal.png     ← etat de base
ingredient_tomate_selected.png   ← 10% plus lumineux + outline jaune 3px (ou generer via shader)
ingredient_tomate_matched.png    ← version "eclate" (optionnel, peut etre genere VFX)
```
**Recommandation perf :** Ne faire que `_normal`. Les etats `selected` et `matched` sont geres par shaders (OutlinePulse, TileDissolve) pour economiser la memoire.

**Total sprites ingredients :** 7 PNG-24 256x256 = ~7 x 100 Ko ≈ **700 Ko source** → ~200 Ko compresse ETC2

---

## 1.2 Fillers Cuisine (Kitchen uniquement)

> **Principe visuel :** Meme style que les ingredients mais palette plus terne/neutre pour qu'ils soient distinguables comme "obstacles". Pas de couleurs vives.

| Canvas source | Export | Remarque |
|---------------|--------|----------|
| 512x512 px | 256x256 px PNG-24 | Meme specs que ingredients |

| # | Nom | Couleur dominante | Notes visuelles |
|---|-----|------------------|-----------------|
| 1 | **Charbon** | Noir #1A1A2E + reflets | Morceaux de charbon, surface mate avec eclat mineral |
| 2 | **Maggi** | Jaune moutarde #C9A227 | Cube de bouillon Maggi stylise, emballage rouge/jaune |
| 3 | **Piment** | Rouge vif #E63946 | Petit piment rouge, courbure, tige verte courte |
| 4 | **Eau** | Bleu transparent #90E0EF | Goutte d'eau avec reflet, semi-transparent |
| 5 | **Ustensile** | Gris metal #ADB5BD | Cuillere en bois ou louche, vue isometrique |

**Total :** 5 PNG-24 256x256 ≈ **500 Ko source**

---

## 1.3 Tuiles Speciales

> **Principe visuel :** Aspect clairement "puissant" et distinctif. Glow integre dans le sprite. Icone de type power-up avec aura lumineuse. Doit se distinguer immediatement des tuiles normales.

| Canvas source | Export | Couches a exporter |
|---------------|--------|--------------------|
| 512x512 px | **256x256 px** PNG-24 | Base + Glow (2 fichiers) ou base seule + shader |

| # | Nom | Couleur | Description visuelle | Effect en jeu |
|---|-----|---------|---------------------|---------------|
| 1 | **Elan** | Bleu electrique #4895EF | Fleche lumineuse horizontale/verticale, trainees d'energie | Efface une ligne |
| 2 | **Tornade** | Violet #7209B7 | Spirale tourbillonnante, particules aspirees | Efface couleur |
| 3 | **Explosion** | Orange/rouge #F72585 | Etoile explosive avec eclats, onde de choc | 3x3 autour |

**Variantes a exporter :**
```
special_elan_h.png       ← version horizontale
special_elan_v.png       ← version verticale (rotation ou sprite deddie)
special_tornade.png
special_explosion.png
```
**Total :** 4 PNG-24 256x256 ≈ **400 Ko source**

---

## 1.4 Sprite Atlas Tuiles

> Toutes les tuiles packees dans un seul atlas pour 1 draw call.

| Parametre | Valeur |
|-----------|--------|
| Atlas size | **2048x2048** (16 tuiles x 128px = 128x128px par tuile dans l'atlas) |
| Sprite size dans atlas | 128x128px (source 256 downscale) |
| Padding | 4px entre sprites (evite le bleeding) |
| Format | ETC2 RGBA (Android) / ASTC 6x6 (iOS) |
| Mip Maps | **OFF** (sprites 2D, pas besoin) |
| Filter Mode | **Bilinear** |
| Tight Packing | ON |
| Outil | Unity Sprite Atlas (2D Sprite package) |
| **Taille estimee GPU** | ~2 Mo (ETC2) |

**Fichier Unity :** `Assets/_Project/Art/Atlases/TilesAtlas.spriteatlas`

---

# SECTION 2 - INTERFACE UTILISATEUR (UI)

## 2.1 Boutons

> **Principe visuel :** Formes arrondies (border-radius 24px), ombre portee douce, style "3D slab" avec face superieure plus claire. 3 styles, 3 etats chacun.

| Dimension canvas | Export | 9-Slice borders |
|-----------------|--------|-----------------|
| **512x128 px** | **256x64 px** PNG-24 | L:24 R:24 T:24 B:24 |

> Utiliser le **9-slicing** Unity pour etirer les boutons sans distorsion.

### Style Primary (action principale - CTA)
| Etat | Description | Couleurs |
|------|-------------|---------|
| `btn_primary_normal.png` | Face orange, bord bas brun | #F4A261 face / #C47C3B bord |
| `btn_primary_pressed.png` | Face plus sombre, bord reduit | #D4813F face / #A05C1A bord |
| `btn_primary_disabled.png` | Delave, gris | #C0C0C0 face / #909090 bord |

### Style Secondary (action secondaire)
| Etat | Description | Couleurs |
|------|-------------|---------|
| `btn_secondary_normal.png` | Contour orange 3px, fond transparent | Outline #F4A261 / fond #00000040 |
| `btn_secondary_pressed.png` | Fond legere teinte orange | Outline #F4A261 / fond #F4A26130 |
| `btn_secondary_disabled.png` | Contour gris | Outline #909090 |

### Style Danger/Alert
| Etat | Description | Couleurs |
|------|-------------|---------|
| `btn_danger_normal.png` | Rouge chaleureux | #E63946 face / #A01020 bord |
| `btn_danger_pressed.png` | Plus sombre | #C01528 face |
| `btn_danger_disabled.png` | Gris | Standard |

**Total boutons :** 9 PNG-24 256x64 ≈ **50 Ko total**

---

## 2.2 Boutons Circulaires Power-Up

> Boutons ronds en bas de l'ecran de jeu. Style gemme ou capsule.

| Canvas source | Export | Remarque |
|---------------|--------|----------|
| 256x256 px | **128x128 px** PNG-24 | Bord externe + face interne |

| Fichier | Description |
|---------|-------------|
| `btn_powerup_base_normal.png` | Fond circulaire, bord ombre |
| `btn_powerup_base_active.png` | Glow integre, plus lumineux |
| `btn_powerup_base_pressed.png` | Enfonce, plus sombre |
| `btn_powerup_base_disabled.png` | Delave |
| `btn_powerup_cooldown_mask.png` | Masque radial uni blanc (pour le fill cooldown) |

**Icones power-ups (a placer par-dessus la base) :**
```
powerup_elan_icon.png         128x128
powerup_tornade_icon.png      128x128
powerup_explosion_icon.png    128x128
```

**Total :** 8 PNG-24 128x128 ≈ **60 Ko**

---

## 2.3 Icones Generales

> Style flat avec contour 2px, palette wax, fond transparent.

| Taille source | Export | Usage |
|---------------|--------|-------|
| 256x256 px | **96x96 px** PNG-24 | HUD, menus |
| 256x256 px | **64x64 px** PNG-24 | Boutons, listes |
| 512x512 px | **128x128 px** PNG-24 | Ecrans principaux |

### Liste exhaustive des icones

| # | Fichier | Usage | Notes |
|---|---------|-------|-------|
| 1 | `icon_score.png` | HUD score | Etoile ou trophee |
| 2 | `icon_moves.png` | HUD compteur mouvements | Pied / chaussure ou horloge |
| 3 | `icon_cauri.png` | Monnaie cauris | Coquillage cauri stylise, dore |
| 4 | `icon_fire_gauge.png` | Jauge de feu | Flamme simple |
| 5 | `icon_heart_full.png` | Vie pleine | Coeur rouge |
| 6 | `icon_heart_empty.png` | Vie vide | Coeur gris |
| 7 | `icon_star_full.png` | Etoile obtenue | Etoile jaune |
| 8 | `icon_star_empty.png` | Etoile non obtenue | Etoile grise |
| 9 | `icon_star_half.png` | (optionnel) | Demi-etoile |
| 10 | `icon_lock.png` | Niveau verrouille | Cadenas |
| 11 | `icon_play.png` | Jouer | Triangle play |
| 12 | `icon_pause.png` | Pause | Deux barres verticales |
| 13 | `icon_settings.png` | Reglages | Engrenage |
| 14 | `icon_music_on.png` | Musique activee | Note musicale |
| 15 | `icon_music_off.png` | Musique desactivee | Note baree |
| 16 | `icon_sfx_on.png` | SFX actives | Haut-parleur |
| 17 | `icon_sfx_off.png` | SFX desactives | Haut-parleur barre |
| 18 | `icon_vibration_on.png` | Vibrations activees | Telephone qui vibre |
| 19 | `icon_vibration_off.png` | Vibrations desactivees | - |
| 20 | `icon_home.png` | Accueil | Maison |
| 21 | `icon_map.png` | Carte | Carte stylisee |
| 22 | `icon_shop.png` | Boutique | Sac ou panier |
| 23 | `icon_close.png` | Fermer popup | X |
| 24 | `icon_back.png` | Retour | Fleche gauche |
| 25 | `icon_info.png` | Information | i dans cercle |
| 26 | `icon_share.png` | Partager | Fleche de partage |
| 27 | `icon_leaderboard.png` | Classement | Podium |
| 28 | `icon_recipe.png` | Livre de recettes | Livre ouvert |
| 29 | `icon_check.png` | Valider / objectif atteint | Coche |
| 30 | `icon_timer.png` | Chronometre | (si mode chrono existe) |
| 31 | `icon_ad_watch.png` | Regarder pub | Play dans rectangle |
| 32 | `icon_plus.png` | Ajouter / augmenter | + dans cercle |

**Total icones :** 32 PNG-24 96x96 ≈ **160 Ko total**

---

## 2.4 Panneaux et Frames (UI Panels)

> Utiliser le **9-slicing** pour tous les panneaux.

| Canvas source | Export | 9-Slice | Usage |
|---------------|--------|---------|-------|
| 512x512 px | **256x256 px** PNG-24 | 32px tous cotes | Panel popup |
| 512x256 px | **256x128 px** PNG-24 | 24px tous cotes | Panel HUD horizontal |
| 256x512 px | **128x256 px** PNG-24 | 24px tous cotes | Panel HUD vertical |

| # | Fichier | Description | Couleurs |
|---|---------|-------------|---------|
| 1 | `panel_popup_dark.png` | Popup principal, fond sombre | #1A1A2E avec bord dore #FFD700 |
| 2 | `panel_popup_light.png` | Popup clair (tutoriel) | #FFF8E7 avec bord brun |
| 3 | `panel_hud_top.png` | Barre HUD superieure | Semi-transparent #00000080 arrondi bas |
| 4 | `panel_hud_bottom.png` | Barre HUD inferieure | Semi-transparent #00000080 arrondi haut |
| 5 | `panel_hud_side.png` | Panel lateral (fire gauge, panier) | Semi-transparent, bord leger |
| 6 | `panel_tooltip.png` | Bulle d'info | Blanc/creme, petite queue |
| 7 | `panel_card.png` | Carte niveau / recette | Fond creme, ombre portee |
| 8 | `panel_badge.png` | Badge notification | Cercle rouge ou dore |

**Total :** 8 PNG-24 ≈ **200 Ko**

---

## 2.5 Frame de Grille (Decor)

> La bordure decorative autour de la grille de jeu. Element visuel signature.

| Canvas source | Export | Technique |
|---------------|--------|-----------|
| **1024x1024 px** | **512x512 px** PNG-24 | 9-slice avec coins fixes (96px) |

| # | Fichier | Description |
|---|---------|-------------|
| 1 | `grid_frame.png` | Encadrement bois sculpte, motifs geometriques Baoule aux coins. Bords droits lisses avec texture bois. Transparence a l'interieur |
| 2 | `grid_frame_glow.png` | Version avec aura lumineuse active (DJAKOUADJO / fever mode). Optionnel si shader glow suffisant |

**Specifications artistiques :**
- Texture bois : grain horizontal subtil, teinte acajou (#5C2D0E)
- Coins : motif spirale Baoule grave, 96x96px chaque coin
- Bords : lisse avec legere ombre interne
- Style : realiste-stylise (mi-chemin entre flat et semi-realiste)

**Taille :** 2 PNG-24 512x512 ≈ **500 Ko**

---

## 2.6 Indicateurs et Jauges

| # | Fichier | Canvas source | Export | Description |
|---|---------|---------------|--------|-------------|
| 1 | `gauge_fire_bg.png` | 128x512 px | **64x256 px** PNG-24 | Fond de la jauge feu (bord fonce, interieur vide) |
| 2 | `gauge_fire_fill.png` | 128x512 px | **64x256 px** PNG-24 | Remplissage (gradient rouge→orange→jaune, sera masque par fill amount) |
| 3 | `gauge_fire_top.png` | 128x128 px | **64x64 px** PNG-24 | Embout superieur decoratif (tete de flamme) |
| 4 | `gauge_fire_bottom.png` | 128x128 px | **64x64 px** PNG-24 | Embout inferieur |
| 5 | `progress_dish_bg.png` | 128x128 px | **64x64 px** PNG-24 | Fond circulaire pour le fill radial de plat |
| 6 | `progress_dish_fill.png` | 128x128 px | **64x64 px** PNG-24 | Remplissage radial (blanc ou dore, masque Unity Image Fill) |
| 7 | `progress_dish_border.png` | 128x128 px | **64x64 px** PNG-24 | Contour decoratif par-dessus |

---

## 2.7 Score et Textes Stylises

| # | Fichier | Dimensions | Description |
|---|---------|------------|-------------|
| 1 | `text_djakouadjo.png` | **1024x256 px** PNG-24 | Texte pre-rendu artistique "DJAKOUADJO!" avec effets (ne pas utiliser font standard pour ce cas) |
| 2 | `text_bien.png` | **512x128 px** PNG-24 | "Bien!" stylise |
| 3 | `text_super.png` | **512x128 px** PNG-24 | "Super!" stylise |
| 4 | `text_excellent.png` | **512x128 px** PNG-24 | "Excellent!" stylise |
| 5 | `combo_x2.png` | **256x256 px** PNG-24 | "x2" en grand style wax |
| 6 | `combo_x3.png` | **256x256 px** PNG-24 | "x3" |
| 7 | `combo_x4.png` | **256x256 px** PNG-24 | "x4" |
| 8 | `combo_x5plus.png` | **256x256 px** PNG-24 | "x5+" rouge flamboyant |

**Note :** Ces textes stylises sont en complement des TextMeshPro dynamiques. Ils servent uniquement pour les moments "heros" (DJAKOUADJO, combos) ou l'artistique prend le dessus sur le dynamisme.

---

# SECTION 3 - FONTS TYPOGRAPHIE

## 3.1 Police de Titres (Decorative)

**Candidats recommandes :**
- **Yarndings** (gratuit, Google Fonts) - Symboles culinaires
- **Londrina Solid** (gratuit, Google Fonts) - Bold, fort, lisible
- **Baloo 2** (gratuit, Google Fonts) - Arrondie, amicale, africaine dans l'esprit
- **Custom** - Si budget artiste disponible (1-2 semaines creation)

| Parametre | Valeur |
|-----------|--------|
| Fichier source | `MamieCuisine-Title.ttf` |
| Usage | Titres, nom du jeu, boutons CTA, DJAKOUADJO |
| Taille TMP SDF | **Atlas 2048x2048**, Sampling 64, Padding 4 |
| Presets | Normal, Outline 2px #000, Shadow offset (2,2) |
| Characters inclus | FR + EN + chiffres + ponctuation basique |

## 3.2 Police de Corps (Clean)

**Candidats recommandes :**
- **Nunito** (gratuit, Google Fonts) - Arrondie, tres lisible en petit
- **Poppins** (gratuit, Google Fonts) - Moderne, propre
- **Inter** (gratuit, Google Fonts) - Optimal pour UI

| Parametre | Valeur |
|-----------|--------|
| Fichier source | `MamieCuisine-Body-Regular.ttf` + `MamieCuisine-Body-Bold.ttf` |
| Usage | HUD, descriptions, menus, valeurs numeriques |
| Taille TMP SDF | **Atlas 1024x1024**, Sampling 32, Padding 4 |
| Presets | Regular, Bold, Petit (caption) |
| Characters inclus | FR + EN complet + chiffres + ponctuation etendue |

**Total fonts :** 3 fichiers TTF → 3 Atlas TMP ≈ **12-24 Mo GPU** (incontournable pour TMP)

**Outil :** TextMeshPro Font Asset Creator (inclus dans Unity)

---

# SECTION 4 - BACKGROUNDS ET ENVIRONNEMENTS

## 4.1 Backgrounds de Gameplay

> Fond visible derriere la grille pendant le jeu. 2 couches parallax.

| Parametre | Valeur |
|-----------|--------|
| Canvas source | **2160x3840 px** (2x resolution cible pour la parallax) |
| Export | **1080x1920 px** JPG Q85 (pas d'alpha) |
| Unity max size | 1024 (downscale automatique) |
| Compression | ETC2 RGB (pas d'alpha) |
| Filter | Bilinear |
| Mip Maps | ON |

### Zone 1 - Abidjan (Niveaux 1-20)

| # | Fichier | Couche | Description |
|---|---------|--------|-------------|
| 1 | `bg_abidjan_far.jpg` | Far (lent) | Banlieue d'Abidjan floue, murs colors, ciel bleu |
| 2 | `bg_abidjan_mid.jpg` | Mid (moyen) | Etageres cuisine avec epices, pots, tissus wax |
| 3 | `bg_abidjan_near.png` | Near (rapide) | Elements au premier plan : plantes, vapeur (alpha) |

### Zone 2 - Interieur / Village (Niveaux 21-40)

| # | Fichier | Couche | Description |
|---|---------|--------|-------------|
| 4 | `bg_village_far.jpg` | Far | Village ivoirien, palmeraies, ciel orange |
| 5 | `bg_village_mid.jpg` | Mid | Cuisine traditionnelle exterieure, foyer, marmites |
| 6 | `bg_village_near.png` | Near | Herbes, tiges bambou, fumee (alpha) |

### Zone 3 - Nord / Savane (Niveaux 41-60)

| # | Fichier | Couche | Description |
|---|---------|--------|-------------|
| 7 | `bg_savane_far.jpg` | Far | Savane au coucher, baobabs, ciel violet |
| 8 | `bg_savane_mid.jpg` | Mid | Cuisine du nord, tajines, epices typiques |
| 9 | `bg_savane_near.png` | Near | Herbe haute, flammes foyer (alpha) |

**Total :** 6 JPG 1080x1920 + 3 PNG-24 1080x1920 ≈ **15-20 Mo source**, ~6 Mo GPU

---

## 4.2 Background Menu Principal

| # | Fichier | Dimensions export | Description |
|---|---------|------------------|-------------|
| 1 | `bg_menu_far.jpg` | **1080x1920 px** | Cuisine chaleureuse vue large, lumiere tamise |
| 2 | `bg_menu_mid.jpg` | **1080x1920 px** | Plan de travail avec ingredients, ustensiles |
| 3 | `bg_menu_particles.png` | **1080x1920 px** | Vapeur / epices flottantes (alpha, anime en boucle via UV scroll) |

---

## 4.3 Carte de la Cote d'Ivoire (World Map)

| # | Fichier | Dimensions | Description |
|---|---------|------------|-------------|
| 1 | `map_ci_background.jpg` | **2048x2048 px** | Carte stylisee CI, style papier vieilli, regions colorees |
| 2 | `map_ci_overlay.png` | **2048x2048 px** | Routes, rivieres, elements decoratifs (alpha) |
| 3 | `map_node_available.png` | **128x128 px** | Indicateur noeud disponible (assiette fumante) |
| 4 | `map_node_completed.png` | **128x128 px** | Noeud complete (assiette avec check dore) |
| 5 | `map_node_locked.png` | **128x128 px** | Noeud verrouille (cadenas) |
| 6 | `map_node_current.png` | **128x128 px** | Noeud actif (pulse animation - sprite ou shader) |
| 7 | `map_path.png` | **64x64 px** | Segment de chemin (9-slice horizontal) |
| 8 | `map_zone_abidjan.png` | **512x512 px** | Illustration decorative zone Abidjan |
| 9 | `map_zone_village.png` | **512x512 px** | Illustration decorative zone interieure |
| 10 | `map_zone_savane.png` | **512x512 px** | Illustration decorative zone nord |

---

# SECTION 5 - PARTICULES ET VFX SPRITES

> Sprites utilises comme textures de particules. Doivent etre simples, lire bien en petit, et fonctionner en additif ou alpha blend.

## 5.1 Particules de base

| Canvas source | Export | Mode blend recommande |
|---------------|--------|-----------------------|
| 128x128 px | **64x64 px** PNG-24 | Additive ou Alpha Blend |

| # | Fichier | Description | Couleurs |
|---|---------|-------------|---------|
| 1 | `particle_star.png` | Etoile a 4 branches, centre lumineux, bords flous | Blanc pur (la couleur est donnee par le ParticleSystem) |
| 2 | `particle_spark.png` | Etincelle allongee, type "lentille" | Blanc |
| 3 | `particle_circle_soft.png` | Disque avec bord fondu (gaussian blur) | Blanc |
| 4 | `particle_circle_hard.png` | Disque avec bord net | Blanc |
| 5 | `particle_smoke.png` | Nuage flou irregulier | Gris tres clair |
| 6 | `particle_confetti_square.png` | Petit carre 16x16 uni (plusieurs couleurs via ParticleSystem.colorOverLifetime) | Uni blanc |
| 7 | `particle_confetti_strip.png` | Rectangle fin pour effet ruban | Blanc |
| 8 | `particle_leaf.png` | Petite feuille stylisee | Vert, peut etre teinte |
| 9 | `particle_ember.png` | Particule feu, forme irreguliere chaude | Orange |
| 10 | `particle_bubble.png` | Bulle ronde avec reflet | Blanc semi-transparent |
| 11 | `particle_splash.png` | Eclaboussure (pour eau) | Blanc |
| 12 | `particle_shockwave.png` | Anneau fin pour onde de choc (Explosion special) | Blanc |

**Total :** 12 PNG-24 64x64 ≈ **50 Ko**

---

## 5.2 Spritesheet Animations VFX

> Sequences d'animation utilisees par le composant `Animated Sprite` ou le shader UVScroll.

| Parametre | Valeur |
|-----------|--------|
| Format spritesheet | Grille reguliere (nombre colonnes x lignes) |
| Export | PNG-24 avec alpha |
| Taille cellule | 256x256 px |

| # | Fichier | Grille | Frames | Duree | Description |
|---|---------|--------|--------|-------|-------------|
| 1 | `vfx_match_burst_ss.png` | 4x4 | 16 | 0.4s | Explosion coloree de match (couleur tintee par code) |
| 2 | `vfx_elan_ray_ss.png` | 8x2 | 16 | 0.3s | Rayon lumineux Elan |
| 3 | `vfx_explosion_shockwave_ss.png` | 4x4 | 16 | 0.35s | Onde de choc Explosion |
| 4 | `vfx_dish_complete_ss.png` | 4x4 | 16 | 1.0s | Celebration plat pret (etoiles, eclats) |
| 5 | `vfx_level_complete_ss.png` | 4x4 | 16 | 1.5s | Celebration victoire |

**Taille par spritesheet :** 4x4 x 256 = 1024x1024 px PNG-24 ≈ **200-500 Ko par fichier**

---

## 5.3 Textures Shader

> Textures non-couleur utilisees comme masques, bruit, ou gradient dans les shaders.

| # | Fichier | Dimensions | Channel | Description |
|---|---------|------------|---------|-------------|
| 1 | `noise_perlin.png` | **256x256 px** PNG-8 | R | Bruit de Perlin tileable pour dissolution et tremblement |
| 2 | `noise_cellular.png` | **256x256 px** PNG-8 | R | Bruit cellulaire pour texture organique |
| 3 | `gradient_radial.png` | **256x256 px** PNG-8 | R | Gradient radial blanc→noir pour vignette |
| 4 | `gradient_linear_v.png` | **4x256 px** PNG-8 | R | Gradient vertical pour masques |
| 5 | `ramp_fire.png` | **256x4 px** PNG-24 | RGB | Ramp de couleur feu (bleu→rouge→orange→jaune) pour shader GradientBar |
| 6 | `ramp_combo.png` | **256x4 px** PNG-24 | RGB | Ramp combo (blanc→jaune→orange→rouge) |
| 7 | `wax_pattern_01.png` | **512x512 px** PNG-8 | R | Motif geometrique wax tileable (triangles) |
| 8 | `wax_pattern_02.png` | **512x512 px** PNG-8 | R | Motif wax (hexagones) |
| 9 | `wax_pattern_03.png` | **512x512 px** PNG-8 | R | Motif wax (losanges) |
| 10 | `shimmer_streak.png` | **256x64 px** PNG-8 | R | Trainee de reflet pour shader Shimmer |

**Import settings pour textures shader :**
- sRGB : **OFF** (linear)
- Compression : **BC4 single channel** (Android : R8) pour les PNG-8
- Filter : **Bilinear**
- Wrap : **Repeat** (pour les noises)

---

# SECTION 6 - ECRANS ET OVERLAYS

## 6.1 Ecran de Chargement (Loading)

| # | Fichier | Dimensions | Description |
|---|---------|------------|-------------|
| 1 | `loading_marmite_ss.png` | **512x512 px** (4x4 grille, 128px/frame) | Spritesheet marmite qui bout (16 frames) |
| 2 | `loading_spoon_bar.png` | **512x64 px** PNG-24 | Cuillere en bois, 9-slice pour progress bar |
| 3 | `loading_spoon_fill.png` | **512x64 px** PNG-24 | Remplissage de la barre (sauce/soupe) |
| 4 | `loading_logo.png` | **512x256 px** PNG-24 | Logo "Mamie Cuisine" haute qualite |

## 6.2 Overlays Gameplay

| # | Fichier | Dimensions | Description |
|---|---------|------------|-------------|
| 1 | `overlay_vignette.png` | **1024x1024 px** PNG-8 R | Vignette pour border glow (noir transparent vers opaque) |
| 2 | `overlay_screen_flash.png` | **4x4 px** PNG-24 | Blanc pur (etire a l'ecran, alpha controle par code) |
| 3 | `overlay_pause_bg.png` | **4x4 px** PNG-24 | Noir semi-transparent (+ blur via shader) |
| 4 | `transition_iris_mask.png` | **1024x1024 px** PNG-8 R | Masque circulaire pour iris wipe |

## 6.3 Ecran Victoire / Defaite

| # | Fichier | Dimensions | Description |
|---|---------|------------|-------------|
| 1 | `victory_bg_burst.png` | **1024x1024 px** PNG-24 | Rayons de lumiere radiaux (starburst), dores |
| 2 | `victory_banner.png` | **1024x256 px** PNG-24 | Banderole "Bravo!" / "Parfait!" decoree |
| 3 | `defeat_crack_overlay.png` | **1080x1920 px** PNG-24 | Fissures de verre (legeres, overlay alpha) |
| 4 | `star_large_full.png` | **256x256 px** PNG-24 | Grande etoile pleine (ecran victoire) |
| 5 | `star_large_empty.png` | **256x256 px** PNG-24 | Grande etoile vide |

---

# SECTION 7 - PERSONNAGE MAMIE

## 7.1 Assets Live2D (existant + completions)

**Existant :** `texture_00.png` 2048x2048 ✓

**Animations Live2D a creer dans Cubism Editor :**

| # | Animation | Triggers code | Duree | Parametres Live2D |
|---|-----------|---------------|-------|------------------|
| 1 | `idle_breathing.motion3.json` | Permanent | 3s loop | ParamBreath, ParamBodyAngleY subtil |
| 2 | `idle_blink.motion3.json` | Aleatoire 3-5s | 0.15s | ParamEyeLOpen, ParamEyeROpen |
| 3 | `react_happy.motion3.json` | Match 4+ | 1.2s | Sourcils hauts, yeux plisses, bouche souriante |
| 4 | `react_surprised.motion3.json` | Cascade x3+ | 0.8s | Yeux grands, sourcils hauts, bouche O |
| 5 | `react_thinking.motion3.json` | Hint needed | 2s loop | Tete penchee, oeil plisse, sourcil fronce |
| 6 | `react_sad.motion3.json` | Fire gauge < 20% | 1.5s | Sourcils baisses, coin bouche bas, larme |
| 7 | `react_angry.motion3.json` | Near defeat | 1.2s | Sourcils frontes, bouche serree |
| 8 | `react_victory_dance.motion3.json` | Level complete | 2.5s | Animation complete joie + corps |
| 9 | `react_encouragement.motion3.json` | Tap portrait | 1.0s | Clin d'oeil ou signe OK |

**Outil :** Live2D Cubism Editor 5.x (licence requise)

## 7.2 Portrait Mamie (UI statique)

| # | Fichier | Dimensions | Usage |
|---|---------|------------|-------|
| 1 | `mamie_portrait_happy.png` | **256x256 px** PNG-24 | Miniature HUD, menu |
| 2 | `mamie_portrait_sad.png` | **256x256 px** PNG-24 | Ecran defaite |
| 3 | `mamie_portrait_neutral.png` | **256x256 px** PNG-24 | Dialogues |
| 4 | `mamie_portrait_excited.png` | **256x256 px** PNG-24 | Victoire |

**Note :** Ces portraits sont des exports depuis Cubism ou des illustrations separees. Le Live2D sert pour les animations temps-reel, les portraits statiques pour les cas ou la performance prime.

---

# SECTION 8 - PLATS ET RECETTES

> Assets pour le livre de recettes, l'ecran de victoire, et les objectifs de niveau.

| Canvas source | Export | Remarque |
|---------------|--------|----------|
| 512x512 px | **256x256 px** PNG-24 | Plat en vue du dessus ou 3/4 |

### Plats ivoiriens (illustration)

| # | Fichier | Plat |
|---|---------|------|
| 1 | `dish_attieke_poisson.png` | Attieke au poisson grille |
| 2 | `dish_sauce_graine.png` | Sauce graine avec viande |
| 3 | `dish_foutou_banane.png` | Foutou banane avec soupe |
| 4 | `dish_aloko.png` | Aloko (banane plantain frite) |
| 5 | `dish_kedjenou.png` | Kedjenou de poulet |
| 6 | `dish_soupe_kanga.png` | Soupe kanga |
| 7 | `dish_placali.png` | Placali avec sauce |
| 8 | `dish_garba.png` | Garba (attieke + thon) |
| 9 | `dish_mafe.png` | Mafe (sauce arachide) |
| 10 | `dish_couscous_mais.png` | Couscous de mais |

**Pour chaque plat, exporter aussi :**
```
dish_attieke_poisson_locked.png   ← version grisee / silhouette floue (niveau pas encore atteint)
dish_attieket_poisson_small.png   ← 64x64px pour les icones d'objectif dans le HUD
```

**Total plats :** 10 x 3 = 30 PNG-24 ≈ **2 Mo**

---

# SECTION 9 - ATLAS FINAUX ET ORGANISATION

## 9.1 Structure des Sprite Atlas Unity

| Atlas | Contenu | Taille | Fichier Unity |
|-------|---------|--------|---------------|
| **TilesAtlas** | 7 ingredients + 5 fillers + 4 specials = 16 sprites | 1024x1024 | `Atlases/TilesAtlas.spriteatlas` |
| **UIAtlas_Icons** | 32 icones + portraits Mamie | 2048x2048 | `Atlases/UIAtlas_Icons.spriteatlas` |
| **UIAtlas_Panels** | Boutons + panels + frames + jauges | 2048x2048 | `Atlases/UIAtlas_Panels.spriteatlas` |
| **UIAtlas_HUD** | Elements HUD animes, textes stylises | 1024x1024 | `Atlases/UIAtlas_HUD.spriteatlas` |
| **VFXAtlas** | Particules + textures shader simples | 1024x1024 | `Atlases/VFXAtlas.spriteatlas` |
| **MapAtlas** | Noeuds carte, chemins, decorations | 1024x1024 | `Atlases/MapAtlas.spriteatlas` |

**Regle :** Ne jamais melanger des sprites de differents framerate ou usage dans le meme atlas. Ne jamais mettre backgrounds (non-sprite) dans un atlas.

## 9.2 Dossier cible dans Unity

```
Assets/_Project/Art/
├── Atlases/
│   ├── TilesAtlas.spriteatlas
│   ├── UIAtlas_Icons.spriteatlas
│   ├── UIAtlas_Panels.spriteatlas
│   ├── UIAtlas_HUD.spriteatlas
│   ├── VFXAtlas.spriteatlas
│   └── MapAtlas.spriteatlas
├── Backgrounds/
│   ├── Abidjan/         (bg_abidjan_far.jpg, mid.jpg, near.png)
│   ├── Village/
│   ├── Savane/
│   └── Menu/
├── Characters/
│   └── Mamie/
│       ├── Live2D/      (existant)
│       └── Portraits/   (portraits statiques)
├── Dishes/              (dish_*.png, *_locked.png, *_small.png)
├── Fonts/               (fichiers TTF + TMP SDF generes)
├── Map/                 (map_ci_*.png/jpg)
├── Shaders/
│   └── Textures/        (noise, ramp, wax pattern)
├── Sprites/
│   ├── Tiles/           (sources individuelles avant atlas)
│   ├── Icons/
│   ├── Buttons/
│   ├── Panels/
│   ├── HUD/
│   └── VFX/
│       ├── Particles/
│       └── Spritesheets/
└── UI/
    └── Screens/         (victory_bg_burst, defeat_crack, etc.)
```

---

# SECTION 10 - OUTILS RECOMMANDES PAR TACHE

| Tache | Outil principal | Alternative | Notes |
|-------|-----------------|-------------|-------|
| Illustration sprites / icones | **Adobe Illustrator** | Affinity Designer, Inkscape (gratuit) | Vectoriel → rasterisation a la bonne resolution |
| Illustration detaillee (tuiles, plats) | **Procreate** (iPad) | Adobe Photoshop, Krita (gratuit) | Pixel art ou semi-realiste |
| Backgrounds | **Photoshop** | GIMP (gratuit), Clip Studio Paint | Composition multi-calques |
| Animations Live2D | **Live2D Cubism Editor 5** | - | Logiciel dedie, licence requise |
| Spritesheets VFX | **Adobe Animate** | Aseprite (sprites), DragonBones | Export PNG sequence → Spritesheet |
| Fonts / Lettering | **FontForge** (gratuit) | Glyphs Mini, Illustrator | Pour custom font si besoin |
| Compression batch PNG | **TinyPNG** (web) ou **PNGGauntlet** | ImageOptim (Mac) | Reduction taille sans perte visible |
| Noise/Gradient textures | **Photoshop** (filter > render) | **AwesomeBump** (gratuit) | Pour textures shader |
| Wax patterns | **Illustrator** (pattern generator) | **Inkscape** + pattern fill | Motifs geometriques |
| Sprite Atlas (Unity) | **Unity 2D Sprite** package | TexturePacker (externe) | Preferez Unity natif |
| TMP Font Asset | **Unity TMP Font Asset Creator** | - | Inclus dans TextMeshPro |
| Compression/Test | **Unity Texture Inspector** | GPU Benchmark sur device | Verifier ETC2/ASTC sur device cible |

---

# SECTION 11 - RECAPITULATIF BUDGETARY

## Volume total d'assets a creer

| Categorie | Nombre fichiers | Taille source estimee | Taille GPU compresse |
|-----------|----------------|----------------------|---------------------|
| Tuiles (ingredients, fillers, specials) | 16 sprites | ~2 Mo | ~0.5 Mo (atlas) |
| UI Boutons + Panels + Icones + HUD | ~80 sprites | ~5 Mo | ~2 Mo (atlas) |
| Backgrounds gameplay | 9 images | ~15 Mo | ~6 Mo |
| Carte CI | 10 assets | ~10 Mo | ~4 Mo |
| Fonts (TMP SDF) | 3 atlas | ~3 Mo source | ~6 Mo GPU |
| Particules + textures shader | ~25 fichiers | ~2 Mo | ~0.5 Mo |
| Spritesheets VFX | 5 sheets | ~5 Mo | ~2 Mo |
| Plats et recettes | 30 sprites | ~3 Mo | ~1 Mo |
| Mamie portraits | 4 sprites | ~0.5 Mo | ~0.2 Mo |
| Live2D texture (existante) | 1 texture | 0.44 Mo | ~1 Mo |
| **TOTAL** | **~193 fichiers** | **~46 Mo** | **~23 Mo GPU** |

**Bilan APK :** ~23 Mo d'assets graphiques compresses + ~10 Mo assets audio + binaries Unity = **~45-55 Mo** → dans le budget de 80 Mo.

## Priorite de production

```
PRIORITE 1 - Bloquant pour le gameplay
├── 7 sprites ingredients (256x256)
├── 5 sprites fillers (256x256)
├── 4 sprites specials (256x256)
├── TilesAtlas + configuration Unity
└── Grid frame (512x512)

PRIORITE 2 - Bloquant pour les tests UX
├── Boutons (3 styles x 3 etats)
├── Icones de base (icon_score, icon_moves, icon_cauri, icon_star_*)
├── Panels principaux (popup, HUD)
├── Font Body (Nunito ou Poppins → TMP SDF)
└── Jauges (fire gauge)

PRIORITE 3 - Experience complete
├── Backgrounds gameplay (1 zone minimum)
├── Particules de base (particle_star, particle_spark, particle_circle_soft)
├── Font titres → TMP SDF
├── Portraits Mamie statiques (4)
└── Textes stylises (DJAKOUADJO, combo x2-x5)

PRIORITE 4 - Polish
├── Backgrounds zones 2 et 3
├── Carte CI complete
├── Plats et recettes (10 plats)
├── Spritesheets VFX
├── Textures shader (noise, wax patterns)
└── Animations Live2D (9 motions)

PRIORITE 5 - Finition premium
├── Portraits Mamie supplementaires
├── Ecran victoire/defaite assets
├── Loading screen marmite spritesheet
└── Tous les overlays et transitions
```
