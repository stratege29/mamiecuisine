# Plan Assets Visuels WORLD-CLASS — Mamie Cuisine
**Version :** 3.0 | **Date :** 21 Mars 2026
**Contraintes :** APK < 80 Mo | RAM < 300 Mo | 30 FPS Tecno Spark 10
**Direction artistique :** "Modern Painterly" — rendu semi-réaliste stylisé avec profondeur, éclairage 2.5D, couleurs vives saturées
**Références :** Candy Crush Saga (clarté tuiles), Royal Match (UI premium), Toon Blast (juice), Homescapes (personnages)

---

# ANALYSE COMPARATIVE — Ce que font les meilleurs

## Candy Crush Saga — La référence tuiles
- Chaque bonbon a un highlight spéculaire blanc (lumière 135°), gradient de profondeur, rim light
- Idle animation : "breathing" permanent (scale 1.0 ↔ 1.02, 2s, sinusoïdal)
- Sélection : squash-stretch rapide (scale Y 1.15→0.9→1.0, 150ms) + flash blanc + halo
- Destruction : 6-12 particules colorées + flash blanc + onde de choc (200ms)
- Score popup monte en arc bézier vers le compteur

## Royal Match — La référence UI
- Boutons : gradient interne + inner shadow + highlight animé (shine diagonal toutes les 6s)
- Panels : bruit texture 2-3%, bordure 2-3px, stagger d'entrée 50-80ms entre éléments
- Ombre portée : chaque tuile semble FLOTTER (drop shadow blur 4px, offset Y +3px, noir 25%)
- Cascade physics : bounce de 8px avec damping (300ms)
- Combo crescendo : screenshake + particules + saturation augmentent à chaque cascade

## Toon Blast — La référence juice
- Anticipation Disney (2-3 frames de contraction avant explosion)
- Trajectoires paraboliques avec rotation (pas lignes droites)
- Persistence rétinienne : trails de 3-5 frames, opacité décroissante

## Homescapes — La référence personnage
- Austin : 15-20 expressions distinctes, design simple ultra-reconnaissable
- Micro-animations dialogues : clignement, mouvement de tête, gestes de main
- Intégré dans le méta-game — le personnage RÉAGIT aux choix du joueur

---

# CE QUI MANQUE AU PLAN ACTUEL — Éléments critiques

## A. Animations des tuiles (ABSENT → Élément n°1)
- Pas de spritesheet de destruction → les tuiles disparaissent en fade = amateur
- Pas d'idle breathing → la grille est morte
- Pas de hint animation → le joueur débutant est perdu
- Pas d'état pressed/selected avec glow

## B. Particules insuffisantes
- 12 textures → il en faut 20+ (les tops en utilisent 30-50)
- Manque : debris colorés, trails, dust puff, streamer, ring thin, glow hex

## C. Spéciaux sans vie
- Élan/Tornade/Explosion sans idle animation = perd tout l'impact
- Pas de combo VFX Special+Special (6 combinaisons)
- Pas d'activation cinematique frame-by-frame

## D. Feedback progression absent
- Pas d'animation "liquide" sur la jauge de feu
- Pas de slot machine effect sur le score
- Pas de star earning arc animation
- Pas de move counter urgence

## E. UI manquante
- Pas d'assets tutoriel (main pointeur, spotlight, bulles)
- Pas d'assets shop (cards, rubans, onglets)
- Pas d'assets social (classement, avatar frames, médailles)
- Pas d'assets HUD objectif (slot background, compteur, état complété)
- Pas de notification toast in-game

## F. Personnages sous-développés
- 4 émotions → il en faut 10 minimum
- Pas de mini-portrait in-game réactif
- Pas d'animation victoire/défaite
- Pas de présence pendant le gameplay

---

# ========================================
# SECTION 1 — TUILES DE JEU (MODERNISÉES)
# ========================================

## 1.1 Direction artistique des 35 ingrédients

> **Style :** "Modern Painterly" 2.5D — PAS du flat design. Chaque ingrédient doit avoir l'air APPÉTISSANT et TOUCHABLE, comme entre Candy Crush et Pinterest food illustration.

### Recette de rendu pour CHAQUE ingrédient

**1. Forme** : Silhouette unique, reconnaissable à 48px MÊME SANS COULEUR (test obligatoire)

**2. Contour** : PAS noir uniforme → plus foncé que la couleur principale
- Brun-rouge pour tomate, brun-vert pour gombo, etc.
- Épaisseur variable : 2.5px en bas, 1.5px en haut (ancrage visuel)

**3. Éclairage (CRUCIAL — absent du plan actuel) :**
- Source lumière : haut-gauche 135°, COHÉRENTE sur TOUS les assets
- Highlight principal : zone spéculaire blanche (opacité 40-60%) haut-gauche
- Secondary fill : lumière ambiante chaude (teinte orange 10-15%) bas-droit
- Ombre de contact : elliptique sous l'objet (noir 20%, blur 8-12px, offset Y +4px)

**4. Profondeur :**
- Bas 15-20% plus sombre que le haut
- Subsurface scattering simulé sur les translucides (tomate, piment) : lueur interne aux bords
- Textures brillantes (huile, eau) : reflet spéculaire sharp, petit, blanc
- Textures mates (igname, farine) : diffuse large, pas de spéculaire sharp

**5. Fond de tuile :**
- Rectangle arrondi (radius 16px), blanc 8% opacité ou teinte pastel très désaturée
- Bevel/shadow interne subtil

### Spécifications techniques
| Paramètre | Valeur |
|-----------|--------|
| Canvas de travail | 512x512 px |
| Export final | 256x256 px PNG-24 |
| Occupation canvas | 80% (marges 10%) |
| Pixels Per Unit | 100 |
| Contour | Couleur dominante +40% sombre, 1.5-2.5px variable |
| Ombre interne | Subtile, 15% opacité |
| Highlight spéculaire | Blanc 40-60%, forme organique haut-gauche |
| Drop shadow | Elliptique, noir 20%, blur 10px, offset Y +4px |

### Groupement par couleur (lisibilité match-3 critique)
| Famille | Couleur dominante | Ingrédients |
|---------|------------------|-------------|
| Rouge/Orange | #E63946 | Tomate, Piment, Huile de Palme |
| Vert | #228B22 | Gombo, Feuilles (Dah, Patate, Kplala), Chou |
| Jaune/Doré | #FFD166 | Attiéké, Banane Plantain, Maïs |
| Brun | #A0522D | Viande, Poisson Fumé, Igname |
| Blanc/Crème | #FAFAFA | Riz, Manioc, Oignon, Ail, Lait |
| Violet | #4A0E4E | Aubergine |
| Bleu | #4CC9F0 | Poisson, Eau |
| Rose | #E8828A | Thon, Crabe |

> **TEST OBLIGATOIRE :** Mettre les 35 ingrédients en 32x32, flouter à 50% → chaque famille doit être identifiable par couleur.

### États par tuile (NOUVEAU — absent du plan actuel)
| État | Asset requis | Description |
|------|-------------|-------------|
| Normal | `Ingredient_[Nom].png` | Tel que décrit ci-dessus |
| Hint glow | Géré par shader | Rim glow couleur tuile, alpha 0.3 pulse |
| Pressed | Géré par DOTween | Squash scale 0.88, saturation +10% |
| Destruction | 6 particules runtime | Pas de spritesheet nécessaire → utiliser le système de debris runtime |

### Liste complète des 35 ingrédients
*(Identique au plan v2.0 mais avec la direction artistique ci-dessus)*

| # | Nom | Couleur dominante | Notes visuelles | Fichier |
|---|-----|------------------|-----------------|---------|
| 1 | **Tomate** | Rouge #E63946 | Entière, feuille verte, highlight spéculaire blanc, subsurface glow orange | `Ingredient_Tomate.png` |
| 2 | **Oignon** | Violet #9D4EDD | Couches visibles, tige verte, reflet nacré | `Ingredient_Oignon.png` |
| 3 | **Ail** | Crème #F8F0E3 | Tête complète, contour beige, gousses suggerées, surface mate | `Ingredient_Ail.png` |
| 4 | **Poisson** | Bleu #4CC9F0 | Vue latérale, écailles brillantes, œil noir vif | `Ingredient_Poisson.png` |
| 5 | **Viande** | Brun rouge #A0522D | Morceau avec os, grain texture, rosée visible | `Ingredient_Viande.png` |
| 6 | **Banane Plantain** | Jaune #FFD166 | Courbée, pointe noire, pelure avec texture | `Ingredient_BananePlantain.png` |
| 7 | **Attiéké** | Orange #F4A261 | Tas grenu, forme dôme, grains individuels visibles | `Ingredient_Attieke.png` |
| 8 | **Poulet** | Dorée #DAA520 | Cuisse dorée, peau croustillante avec reflets | `Ingredient_Poulet.png` |
| 9 | **Aubergine** | Violet foncé #4A0E4E | Allongée, brillante, calice vert, reflet spéculaire sharp | `Ingredient_Aubergine.png` |
| 10 | **Piment** | Rouge vif #FF4500 | Courbe, tige verte, surface cireuse brillante | `Ingredient_Piment.png` |
| 11 | **Igname** | Brun clair #C4A882 | Tubercule allongé, peau rugueuse, texture mate | `Ingredient_Igname.png` |
| 12 | **Riz** | Blanc #FAFAFA | Tas de grains conique, ombres entre grains | `Ingredient_Riz.png` |
| 13 | **Graine de Palme** | Orange foncé #CC5500 | Grappe fibreuse, reflets huileux | `Ingredient_GrainePalme.png` |
| 14 | **Gombo** | Vert #228B22 | Stries longitudinales, coupe étoile, surface veloutée | `Ingredient_Gombo.png` |
| 15 | **Thon** | Rose #E8828A | Tranche, chair rosée, grain visible | `Ingredient_Thon.png` |
| 16 | **Placali** | Beige #F5DEB3 | Pâte élastique, surface lisse ivoire | `Ingredient_Placali.png` |
| 17 | **Farine de Maïs** | Jaune pâle #FFEC8B | Tas poudre jaune, texture poudreuse | `Ingredient_FarineMais.png` |
| 18 | **Sucre** | Blanc #FFFFFF | Cristaux avec reflets scintillants | `Ingredient_Sucre.png` |
| 19 | **Farine de Mil** | Beige foncé #D2B48C | Tas farine sombre, granuleux | `Ingredient_FarineMil.png` |
| 20 | **Poisson Fumé** | Brun doré #8B6914 | Poisson séché ambre, texture rugueuse | `Ingredient_PoissonFume.png` |
| 21 | **Crabe** | Rouge-orange #DC143C | Crabe entier, pinces, carapace brillante | `Ingredient_Crabe.png` |
| 22 | **Arachide** | Brun #CD853F | Cacahuètes en coque, cannelées | `Ingredient_Arachide.png` |
| 23 | **Épices** | Multicolore #DAA520 | Mélange poudre, couleur chaude | `Ingredient_Epices.png` |
| 24 | **Huile** | Jaune doré #FFD700 | Bouteille ou flaque, reflet lumineux sharp | `Ingredient_Huile.png` |
| 25 | **Manioc** | Blanc #EDE8D5 | Tubercule, écorce brune, chair blanche | `Ingredient_Manioc.png` |
| 26 | **Feuille de Dah** | Vert foncé #006400 | Feuilles longues, nervures visibles | `Ingredient_FeuilleDah.png` |
| 27 | **Djoumblé** | Vert olive #6B8E23 | Graine ronde, surface lisse | `Ingredient_Djoumble.png` |
| 28 | **Akpi** | Brun #8B7355 | Graine plate, forme amande | `Ingredient_Akpi.png` |
| 29 | **Escargots** | Gris-brun #808069 | Coquille vue dessus, texture spirale | `Ingredient_Escargots.png` |
| 30 | **Lait** | Blanc #FFFAFA | Verre de lait, surface lisse | `Ingredient_Lait.png` |
| 31 | **Feuille Patate** | Vert #32CD32 | Feuilles en cœur, nervures | `Ingredient_FeuillePatate.png` |
| 32 | **Pomme de Terre** | Jaune-brun #C8A96E | Ovale, peau tachetée | `Ingredient_PommeDeTerre.png` |
| 33 | **Feuille Kplala** | Vert sombre #2E8B57 | Grandes feuilles, forme typique | `Ingredient_FeuilleKplala.png` |
| 34 | **Chou** | Vert clair #90EE90 | Feuilles repliées, volume | `Ingredient_Chou.png` |
| 35 | **Carotte** | Orange #FF6347 | Avec fanes, forme conique | `Ingredient_Carotte.png` |

---

## 1.2 Fillers Cuisine — Visuellement distincts

> **Règle :** Saturation -25%, taille dans la tuile 85%, fond de tuile grisé.

| # | Nom | Couleur | Notes visuelles | Fichier |
|---|-----|---------|-----------------|---------|
| 1 | Charbon | Noir #1A1A2E | Surface mate, micro-étincelles orange, granuleux | `Filler_Charbon.png` |
| 2 | Maggi | Jaune #C9A227 | Cube stylisé, emballage rouge/jaune, reflet métal | `Filler_Maggi.png` |
| 3 | Piment | Rouge #E63946 | Petit piment, texture cireuse brillante | `Filler_Piment.png` |
| 4 | Eau | Bleu #90E0EF | Goutte avec refraction simulée, reflet | `Filler_Eau.png` |
| 5 | Ustensile | Gris #ADB5BD | Cuillère bois, reflet environment simplifié | `Filler_Ustensile.png` |

---

## 1.3 Tuiles Spéciales — VIVANTES (refonte majeure)

> **Règle absolue :** Les spéciaux doivent PULSER en permanence. Idle animation obligatoire.

### Élan (Line Clear)
| Asset | Specs | Description |
|-------|-------|-------------|
| `Special_Elan.png` | 256x256 PNG | Flèche lumineuse cyan, speed lines |
| Idle animation | Runtime DOTween | Glow pulse cyan alpha 0.15↔0.35, period 1.2s + 2 sparkles orbitantes |
| Activation VFX | Voir Section VFX | Ray traverse la ligne en 200ms |

### Tornade (Color Clear)
| Asset | Specs | Description |
|-------|-------|-------------|
| `Special_Tornade.png` | 256x256 PNG | Tourbillon violet, particules visibles |
| Idle animation | Runtime DOTween | Rotation Z continue (360°/8s) + 3 smoke particles spirale |
| Activation VFX | Voir Section VFX | Vortex + aspiration + explosion finale |

### Explosion (3x3 Clear)
| Asset | Specs | Description |
|-------|-------|-------------|
| `Special_Explosion.png` | 256x256 PNG | Anneau d'énergie crépitant |
| Idle animation | Runtime DOTween | Pulse rouge↔orange (1.5s) + ring pulse scale 0.5→1.2 alpha 0.2→0 |
| Activation VFX | Voir Section VFX | Shockwave ring + debris burst |

---

## 1.4 Obstacles Market (identique v2.0)

| # | Nom | Specs | Status |
|---|-----|-------|--------|
| 1 | Caisse | 256x256 PNG, bois, clous | ❌ A CRÉER |
| 2 | Caisse_Damaged | 256x256 PNG, fissurée | ❌ A CRÉER |
| 3 | Obstacle | 256x256 PNG, pierre/bloc | ❌ A CRÉER |

---

## 1.5 Tuiles Boissons (identique v2.0 — 18 ingrédients + 4 containers + 2 power-ups + 4 fillers)

*(Appliquer la même direction artistique "Modern Painterly" que les ingrédients standards)*

---

# ========================================
# SECTION 2 — INTERFACE UTILISATEUR WORLD-CLASS
# ========================================

## 2.1 Boutons — Niveau Royal Match

### Philosophie : "Elevated Warmth"
> Bois sculptés, tissus wax, dorures patinées. "Restaurant africain haut de gamme", pas "cantine".

### Anatomie d'un bouton premium (couches)
```
1. Drop shadow (2 couches) :
   - Couche basse : offset-y 6px, blur 12px, #00000040
   - Couche haute : offset-y 2px, blur 4px, #00000025
2. Corps (gradient vertical) :
   - Haut : couleur claire
   - Bas : couleur foncée (-15-20% luminosité)
   - Extrusion 3D : 8px visible en bas, couleur encore plus foncée
3. Inner glow : ligne 1-2px en haut, #FFFFFF30
4. Emboss : inner shadow top #FFFFFF20, bottom #00000015
5. Highlight spéculaire : ellipse blanche 60% largeur, 30% hauteur, tiers supérieur, opacité 15-20%
6. Pattern overlay (optionnel) : motif wax 3-5% opacité
```

### 5 styles (pas 3)
| Style | Corps gradient | Extrusion | Usage |
|-------|---------------|-----------|-------|
| **Primary** | #E67E22 → #D35400 | #A04000 | Jouer, Valider, Acheter |
| **Secondary** | #27AE60 → #1E8449 | #186A3B | Collecter, Réclamer |
| **Tertiary** | #3498DB → #2980B9 | #1F6DA0 | Navigation, info, social |
| **Danger** | #E74C3C → #C0392B | #96281B | Quitter, dépenser premium |
| **Ghost** | Transparent, bordure #FFFFFF40 2px | Aucune | "Plus tard", "Non merci" |

### 5 états (pas 3)
| État | Transformation |
|------|---------------|
| **Normal** | Baseline |
| **Pressed** | scale 0.93, extrusion 8→2px, luminosité -10%, 60ms ease-out |
| **Disabled** | saturation -70%, opacité highlight 5% |
| **Hover/Focus** | scale 1.03, outer glow couleur 30%, pulse 0.8s |
| **Loading** | Shimmer diagonal blanc traversant en boucle 1.5s |

### Animation de pression (code-side)
```
Appui : scale 1.0→0.93 (60ms ease-out), extrusion 8→2px, brightness -10%
Relâchement : scale 0.93→1.02 (50ms overshoot) → 1.0 (50ms)
Son : "click_soft.wav" < 50ms
Haptic : UIImpactFeedbackLight
```

### Shine animé sur CTA (NOUVEAU — signature Royal Match)
- Gradient diagonal blanc (#FFFFFF00→#FFFFFF30→#FFFFFF00)
- Traverse le bouton en 600ms, toutes les 6 secondes
- Particules derrière le bouton PLAY : 4-6 étoiles flottant lentement

### Fichiers à produire (9-slice pour étirement)
| Style x État | Fichier | Dimensions |
|-------------|---------|-----------|
| 5 x 5 = 25 sprites | `btn_[style]_[state].png` | 256x64 PNG-24, 9-slice L:24 R:24 T:24 B:24 |
| 5 icon-buttons ronds | `btn_icon_[style].png` | 96x96 PNG-24 |
| Shine overlay | `btn_shine_overlay.png` | 320x96 PNG-24 |

**Total : ~31 fichiers boutons**

---

## 2.2 Panneaux et Popups — "Warm Glass"

### Architecture d'un popup world-class

**Couche 0 — Backdrop :** #1A0A0085, transition 300ms (pas de blur temps réel = trop lourd)

**Couche 1 — Panel Body :**
```
Forme : Rectangle arrondi, radius 24px
Fond : Gradient radial #FFF8E7 (centre) → #F5E6C8 (bords)
Bordure : 3px, gradient vertical #FFD89B (haut) → #C8956A (bas)
Ombre : couche1: offset-y 8px blur 24px #00000035, couche2: offset-y 2px blur 6px #00000020
Texture : noise subtil 2-3% opacité (évite banding)
```

**Couche 2 — Inner Frame :** Rectangle inset 8px, bordure 1px #D4A76A20

**Couche 3 — Header Band (SIGNATURE — tous les top match-3 l'utilisent) :**
```
Rectangle attaché au top, déborde de 12px au-dessus
Hauteur : 72px
Fond : gradient #E67E22 → #D35400
Bordure bottom : 3px #B5450A
Highlight spéculaire comme les boutons
Titre en blanc avec ombre, dans cette bande
```

**Couche 4 — Ornements coins :** 4 sprites de 48x48 (feuilles/épices, thème ivoirien)

### Animation d'entrée popup (CRITIQUE)
```
Backdrop : opacité 0→0.85 en 200ms, ease-out
Panel : scale 0.7→1.05→0.98→1.0 (0→200→280→340ms)
Éléments internes : stagger 40ms chacun, translateY +20px→0, opacité 0→1, 180ms
```

### Animation de sortie
```
Panel : scale 1.0→0.9, opacité 1→0, 150ms ease-in
Backdrop : opacité 0.85→0, 200ms
```

### 12 types de panels
| Panel | Spécificité | Fichier |
|-------|-------------|---------|
| Popup Standard | Header orange, 1-2 boutons | `panel_popup_standard.png` |
| Popup Celebration | Particules, étoiles, header doré | `panel_popup_celebration.png` |
| Popup Confirmation | Compact, 2 boutons | `panel_popup_confirm.png` |
| Dialog Narratif | Portrait Mamie + bulle | `panel_dialog.png` |
| HUD Top Bar | Semi-transparent, infos | `panel_hud_top.png` |
| HUD Bottom Bar | Power-ups, actions | `panel_hud_bottom.png` |
| Side Panel | Inventaire, recette | `panel_hud_side.png` |
| Tooltip | Flèche directionnelle, fond sombre | `panel_tooltip.png` |
| Card Item | Shop, recettes | `panel_card.png` |
| Badge/Tag | "NOUVEAU", "x2", prix | `panel_badge.png` |
| Notification Toast | Slide haut, auto-dismiss | `panel_toast.png` |
| Recipe Page | Parchemin/papier vieilli | `panel_recipe_page.png` |

### Assets popup décoratifs additionnels
| Asset | Specs | Usage |
|-------|-------|-------|
| `popup_header_band.png` | 640x72, 9-slice | Bande titre |
| `popup_corner_ornament_tl/tr/bl/br.png` | 48x48 x 4 | Ornements coins |
| `popup_ribbon_top.png` | 400x80 | Ruban décoratif spécial |
| `popup_close_btn.png` | 48x48, 3 états | Bouton X fermer |
| `popup_divider_line.png` | 560x4 | Séparateur horizontal |
| `popup_bg_celebration.png` | 640x400 | Fond paillettes victoire |

---

## 2.3 Icônes — Système cohérent premium

### Système de design
```
Canvas : 96x96
Zone dessin active : 80x80 (marge 8px respiration)
Stroke uniforme : 3px @96x96, 2.5px @64x64
Corner radius : 6px sur éléments rectangulaires
Style : Filled with outline (gradient subtil 10-15% luminosité)
Contour : 1px plus foncé que couleur la plus sombre
Micro-highlight : point blanc 40% opacité, 4px diamètre, haut-gauche
Drop shadow : #00000015, offset-y 2px, blur 3px
```

### Palette par catégorie fonctionnelle
| Catégorie | Couleur | Icônes |
|-----------|---------|--------|
| Navigation | #5D4037 (brun) | Retour, Menu, Fermer, Paramètres, Profil |
| Gameplay | #E67E22 (orange) | Moves, Timer, Score, Étoiles, Combo |
| Économie | #F1C40F → #E6A817 (doré) | Cauris, Coffre, Shop, Récompense |
| Social | #8E44AD (violet) | Amis, Classement, Partager |
| Système | #7F8C8D (gris) | Son, Musique, Vibration, Aide |
| Recette | #27AE60 (vert) | Ingrédients, Recette, Cuisine |

### Liste complète : 47 icônes (35 existantes + 12 nouvelles)

**35 existantes :** score, moves, cauri, fire_gauge, heart_full, heart_empty, star_full, star_empty, star_half, lock, play, pause, settings, music_on, music_off, sfx_on, sfx_off, vibration_on, vibration_off, home, map, shop, close, back, info, share, leaderboard, recipe, check, timer, ad_watch, plus, friends, gift, refresh

**12 nouvelles :**
| # | Fichier | Usage |
|---|---------|-------|
| 36 | `icon_home.png` | Accueil |
| 37 | `icon_notification.png` | Cloche notification |
| 38 | `icon_energy.png` | Vies/énergie (piment ou marmite) |
| 39 | `icon_skip.png` | Fast-forward |
| 40 | `icon_inventory.png` | Sac/inventaire |
| 41 | `icon_flame.png` | Fever mode |
| 42 | `icon_wifi.png` | Connexion |
| 43 | `icon_warning.png` | Avertissement triangle |
| 44 | `icon_camera.png` | Screenshot |
| 45 | `icon_slow.png` | Ralentir |
| 46 | `icon_star_bronze.png` | 1 étoile (spécifique) |
| 47 | `icon_star_silver.png` | 2 étoiles (spécifique) |

**Total : 47 icônes x 2 tailles (96x96 + 64x64) = 94 fichiers**

---

## 2.4 Jauges et Indicateurs — Juicy Meters (refonte totale)

### Fire Gauge (8 sprites au lieu de 4)
| # | Fichier | Description |
|---|---------|-------------|
| 1 | `gauge_fire_bg.png` | 48x400, fond brun sombre, inner shadow |
| 2 | `gauge_fire_fill.png` | Fill gradient bleu→orange→rouge selon level |
| 3 | `gauge_fire_overlay.png` | Texture flammes tileable, blanc 10%, UV scroll up |
| 4 | `gauge_fire_edge.png` | 48x16, glow au sommet du fill |
| 5 | `gauge_fire_frame.png` | Cadre décoratif bois+motifs africains |
| 6 | `gauge_fire_icon.png` | 64x64, flamme/marmite au sommet |
| 7 | `gauge_threshold_marker.png` | Encoche seuil (33%, 66%, 100%) |
| 8 | `gauge_fire_full_glow.png` | Overlay doré quand jauge pleine |

### Dish Progress Bar (7 sprites)
| # | Fichier | Description |
|---|---------|-------------|
| 1 | `dish_progress_bg.png` | 400x32, fond #3D2B1F, coins 16px |
| 2 | `dish_progress_fill.png` | Gradient vert #27AE60 → #2ECC71 |
| 3 | `dish_progress_shine.png` | Bande diagonale blanche traversante (2s loop) |
| 4 | `dish_progress_border.png` | 2px #1B7A3D |
| 5 | `dish_progress_icon.png` | 48x48 icône du plat |
| 6 | `dish_progress_star.png` | 32x32 étoile seuil x 3 |
| 7 | `dish_progress_check.png` | 32x32 checkmark completion |

### Moves Counter Badge (3 sprites)
| # | Fichier | Description |
|---|---------|-------------|
| 1 | `moves_badge_bg.png` | 96x96, hexagonal/circulaire, gradient #3498DB |
| 2 | `moves_badge_urgent.png` | Variante rouge pulsante (< 5 moves) |
| 3 | `moves_badge_critical.png` | Variante rouge intense (< 3 moves) |

### HUD Objectifs (4 sprites)
| # | Fichier | Description |
|---|---------|-------------|
| 1 | `hud_objective_slot_bg.png` | 64x64, fond slot ingrédient |
| 2 | `hud_objective_slot_done.png` | 64x64, vert + check |
| 3 | `hud_objective_counter_bg.png` | 48x24, badge compteur |
| 4 | `hud_combo_badge.png` | 160x80, "Combo xN" |

**Total jauges/indicateurs : ~25 sprites**

---

## 2.5 Grid Frame (identique v2.0 + specs art)

| # | Fichier | Description |
|---|---------|-------------|
| 1 | `grid_frame.png` | 512x512, bois acajou #5C2D0E, coins décoratifs géométriques 96x96 |
| 2 | `grid_frame_glow.png` | 512x512, version aura lumineuse dorée (fever mode) |

---

## 2.6 Textes Stylisés (identique v2.0 + recommandation TMP)

*(8 fichiers OU gérés entièrement par TextMeshPro avec les presets ci-dessous)*

### Configuration TextMeshPro World-Class

**Preset "Titre/Bouton" :**
```
Font: Baloo2-Bold SDF, ref 64pt, padding 6
Face: #FFFFFF, Softness 0
Outline: #5D3A1A, Thickness 0.25
Underlay: #00000060, offset Y -1.5, dilate 0.3, softness 0.8
```

**Preset "Score/Compteur" :**
```
Font: Baloo2-Bold SDF, ref 48pt
Face: #FFFFFF
Outline: #2C1810, Thickness 0.35
Underlay: #00000080, offset Y -2, dilate 0.5, softness 1.0
```

**Preset "Combo/Celebration" :**
```
Font: Baloo2-ExtraBold SDF, ref 96pt, padding 8
Face: Gradient vertical #FFD700 → #FF8C00
Outline: #8B4513, Thickness 0.2
Underlay: #00000090, offset Y -3, dilate 0.8, softness 1.2
Glow: #FFD70080, inner 0.2, outer 0.8, power 2.0
```

**Preset "Corps de texte" :**
```
Font: Nunito-Regular SDF, ref 32pt
Face: #3D2B1F (panels clairs) ou #FFF8E7 (panels sombres)
Pas d'outline ni underlay
```

### Polices recommandées
| Usage | Police | Poids | Source |
|-------|--------|-------|--------|
| Titres, boutons, gros texte | **Baloo 2** | Bold + ExtraBold | Google Fonts (gratuit) |
| Corps de texte, descriptions | **Nunito** | Regular + SemiBold + Bold | Google Fonts (gratuit) |
| Chiffres gameplay (tabular) | Baloo 2 Bold | - | Même font |

---

## 2.7 Boutons Circulaires Power-Up (identique v2.0)

5 sprites : normal, active, pressed, disabled, cooldown mask (128x128)

---

## 2.8 Icônes Power-Up (12 icônes — identique v2.0)

9 standards + 3 légendaires (128x128 PNG-24)
Même direction artistique : flat design avec contour 2px, glow intégré subtil.

---

# ========================================
# SECTION 3 — PERSONNAGES MAMIE (REVUE MAJEURE)
# ========================================

## 3.1 Direction artistique personnages

### Principes fondamentaux (inspirés Homescapes/Royal Match)
- **Silhouette unique** par Mamie : reconnaissable PAR SA SILHOUETTE seule
- **Palette limitée** : 4-5 couleurs max par personnage dont 1 couleur signature
- **Visage expressif** : grands yeux (30-35% hauteur visage), sourcils épais mobiles, bouche large
- **Détail signature** : 1 accessoire mémorable par Mamie
- **Design simple** : doit être lisible à 48x48px

### Les 6 Mamies (identique v2.0 + précisions)

| # | Nom | Ville | Couleur signature | Accessoire signature |
|---|-----|-------|------------------|---------------------|
| 1 | **Mamie Adjoua** | Abidjan | Orange vif | Foulard coloré + collier de perles |
| 2 | **Mamie Affoué** | Yamoussoukro | Bleu royal | Lunettes rondes + robe pagnes |
| 3 | **Mamie Awa** | Bouaké | Doré | Turban haut + bijoux en or |
| 4 | **Mamie Kadi** | Korhogo | Vert profond | Tatouages traditionnels |
| 5 | **Mamie Lou** | San Pedro | Rose chaud | Tablier cuisine + bras ouverts |
| 6 | **Mamie Thérèse** | Man | Violet | Bijoux senoufo + port altier |

## 3.2 Portraits — 10 émotions (pas 4)

> **4 émotions = insuffisant.** Les tops font 10 minimum.

### 10 expressions par Mamie
| # | Émotion | Trigger | Description |
|---|---------|---------|-------------|
| 1 | Neutre/Idle | Par défaut | Calme, regard direct, clignement |
| 2 | Contente | Match 3-4 | Sourire large, yeux plissés |
| 3 | Euphorique | Cascade 4+, DJAKOUADJO | Bouche ouverte, yeux grands, joie |
| 4 | Encourageante | Hint, début niveau | Pouce levé, clin d'œil |
| 5 | Surprise | Cascade 3, spécial créé | Bouche ouverte, yeux écarquillés |
| 6 | Inquiète | < 5 mouvements | Sourcils froncés, lèvre mordue |
| 7 | Triste/Déçue | Défaite | Coin bouche bas, yeux baissés |
| 8 | Cuisine | Phase cuisine | Cuillère aux lèvres, concentrée |
| 9 | Goûte | Plat complété | Expression de dégustation ravie |
| 10 | Victorieuse | Victoire | Bras levés, danse |

**Fichiers :** `mamie_[nom]_[emotion].png` (256x256 PNG-24)
**Total : 6 x 10 = 60 portraits** (au lieu de 24)

## 3.3 Mini-portraits in-game (NOUVEAU)

> **CRITIQUE :** La Mamie doit être VISIBLE pendant le gameplay (coin de l'écran).

| Asset | Specs | Usage |
|-------|-------|-------|
| `mamie_[nom]_mini_[emotion].png` | 96x96 PNG-24 | Portrait réactif coin HUD |
| Nombre | 6 Mamies x 10 émotions = 60 | Change en réaction au gameplay |

**Total mini-portraits : 60 fichiers**

## 3.4 Animations Mamie (NOUVEAU)

| Asset | Specs | Usage |
|-------|-------|-------|
| `anim_mamie_victory.png` | Spritesheet 3072x256, 12 frames | Célébration victoire |
| `anim_mamie_defeat.png` | Spritesheet 2048x256, 8 frames | Expression défaite encourageante |
| `anim_mamie_idle.png` | Spritesheet 3072x256, 12 frames | Breathing/attente (dialog) |
| `anim_mamie_happy.png` | Spritesheet 2048x256, 8 frames | Réaction positive |

*(Pour Mamie principale uniquement dans un premier temps)*

## 3.5 Face Parts (identique v2.0 — 60 fichiers)

## 3.6 Live2D (identique v2.0)

---

# ========================================
# SECTION 4 — ILLUSTRATIONS PLATS (identique v2.0)
# ========================================

50+ plats x 3 variantes = 150 fichiers
Appliquer la direction artistique "Modern Painterly" avec éclairage 135°.

---

# ========================================
# SECTION 5 — BACKGROUNDS (identique v2.0 + ajouts)
# ========================================

## 5.1 Backgrounds Gameplay (identique v2.0 — 9 fichiers)
## 5.2 Background Menu (identique v2.0 — 3 fichiers)
## 5.3 Carte CI (identique v2.0 — 10+ fichiers)

## 5.4 Éléments animés de décor (NOUVEAU)

> **Les tops ont tous des backgrounds VIVANTS.** 3-5 éléments animés par zone.

| Zone | Fichier | Frames | Description |
|------|---------|--------|-------------|
| Cuisine | `bg_anim_steam.png` | 6 frames, 128x128 | Vapeur de marmite |
| Cuisine | `bg_anim_flame.png` | 8 frames, 128x128 | Flamme de foyer |
| Cuisine | `bg_anim_fly.png` | 4 frames, 64x64 | Mouche autour des fruits |
| Marché | `bg_anim_wind_leaves.png` | 6 frames, 128x128 | Vent dans les feuilles |
| Marché | `bg_anim_cloth.png` | 6 frames, 128x128 | Tissu wax flottant |
| Savane | `bg_anim_grass.png` | 6 frames, 128x128 | Herbe haute vent |
| Savane | `bg_anim_fire_camp.png` | 8 frames, 128x128 | Feu de camp |

**Total : ~7 spritesheets animées pour décor vivant**

---

# ========================================
# SECTION 6 — VFX ET JUICE (SECTION MAJEURE NOUVELLE)
# ========================================

> **C'est LA section la plus importante.** Un match-3 avec un juice exceptionnel surpassera TOUJOURS un match-3 avec des assets magnifiques mais un juice faible.

## 6.1 Textures Particules — 20 textures (au lieu de 12)

### 12 existantes du plan v2.0
star, spark, circle_soft, circle_hard, smoke, confetti_square, confetti_strip, leaf, ember, bubble, splash, shockwave

### 8 nouvelles textures nécessaires
| # | Fichier | Taille | Blend | Usage |
|---|---------|--------|-------|-------|
| 13 | `pt_dust_puff.png` | 64x64 | Alpha | Atterrissage tuiles, smoke |
| 14 | `pt_trail_dot.png` | 32x32 | Additive | Trail renderer material |
| 15 | `pt_ring_thin.png` | 64x64 | Additive | Shockwave, pulse special |
| 16 | `pt_debris_chunk.png` | 32x32 | Alpha | Destruction caisses |
| 17 | `pt_glow_hex.png` | 64x64 | Additive | Aura légendaire |
| 18 | `pt_arrow_soft.png` | 64x64 | Additive | Hint, direction |
| 19 | `pt_cross_4point.png` | 64x64 | Additive | Flash match, sparkle |
| 20 | `pt_streamer.png` | 128x32 | Additive | Confetti long format |

**Atlas unique 512x512 → 1 draw call pour TOUTES les particules = optimal**

## 6.2 Spritesheets VFX — 11 sheets (au lieu de 5)

### 5 existantes du plan v2.0
match_burst, elan_ray, explosion_shockwave, dish_complete, level_complete

### 6 nouvelles spritesheets
| # | Fichier | Grille | Frames | FPS | Usage |
|---|---------|--------|--------|-----|-------|
| 6 | `ss_caisse_crack.png` | 4x3 | 12 | 24 | Caisse fissure/éclate |
| 7 | `ss_star_earn.png` | 4x4 | 16 | 30 | Étoile qui brille |
| 8 | `ss_fire_loop.png` | 4x4 | 16 | 20 | Flamme loopable gauge |
| 9 | `ss_vortex_spin.png` | 4x4 | 16 | 24 | Tornade idle |
| 10 | `ss_checkmark_pop.png` | 4x2 | 8 | 24 | Check objectif |
| 11 | `ss_urgency_pulse.png` | 4x2 | 8 | 12 | Pulsation rouge countdown |

**IMPORTANT :** Réduire TOUTES les spritesheets de 1024x1024 à **512x512** (sauf level_complete). Sur un écran 720p, les particules ne dépassent jamais 100px → économise 75% de mémoire texture VFX.

## 6.3 Textures Shader — 14 textures (au lieu de 10)

### 10 existantes du plan v2.0
noise_perlin, noise_cellular, gradient_radial, gradient_linear_v, ramp_fire, ramp_combo, pattern_01/02/03, shimmer_streak

### 4 nouvelles textures shader
| # | Fichier | Taille | Usage |
|---|---------|--------|-------|
| 11 | `sh_vignette_mask.png` | 256x256 R8 | Dégradé bords→centre |
| 12 | `sh_liquid_wave.png` | 128x128 R8 | Ondulation gauge |
| 13 | `sh_color_ramp_cascade.png` | 256x16 RGBA | Couleurs cascade par depth |
| 14 | `sh_outline_glow.png` | 64x64 R8 | Contour sélection tile |

## 6.4 Trail Materials (NOUVEAU — 5 materials)
| Nom | Couleur | Usage |
|-----|---------|-------|
| `mat_trail_cyan` | Cyan | Trail Élan |
| `mat_trail_violet` | Violet | Trail Tornade convergence |
| `mat_trail_gold` | Or | Trail étoile vol, célébrations |
| `mat_trail_white` | Blanc | Trail swap, general |
| `mat_trail_ingredient` | Teinté runtime | Trail ingredient fly |

## 6.5 Match Effects — Séquences frame-par-frame

### Match-3 basique (400ms total)
```
F0     : 3 tuiles → scale 1.0→1.2 (80ms OutQuad) + flash blanc α0.15 (50ms)
F4     : Scale 1.2→0 (320ms InQuad) + fade alpha
F4     : MatchBurst : 10 particules (star, vitesse 1.5-3.0, lifetime 0.2-0.4)
         + NOUVEAU : 4 debris par tuile (confetti, gravity 4.0, rotation aléatoire)
F24    : Gravity commence
```

### Match-4 → Création Élan (350ms)
```
F0-150ms : 4 tuiles shrink vers le centre
F150ms   : Flash blanc α0.25 (50ms)
F150-350 : Élan apparaît scale 0→1.3→1.0 (OutBack) + burst 15 sparkles cyan
```

### Match-5 → Création Tornade (500ms)
```
F0-200ms : 5 tuiles spiralent vers le centre (DOTween path)
F200ms   : Flash violet α0.3 (80ms)
F200-500 : Tornade : rotation 720° + scale 0→1.2→1.0 + burst 20 multicolores
```

### Activation Élan — Line Clear (300ms)
```
T=0     : Tile pulse scale 1.0→1.5 (80ms) + flash cyan α0.15 + camera zoom 0.1
T=30ms  : Charge : 8 particules convergent VERS l'Élan
T=80ms  : Élan disparaît, SFX "line_sweep"
T=100ms : RAY : stretched particle, 35 unités/sec, trail cyan→transparent
          Chaque tuile touchée : mini-burst 4 + scale punch 1.2 (delay 24ms wave)
T=270ms : Burst terminal 6 particules à chaque extrémité
          Camera shake 0.04 directionnel perpendiculaire
```

### Activation Tornade — Color Clear (600ms)
```
T=0     : Flash violet α0.25 + shake 0.15 + zoom 0.15
T=0     : Vortex central : 15 particules orbite 540°/sec, rayon 1.5→0
T=50ms  : Chaque tuile couleur cible : clone sprite DOTween vers centre (350ms)
          + trail renderer couleur tuile
T=400ms : Implosion terminée. Burst final : 25 particules explosion
T=500ms : Camera zoom out
```

### Activation Explosion — 3x3 Clear (350ms)
```
T=0     : Flash blanc α0.3 + shake 0.08 + zoom 0.12
T=16ms  : SHOCKWAVE : circle_hard scale 0→3.5 (200ms, α0.7→0)
          DEBRIS : 20 particules confetti, speed 4-8, gravity 4.0
T=30ms  : 9 tuiles : scale punch 1.4 + flash blanc + mini-burst 2
T=100ms : SMOKE PUFF : 4 particules smoke, size 0.2→0.5, α0.35→0
```

### Combos Special+Special (NOUVEAU)
| Combo | VFX signature | Budget particules |
|-------|--------------|-------------------|
| Élan+Élan | Croix lumineuse, 2 rays simultanés | 50 |
| Élan+Explosion | 3x3 puis 3 rays parallèles | 60 |
| Élan+Tornade | Vortex → flash cyan → rays multiples | 70 |
| Tornade+Tornade | CINÉMATIQUE : méga-vortex, toutes tuiles aspirées, slowmo | 150 |
| Explosion+Explosion | Double shockwave (petit→grand), 5x5, debris 40 | 80 |
| Tornade+Explosion | Vortex → mini-explosions 3x3 stagger 50ms | 100 |

## 6.6 Cascade Intensity Scaling
| Depth | Screen Effect | Particules |
|-------|--------------|------------|
| 1 | Rien | Match standard |
| 2 | Border glow bleu α0.10, haptic 10ms | +sparkle |
| 3 | Border glow violet α0.15, camera zoom 0.2, combo "x3" | +sparkle sur chaque tuile |
| 4 | Border glow or α0.25, shake 0.04, confetti 30, haptic 30ms | +aberration chromatique pulse |
| 5+ DJAKOUADJO | Flash or α0.4, shake 0.15, zoom 0.4, slowmo 0.3, confetti 60, aberration 0.5 | Plein écran |

## 6.7 Tile Juice (code-side, pas d'assets)
| Animation | Spec |
|-----------|------|
| Idle breathing | Scale 1.0↔1.02, period 2.5-3.5s, InOutSine, offset random |
| Shimmer/twinkle | 1 tuile random toutes les 3-8s, flash blanc α0.3, 100ms→150ms |
| Hint (5s inactivité) | Wiggle ±3°, 3 oscillations 400ms + sparkle orbit 2 particules |
| Landing bounce | Squash X1.15/Y0.85 (60ms) → stretch X0.92/Y1.08 (80ms) → settle (120ms) + dust puff |
| Invalid swap | 30% du chemin → rubber-band back + shake 4px + flash rouge subtil |
| Pre-match glow | SpriteRenderer additif α0.2 quand swap valide détecté |

## 6.8 Urgence derniers mouvements
```
< 5 moves : compteur pulse blanc↔rouge (1s), moves badge rouge
< 3 moves : pulsation rapide (0.5s), 2 ember rouges orbit, vignette rouge α0.1
= 0 moves : shake horizontal 3 cycles, 300ms
```

---

# ========================================
# SECTION 7 — ÉCRANS ET OVERLAYS (ÉLARGI)
# ========================================

## 7.1 Écran de chargement (8 fichiers au lieu de 4)
| # | Fichier | Description |
|---|---------|-------------|
| 1 | `loading_bg.png` | 720x1600, fond cuisine chaleureuse |
| 2 | `loading_progress_bg.png` | 480x24, 9-slice, fond barre |
| 3 | `loading_progress_fill.png` | 476x20, fill barre |
| 4 | `loading_logo.png` | 400x200, logo "Mamie Cuisine" |
| 5 | `loading_mamie.png` | 256x400, illustration Mamie principale |
| 6 | `loading_tip_bg.png` | 640x80, 9-slice, fond "Le saviez-vous?" |
| 7 | `loading_spinner.png` | 64x64, rotation continue |
| 8 | `loading_fg_decoration.png` | 720x200, ustensiles décoratifs |

## 7.2 Victoire (séquence complète)
| # | Fichier | Description |
|---|---------|-------------|
| 1 | `victory_bg_burst.png` | 1024x1024, rayons starburst dorés |
| 2 | `victory_banner.png` | 1024x256, banderole "Bravo!" |
| 3 | `star_large_full.png` | 256x256, étoile pleine dorée |
| 4 | `star_large_empty.png` | 256x256, étoile vide grise |
| 5 | `anim_star_collect.png` | Spritesheet 768x64, 12 frames, pulse |

### Séquence victoire (code-side) :
```
Phase 1 (0-500ms) : Slowmo dernière destruction, camera zoom
Phase 2 (500-1200ms) : Tuiles restantes explosent cascade, feux d'artifice, confettis 30-50
Phase 3 (1200-2000ms) : Score count-up rapide, sons "ting" montants
Phase 4 (2000-3200ms) : Étoiles 1-2-3, scale 0→2.0→1.0 + rotation 720° + burst doré, stagger 400ms
Phase 5 (3200ms+) : Popup résultat, confettis continuent
```

## 7.3 Défaite
| # | Fichier | Description |
|---|---------|-------------|
| 1 | `defeat_crack_overlay.png` | 1080x1920, fissures subtiles |
| 2 | `defeat_bg_dim.png` | Overlay sombre désaturé |

### Séquence défaite :
```
Phase 1 (0-400ms) : Tuiles figées, désaturation progressive
Phase 2 (400-800ms) : Tuiles "tombent" avec gravité
Phase 3 (800ms+) : Popup sobre, bouton "Continuer" CTA orange, "Quitter" ghost
```

## 7.4 Overlays (identique v2.0 — 4 fichiers)
vignette, screen_flash, pause_bg, iris_mask

## 7.5 Textures et overlays additionnels (NOUVEAU)
| # | Fichier | Description |
|---|---------|-------------|
| 1 | `texture_noise_subtle.png` | 256x256 tileable, bruit sur panels 3% opacité |
| 2 | `texture_fabric_african.png` | 512x512 tileable, pattern wax désaturé |
| 3 | `texture_wood_grain.png` | 256x256 tileable, bois pour cadres |
| 4 | `texture_paper_aged.png` | 512x512, fond recettes/cartes |
| 5 | `overlay_fever_gold.png` | 720x1600, overlay doré fever mode |

---

# ========================================
# SECTION 8 — TUTORIEL ET ONBOARDING (NOUVEAU)
# ========================================

| # | Fichier | Dimensions | Usage |
|---|---------|-----------|-------|
| 1 | `tuto_hand_pointer.png` | 96x96 | Main qui pointe |
| 2 | `tuto_hand_swipe.png` | 128x64 | Main swipe (animation) |
| 3 | `tuto_highlight_circle.png` | 256x256 | Cercle mise en évidence |
| 4 | `tuto_highlight_rect.png` | 256x256, 9-slice | Rectangle mise en évidence |
| 5 | `tuto_arrow_up.png` | 48x64 | Flèche directionnelle |
| 6 | `tuto_arrow_down.png` | 48x64 | Flèche directionnelle |
| 7 | `tuto_speech_bubble.png` | 400x200, 9-slice | Bulle texte Mamie |
| 8 | `tuto_dim_overlay.png` | 720x1600 | Overlay sombre spotlight |
| 9 | `tuto_step_indicator.png` | 200x24 | Dots progression tutoriel |

---

# ========================================
# SECTION 9 — SHOP ET ÉCONOMIE (NOUVEAU)
# ========================================

| # | Fichier | Dimensions | Usage |
|---|---------|-----------|-------|
| 1 | `shop_cauri_pack_small.png` | 200x280 | Card pack 100 cauris |
| 2 | `shop_cauri_pack_medium.png` | 200x280 | Card pack 500 cauris |
| 3 | `shop_cauri_pack_large.png` | 200x280 | Card pack 2000 cauris |
| 4 | `shop_cauri_spin.png` | Spritesheet 384x48, 8 frames | Cauri brillant/tourne |
| 5 | `shop_ribbon_best.png` | 120x40 | Ruban "Meilleure Offre" |
| 6 | `shop_ribbon_popular.png` | 120x40 | Ruban "Populaire" |
| 7 | `shop_ribbon_limited.png` | 120x40 | Ruban "Limité" |
| 8 | `shop_divider.png` | 480x32 | Séparateur décoratif |
| 9 | `shop_tab_active.png` | 160x64 | Onglet actif |
| 10 | `shop_tab_inactive.png` | 160x64 | Onglet inactif |
| 11 | `shop_powerup_card.png` | 160x200, 9-slice | Card power-up |

---

# ========================================
# SECTION 10 — SOCIAL ET CLASSEMENT (NOUVEAU)
# ========================================

| # | Fichier | Dimensions | Usage |
|---|---------|-----------|-------|
| 1 | `social_avatar_frame_default.png` | 80x80 | Cadre avatar défaut |
| 2 | `social_avatar_frame_gold.png` | 80x80 | Cadre avatar doré |
| 3 | `social_avatar_frame_wood.png` | 80x80 | Cadre avatar bois |
| 4 | `social_leaderboard_row.png` | 640x80, 9-slice | Ligne classement |
| 5 | `social_leaderboard_row_self.png` | 640x80, 9-slice | Ma ligne (highlight) |
| 6 | `social_rank_1.png` | 64x64 | Médaille or |
| 7 | `social_rank_2.png` | 64x64 | Médaille argent |
| 8 | `social_rank_3.png` | 64x64 | Médaille bronze |
| 9 | `social_invite_badge.png` | 64x64 | Badge "Inviter" |
| 10 | `social_gift_icon.png` | 64x64 | Icône cadeau |

---

# ========================================
# SECTION 11 — MAP ASSETS (ÉLARGI)
# ========================================

| # | Fichier | Dimensions | Description |
|---|---------|-----------|-------------|
| 1 | `map_ci_background.jpg` | 2048x2048 | Carte stylisée CI |
| 2 | `map_ci_overlay.png` | 2048x2048 | Routes, rivières (alpha) |
| 3 | `map_node_locked.png` | 96x96 | Cadenas grisé |
| 4 | `map_node_available.png` | 96x96 | Assiette fumante + glow |
| 5 | `map_node_complete_1star.png` | 96x96 | Complété 1 étoile |
| 6 | `map_node_complete_2star.png` | 96x96 | Complété 2 étoiles |
| 7 | `map_node_complete_3star.png` | 96x96 | Complété 3 étoiles |
| 8 | `map_node_boss.png` | 128x128 | Niveau boss |
| 9 | `map_node_current.png` | 128x128 | Nœud actif pulsant |
| 10 | `map_path_segment.png` | 32x64 tileable | Chemin visible |
| 11 | `map_path_dotted.png` | 32x64 tileable | Chemin vers verrouillé |
| 12 | `map_decoration_baobab.png` | 128x192 | Décor baobab |
| 13 | `map_decoration_palmier.png` | 96x160 | Décor palmier |
| 14 | `map_decoration_case.png` | 160x128 | Décor case africaine |
| 15 | `map_decoration_marche.png` | 192x128 | Décor marché |
| 16 | `map_chapter_banner.png` | 480x96 | Bannière "Chapitre N" |
| 17 | `map_player_icon.png` | 64x64 | Marqueur position joueur |
| 18 | `map_reward_chest.png` | 80x80 | Coffre entre chapitres |
| 19 | `map_zone_abidjan.png` | 512x512 | Illustration zone |
| 20 | `map_zone_village.png` | 512x512 | Illustration zone |
| 21 | `map_zone_savane.png` | 512x512 | Illustration zone |

---

# ========================================
# SECTION 12 — FONTS (identique v2.0)
# ========================================

3 TTF → 3 Atlas TMP (Baloo 2 Bold + ExtraBold, Nunito Regular + Bold)

---

# ========================================
# SECTION 13 — ATLAS ET ORGANISATION
# ========================================

## Atlas Unity
| Atlas | Contenu | Taille max |
|-------|---------|-----------|
| MarcheAtlas | Ingrédients + Obstacles | 2048x2048 |
| CuisineAtlas | Fillers + Spéciaux | 2048x2048 |
| BeverageAtlas | Tuiles boissons + Containers | 2048x2048 |
| UIAtlas_Icons | Icônes + Portraits mini Mamie | 2048x2048 |
| UIAtlas_Panels | Boutons + Panels + Frames + Jauges | 2048x2048 |
| UIAtlas_HUD | HUD, textes stylisés, badges | 1024x1024 |
| UIAtlas_Shop | Shop + Social + Tuto | 1024x1024 |
| VFXAtlas | **Toutes les 20 particules dans 1 atlas** | **512x512** |
| MapAtlas | Nœuds carte, chemins, décorations | 1024x1024 |

## Arborescence cible (mise à jour)
```
Assets/_Project/Art/
├── Atlases/
│   ├── MarcheAtlas.spriteatlas
│   ├── CuisineAtlas.spriteatlas
│   ├── BeverageAtlas.spriteatlas
│   ├── UIAtlas_Icons.spriteatlas
│   ├── UIAtlas_Panels.spriteatlas
│   ├── UIAtlas_HUD.spriteatlas
│   ├── UIAtlas_Shop.spriteatlas      ← NOUVEAU
│   ├── VFXAtlas.spriteatlas
│   └── MapAtlas.spriteatlas
├── Backgrounds/
│   ├── Abidjan/
│   ├── Village/
│   ├── Savane/
│   ├── Menu/
│   └── Animations/                   ← NOUVEAU (spritesheets décor)
├── Characters/
│   └── Mamie/
│       ├── Live2D/
│       ├── Portraits/                (60 portraits 256x256)
│       ├── MiniPortraits/            ← NOUVEAU (60 mini 96x96)
│       ├── Animations/               ← NOUVEAU (spritesheets)
│       └── FaceParts/
├── Dishes/
├── Fonts/
├── Map/
├── Shaders/
│   └── Textures/
└── Sprites/
    ├── Tiles/
    │   ├── Ingredients/
    │   ├── Fillers/
    │   ├── Specials/
    │   ├── Obstacles/
    │   └── Beverages/
    ├── Icons/
    ├── Buttons/
    ├── Panels/
    ├── HUD/
    ├── PowerUpIcons/
    ├── Shop/                         ← NOUVEAU
    ├── Social/                       ← NOUVEAU
    ├── Tutorial/                     ← NOUVEAU
    └── VFX/
        ├── Particles/
        ├── Spritesheets/
        └── Trails/                   ← NOUVEAU
```

---

# ========================================
# SECTION 14 — PERFORMANCE BUDGET TECNO SPARK 10
# ========================================

## Hardware cible
- GPU : ARM Mali-G52 MC2 (~50 GFLOPS)
- RAM : 4 Go (target < 3 Go aussi avec facteur 0.5x)
- Écran : 720 x 1612 px
- Budget VFX : max 4ms GPU par frame

## Limites particules
| Scénario | Particules normales | Budget phone |
|----------|--------------------:|-------------:|
| Repos (idle) | 6-10 | 3-5 |
| Match-3 | 22 | 11 |
| Élan | 35 | 18 |
| Explosion | 50 | 25 |
| Tornade | 55 | 28 |
| Cascade 3 | 30 | 15 |
| DJAKOUADJO | 80 | 40 |
| Special+Special | 100-150 | 50-75 |
| **LIMITE ABSOLUE** | **200** | **100** |

## Draw calls max
| Catégorie | Max |
|-----------|----:|
| Background + frame | 2 |
| Grid tiles (batched) | 1-3 |
| VFX particules (atlas unique) | 1-4 |
| UI HUD | 3-5 |
| Overlays | 3 |
| Floating text | 1-2 |
| **TOTAL** | **15-19** |

## Shaders interdits sur Tecno Spark 10
- ❌ GPU particles (VFX Graph) → ParticleSystem classique uniquement
- ❌ Distortion/refraction (grab pass)
- ❌ Blur/bloom custom (bloom URP natif uniquement, intensity < 0.5)
- ❌ Stencil buffer masques

## Optimisations obligatoires
- Tous les glow = sprites pré-rendus en blend additif (PAS du bloom post-process)
- Trails = sprite trails (pool), PAS shader trails
- Ondulations = sprite animations, PAS vertex displacement
- Mip Maps OFF sur tous les sprites UI
- Compression ETC2 RGBA (Android) / ASTC 6x6 (iOS)

---

# ========================================
# SECTION 15 — RÉCAPITULATIF COMPLET
# ========================================

## Volume total révisé

| Catégorie | Plan v2.0 | Plan v3.0 World-Class | Différence |
|-----------|-----------|----------------------|------------|
| Ingrédients | 35 | 35 (art direction améliorée) | 0 |
| Fillers | 5 | 5 | 0 |
| Spéciaux | 3 | 3 (+ idle anim runtime) | 0 |
| Obstacles | 3 | 3 | 0 |
| Boissons | ~36 | ~36 | 0 |
| **Boutons** | **9** | **~31** | **+22** |
| **Icônes** | **70 (35x2)** | **94 (47x2)** | **+24** |
| **Panels/Popups** | **10** | **22 + 10 déco** | **+22** |
| **Jauges/HUD** | **7** | **~25** | **+18** |
| Grid frame | 2 | 2 | 0 |
| Textes stylisés | 8 | 8 (ou TMP) | 0 |
| **Personnages portraits** | **24** | **60 (10 émotions)** | **+36** |
| **Mini-portraits** | **0** | **60** | **+60** |
| **Animations Mamie** | **0** | **4 spritesheets** | **+4** |
| Face parts | 60 | 60 | 0 |
| Live2D | ~10 | ~10 | 0 |
| Illustrations plats | 150 | 150 | 0 |
| Backgrounds | 12 | 12 | 0 |
| **BG animations** | **0** | **~7 spritesheets** | **+7** |
| **Particules** | **12** | **20** | **+8** |
| **Spritesheets VFX** | **5** | **11** | **+6** |
| **Textures shader** | **10** | **14** | **+4** |
| **Trail materials** | **0** | **5** | **+5** |
| Map | 10+ | 21 | +11 |
| Loading | 4 | 8 | +4 |
| Victoire/Défaite | 5 | 7 | +2 |
| Overlays | 4 | 9 | +5 |
| **Tutoriel** | **0** | **9** | **+9** |
| **Shop** | **0** | **11** | **+11** |
| **Social** | **0** | **10** | **+10** |
| Fonts | 3 | 3 | 0 |
| **TOTAL** | **~540** | **~804** | **+264** |

## Budget mémoire révisé

| Catégorie | Source | GPU compressé |
|-----------|--------|---------------|
| Tuiles (identique) | ~6 Mo | ~2 Mo |
| UI (élargie) | ~8 Mo | ~3 Mo |
| Backgrounds (identique) | ~23 Mo | ~8 Mo |
| Carte (élargie) | ~12 Mo | ~5 Mo |
| Fonts | ~3 Mo | ~6 Mo |
| **VFX (optimisé 512x512)** | **~3 Mo** | **~1 Mo** |
| Plats (identique) | ~10 Mo | ~3 Mo |
| **Personnages (élargi)** | **~14 Mo** | **~4 Mo** |
| Écrans/Overlays | ~4 Mo | ~1.5 Mo |
| Tuto/Shop/Social | ~3 Mo | ~1 Mo |
| **TOTAL** | **~86 Mo source** | **~34.5 Mo GPU** |

**Bilan APK : ~34.5 Mo graphiques + ~10 Mo audio + ~15 Mo binaries = ~59.5 Mo** ✅ (dans budget 80 Mo)

---

# ========================================
# SECTION 16 — PRIORITÉS DE PRODUCTION RÉVISÉES
# ========================================

```
PRIORITÉ 0 — NON NÉGOCIABLE (impact game feel immédiat)
├── 20 textures particules (atlas VFX unique 512x512)          ← Le juice de BASE
├── 35 sprites ingrédients (art direction "Modern Painterly")  ← Cœur du jeu
├── 5 sprites fillers                                          ← Gameplay
├── 3 sprites spéciaux (+ idle anim runtime)                   ← Satisfaction
├── Mamie Adjoua 10 portraits (256x256)                        ← L'âme du jeu
├── Mamie Adjoua 10 mini-portraits (96x96)                     ← Réactions in-game
├── 9 spritesheets VFX (dont combo et cascade)                 ← Moments wow
└── 12 icônes Power-Up (9+3)                                   ← Bloquant code

PRIORITÉ 1 — GAMEPLAY COMPLET (2 sprints)
├── 31 sprites boutons (5 styles x 5 états + icon + shine)
├── 22 panels/popups + 10 décoration
├── 25 sprites jauges/indicateurs HUD
├── 94 fichiers icônes (47 x 2 tailles)
├── 2 grid frames (normal + glow)
├── 9 spritesheets tutoriel
├── Backgrounds gameplay Zone 1 (3 couches)
├── Background menu (3 couches)
├── Obstacles (caisse, caisse_damaged, obstacle)
└── Fonts Baloo 2 + Nunito → TMP SDF

PRIORITÉ 2 — CONTENU RICHE (2-4 sprints)
├── 5 Mamies restantes (10 portraits + 10 mini chacune = 100 fichiers)
├── 60 face parts
├── 4 animations Mamie (spritesheets)
├── 15 illustrations plats principaux (x3 variantes)
├── 36 tuiles boissons + containers
├── 7 spritesheets décor animé
├── 11 sprites shop
├── 10 sprites social
├── 21 assets carte CI
├── 5 trail materials
├── 14 textures shader
├── 8 fichiers loading
└── 7 fichiers victoire/défaite

PRIORITÉ 3 — POLISH PREMIUM (2-4 sprints)
├── 35 illustrations plats supplémentaires
├── Backgrounds Zone 2 Village + Zone 3 Savane
├── 8 textes stylisés
├── 9 overlays + textures
├── Particules VFX restantes
├── Live2D animations (9 motions)
└── 2 spritesheets VFX additionnelles

PRIORITÉ 4 — FINITION (post-launch)
├── Portraits Mamie émotions supplémentaires
├── Variants saisonniers
├── Grid frame glow fever
├── Plats locked + miniatures
└── Map décorations additionnelles
```

---

# ========================================
# SECTION 17 — BRIEF ARTISTE RÉVISÉ
# ========================================

## Direction artistique en 1 phrase
**"Illustration flat moderne avec PROFONDEUR — éclairage 2.5D, lumière 135°, highlight spéculaire, drop shadows. Chaque élément doit donner envie d'être touché."**

## Checklist livraison (mise à jour)
- [ ] Tous sprites aux dimensions spécifiées
- [ ] PNG-24 avec alpha (sauf backgrounds JPG)
- [ ] Nommage snake_case avec préfixe type
- [ ] **Éclairage cohérent** : source lumière 135° (haut-gauche) sur TOUS les assets
- [ ] **Highlight spéculaire** : zone blanche 40-60% opacité haut-gauche
- [ ] **Drop shadow** : elliptique noir 20%, blur 10px, offset Y +4px
- [ ] **Contour** : couleur dominante +40% sombre (PAS noir uniforme)
- [ ] Test lisibilité à 48px (flouter et identifier par forme seule)
- [ ] Pas de détails < 4px
- [ ] Fichiers sources (.psd, .ai, .procreate) fournis
- [ ] Preview sheet (mosaïque de tous les sprites du lot)
- [ ] Couleurs conformes à SO_ColorPalette.cs

## Références visuelles
- **Tuiles :** Candy Crush Saga (clarté, comestibilité) + Royal Match (profondeur, ombres)
- **UI :** Royal Match (panneaux, boutons) + Homescapes (warmth)
- **Personnages :** Homescapes/Austin (expressivité) + Royal Match/King (icône)
- **VFX :** Toon Blast (anticipation Disney, trajectoires) + Candy Crush (cascades)
- **Identité :** Cuisine ivoirienne + tissus wax + bois sculpté + dorures

---

*Ce plan fait passer Mamie Cuisine de "bon jeu mobile" à "jeu compétitif mondial avec identité culturelle unique".*
*La Côte d'Ivoire n'a jamais eu un jeu aussi poli visuellement — faisons-en la référence.*
