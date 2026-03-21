# Plan Assets Visuels - Mamie Cuisine
**Version :** 2.0 | **Date :** 21 Mars 2026
**Contraintes :** APK < 80 Mo | RAM < 300 Mo | 30 FPS Tecno Spark 10
**Direction artistique :** "Moderne" - illustration flat coloree, couleurs vives, formes epurees et lisibles

---

## INVENTAIRE ASSETS A CREER

### Resume (21 mars 2026) - Tout est a creer

| Categorie | A creer | Priorite |
|-----------|---------|----------|
| Ingredients (PNG 256x256) | 35 | P1 |
| Fillers (PNG 256x256) | 5 | P1 |
| Specials (PNG 256x256) | 3 | P1 |
| Backgrounds grille | 2 | P1 |
| UI Sprites | ~120+ | P1-P3 |
| Power-Up icones | 12 (9 normaux + 3 legendaires) | P1 |
| Mamie Portraits | 24 (6 personnages x 4 emotions) | P1 |
| Mamie Face Parts | 60 (6 Mamies x 10 parts) | P2 |
| Illustrations plats | 150 (50 x 3 variantes) | P2 |
| Backgrounds gameplay | 9 (3 zones x 3 couches) | P2 |
| Background menu | 3 | P2 |
| Carte Cote d'Ivoire | 10+ | P3 |
| Icones UI | 35+ | P1 |
| Boutons UI | 9+ | P1 |
| Panneaux/Frames | 10+ | P1 |
| Jauges/Indicateurs | 7+ | P1 |
| Particules VFX | 12+ | P2 |
| Spritesheets VFX | 5 | P3 |
| Textures shader | 10 | P3 |
| Textes stylises | 8 | P3 |
| Beverage containers | ~8 | P2 |
| Ecrans victoire/defaite | 5+ | P2 |
| Loading screen | 4 | P3 |
| Grid frame | 2 | P1 |
| **TOTAL** | **~540+** | - |

---

## CONVENTIONS GENERALES

### Formats autorises
| Usage | Format | Raison |
|-------|--------|--------|
| Sprites UI, tuiles, icones | **PNG-24 avec alpha** | Transparence propre |
| Backgrounds sans alpha | **JPG Q85** | Compression aggressive |
| Particle sprites | **PNG-24 avec alpha** | Necessite alpha pour fade |
| Fonts | **TTF/OTF** → **TMP SDF** | Rendu vectoriel a toutes tailles |
| Spritesheets animation | **PNG-24** | Transparence + qualite |
| Textures shader (noise, gradient) | **PNG-8 niveaux de gris** | Canal unique suffit |
| Live2D | **PNG-32** 2048x2048 | Format impose SDK |

### Regle d'or : Puissances de 2
Toutes les textures : `32 / 64 / 128 / 256 / 512 / 1024 / 2048`

### Compression Unity par plateforme
| Plateforme | Format GPU | Qualite |
|------------|------------|---------|
| Android (Vulkan/GL ES 3.x) | **ETC2 RGBA** | Q50 |
| iOS (Metal) | **ASTC 6x6** | Medium |
| Fallback | RGBA 16-bit | - |
| Backgrounds (pas d'alpha) | **ETC2 RGB / ASTC 6x6** | Q60 |

### Espace couleur
- UI/sprites : **sRGB (Gamma)**
- Textures shader (noise, normal) : **Linear**
- Ne jamais mixer dans un meme atlas

### Palette de reference (SO_ColorPalette.cs)
| Nom | Hex | Usage |
|-----|-----|-------|
| Orange | #E67E22 | Couleur primaire, CTA |
| Red | #E74C3C | Alertes, piment |
| Yellow | #F1C40F | Score, etoiles |
| Green | #27AE60 | Succes, validation |
| Blue | #3498DB | Poisson, eau |
| Purple | #9B59B6 | Oignon, specials |
| Brown | #8B4513 | Viande, bois |
| Cream | #F5F5DC | Ail, fonds clairs |
| AccentGold | #F39C12 | Cauris, badges |
| BackgroundWarm | #FFF8E7 | Fond ecrans |
| TextDark | #2C3E50 | Texte principal |

---

# ========================================
# SECTION 1 - TUILES DE JEU
# ========================================

## 1.1 Ingredients (35 types)

> **Style :** Illustration flat moderne, ombre portee interne legere, contour net 2px, couleurs vives.
> Reconnaissable a 64x64px sur ecran budget (720x1600).

### Specifications techniques
| Parametre | Valeur |
|-----------|--------|
| Canvas de travail | **512x512 px** |
| Export final | **256x256 px** PNG-24 |
| Occupation canvas | 80% (marges 10% chaque cote) |
| Pixels Per Unit (Unity) | 100 |
| Contour | Noir 2-3px |
| Ombre | Interne, subtile, 15% opacite |

### Outils recommandes
| Outil | Usage | Licence |
|-------|-------|---------|
| **Procreate** (iPad) | Illustration detaillee, rendu organique | 12.99€ one-time |
| **Adobe Illustrator** | Vectoriel propre, resize sans perte | Abo Creative Cloud |
| **Affinity Designer** | Alternative Illustrator, excellent vectoriel | 69.99€ one-time |
| **Krita** | Alternative gratuite, brosses naturelles | Gratuit open-source |
| **Aseprite** | Si approche pixel-art stylise | 19.99€ |

### Liste complete des 35 ingredients

| # | Nom | Couleur dominante | Notes visuelles | Fichier |
|---|-----|------------------|-----------------|---------|
| 1 | **Tomate** | Rouge #E63946 | Entiere, feuille verte sommet, reflet blanc | `Ingredient_Tomate.png` |
| 2 | **Oignon** | Violet #9D4EDD | Brun/violet, couches visibles, tige verte | `Ingredient_Oignon.png` |
| 3 | **Ail** | Creme #F8F0E3 | Tete complete, contour beige, gousses suggerees | `Ingredient_Ail.png` |
| 4 | **Poisson** | Bleu #4CC9F0 | Entier vue laterale, ecailles, oeil noir | `Ingredient_Poisson.png` |
| 5 | **Viande** | Brun rouge #A0522D | Morceau avec os, rosee, grain texture | `Ingredient_Viande.png` |
| 6 | **Banane Plantain** | Jaune #FFD166 | Courbee, pointe noire, pelure jaune-vert | `Ingredient_BananePlantain.png` |
| 7 | **Attieke** | Orange #F4A261 | Tas grenu, forme dome, grains visibles | `Ingredient_Attieke.png` |
| 8 | **Poulet** | Doree #DAA520 | Cuisse ou morceau dore, peau croustillante | `Ingredient_Poulet.png` |
| 9 | **Aubergine** | Violet fonce #4A0E4E | Allongee, peau lisse brillante, calice vert | `Ingredient_Aubergine.png` |
| 10 | **Piment** | Rouge vif #FF4500 | Piment oiseau ivoirien, courbe, tige verte | `Ingredient_Piment.png` |
| 11 | **Igname** | Brun clair #C4A882 | Tubercule allonge, peau rugueuse | `Ingredient_Igname.png` |
| 12 | **Riz** | Blanc #FAFAFA | Tas de grains, forme conique | `Ingredient_Riz.png` |
| 13 | **Graine de Palme** | Orange fonce #CC5500 | Grappe de noix palmier, texture fibreuse | `Ingredient_GrainePalme.png` |
| 14 | **Gombo** | Vert #228B22 | Doigt vert, stries longitudinales, coupe etoile | `Ingredient_Gombo.png` |
| 15 | **Thon** | Rose #E8828A | Tranche de thon, chair rosee, grain visible | `Ingredient_Thon.png` |
| 16 | **Placali** | Beige #F5DEB3 | Pate elastique, surface lisse, couleur ivoire | `Ingredient_Placali.png` |
| 17 | **Farine de Mais** | Jaune pale #FFEC8B | Tas de farine jaune, texture poudreuse | `Ingredient_FarineMais.png` |
| 18 | **Sucre** | Blanc #FFFFFF | Cristaux blancs, reflets scintillants | `Ingredient_Sucre.png` |
| 19 | **Farine de Mil** | Beige fonce #D2B48C | Tas de farine sombre, texture granuleuse | `Ingredient_FarineMil.png` |
| 20 | **Poisson Fume** | Brun dore #8B6914 | Poisson seche, couleur ambre, texture rugueuse | `Ingredient_PoissonFume.png` |
| 21 | **Crabe** | Rouge-orange #DC143C | Crabe entier, pinces, carapace rouge | `Ingredient_Crabe.png` |
| 22 | **Arachide** | Brun #CD853F | Cacahuetes en coque, texture canelee | `Ingredient_Arachide.png` |
| 23 | **Epices** | Multicolore #DAA520 | Melange epices en poudre, couleur chaude | `Ingredient_Epices.png` |
| 24 | **Huile** | Jaune dore #FFD700 | Bouteille ou flaque doree, reflet lumineux | `Ingredient_Huile.png` |
| 25 | **Manioc** | Blanc #EDE8D5 | Tubercule allonge, ecorce brune, chair blanche | `Ingredient_Manioc.png` |
| 26 | **Feuille de Dah** | Vert fonce #006400 | Feuilles d'oseille, longues, nervures visibles | `Ingredient_FeuilleDah.png` |
| 27 | **Djoumble** | Vert olive #6B8E23 | Graine ronde, surface lisse | `Ingredient_Djoumble.png` |
| 28 | **Akpi** | Brun #8B7355 | Graine plate, forme amande | `Ingredient_Akpi.png` |
| 29 | **Escargots** | Gris-brun #808069 | Escargot avec coquille, vue dessus | `Ingredient_Escargots.png` |
| 30 | **Lait** | Blanc #FFFAFA | Verre/bol de lait, surface lisse | `Ingredient_Lait.png` |
| 31 | **Feuille Patate** | Vert #32CD32 | Feuilles en coeur, nervures | `Ingredient_FeuillePatate.png` |
| 32 | **Pomme de Terre** | Jaune-brun #C8A96E | Ovale, peau tachetee | `Ingredient_PommeDeTerre.png` |
| 33 | **Feuille Kplala** | Vert sombre #2E8B57 | Grandes feuilles, forme typique | `Ingredient_FeuilleKplala.png` |
| 34 | **Chou** | Vert clair #90EE90 | Pomme de chou, feuilles repliees | `Ingredient_Chou.png` |
| 35 | **Carotte** | Orange #FF6347 | Carotte avec fanes, forme conique | `Ingredient_Carotte.png` |

**Total ingredients :** ~35 PNG-24 256x256 ≈ **3.5 Mo source** → ~1 Mo compresse

---

## 1.2 Fillers Cuisine (5 types)

> Palette plus terne/neutre que les ingredients pour les distinguer visuellement comme "obstacles".

| # | Nom | Couleur dominante | Notes visuelles | Fichier |
|---|-----|------------------|-----------------|---------|
| 1 | **Charbon** | Noir #1A1A2E + reflets | Morceaux de charbon, surface mate avec eclat | `Filler_Charbon.png` |
| 2 | **Maggi** | Jaune moutarde #C9A227 | Cube bouillon stylise, emballage rouge/jaune | `Filler_Maggi.png` |
| 3 | **Piment** | Rouge vif #E63946 | Petit piment rouge, courbure, tige verte | `Filler_Piment.png` |
| 4 | **Eau** | Bleu transparent #90E0EF | Goutte d'eau avec reflet, semi-transparent | `Filler_Eau.png` |
| 5 | **Ustensile** | Gris metal #ADB5BD | Cuillere en bois ou louche, vue isometrique | `Filler_Ustensile.png` |

---

## 1.3 Tuiles Speciales (3 types)

| # | Nom | Couleur | Description | Fichier |
|---|-----|---------|-------------|---------|
| 1 | **Elan** | Bleu electrique #4895EF | Fleche lumineuse, trainees d'energie | `Special_Elan.png` |
| 2 | **Tornade** | Violet #7209B7 | Spirale tourbillonnante, particules | `Special_Tornade.png` |
| 3 | **Explosion** | Orange/rouge #F72585 | Etoile explosive, onde de choc | `Special_Explosion.png` |

**Variantes a ajouter (optionnel) :**
- `Special_Elan_H.png` / `Special_Elan_V.png` (horizontal/vertical)

---

## 1.4 Obstacles (Market - Sprint 19)

| # | Nom | Dimensions | Description | Status |
|---|-----|-----------|-------------|--------|
| 1 | **Caisse** | 256x256 px | Caisse en bois avec clous, aspect destructible | ❌ A CREER |
| 2 | **Caisse_Damaged** | 256x256 px | Caisse fissuree (1 coup restant) | ❌ A CREER |
| 3 | **Obstacle** | 256x256 px | Pierre/bloc immovible, texture minerale | ❌ A CREER |

---

## 1.5 Tuiles Boissons (Beverage Stage)

> Nouveau systeme de jeu de boissons. Meme style que les ingredients mais version "liquide/ingredient de boisson".

### Ingredients boissons (18 types)
| # | Nom code | Visuel | Couleur | Status |
|---|----------|--------|---------|--------|
| 1 | BevSucre | Cristaux de sucre dans liquide | Blanc brillant | ❌ A CREER |
| 2 | BevCitron | Tranche citron | Jaune vif #FFE135 | ❌ A CREER |
| 3 | BevMiel | Pot/coulure de miel | Ambre dore #DAA520 | ❌ A CREER |
| 4 | BevHibiscus | Fleur d'hibiscus | Rouge bordeaux #8B0000 | ❌ A CREER |
| 5 | BevGingembre | Racine de gingembre | Beige-jaune #C4A35A | ❌ A CREER |
| 6 | BevMangue | Tranche de mangue | Orange #FF8C00 | ❌ A CREER |
| 7 | BevTamarin | Gousse de tamarin | Brun #5C3317 | ❌ A CREER |
| 8 | BevMenthe | Feuilles de menthe | Vert #00C853 | ❌ A CREER |
| 9 | BevCorossol | Fruit corossol | Vert pale #A8D8B9 | ❌ A CREER |
| 10 | BevBaobab | Fruit/poudre baobab | Beige #C8B560 | ❌ A CREER |
| 11 | BevAnanas | Tranche ananas | Jaune #FFD700 | ❌ A CREER |
| 12 | BevLait | Goutte de lait | Blanc pur | ❌ A CREER |
| 13 | BevCouscousMil | Grains de mil | Beige fonce | ❌ A CREER |
| 14 | BevFeuilleDThe | Feuilles de the | Vert fonce #2E7D32 | ❌ A CREER |
| 15 | BevCafe | Grains de cafe | Brun fonce #3E2723 | ❌ A CREER |
| 16 | BevPiment | Piment dans liquide | Rouge vif | ❌ A CREER |
| 17 | BevGrainDeMil | Grains de mil | Jaune brun | ❌ A CREER |
| 18 | BevNoixDeCoco | Noix de coco | Blanc/brun | ❌ A CREER |

### Power-ups boissons (2 types)
| # | Nom | Visuel | Status |
|---|-----|--------|--------|
| 1 | Glacon | Cube de glace, reflets bleus | ❌ A CREER |
| 2 | Souffle | Bulle d'air/souffle | ❌ A CREER |

### Fillers boissons (4 types)
| # | Nom | Visuel | Status |
|---|-----|--------|--------|
| 1 | BevPepin | Pepins/graines | ❌ A CREER |
| 2 | BevPeauDeFruit | Pelure de fruit | ❌ A CREER |
| 3 | BevGrumeau | Grumeau dans liquide | ❌ A CREER |
| 4 | BevMousse | Mousse/ecume | ❌ A CREER |

### Containers boissons (SO_ContainerGridData)
| # | Nom | Dimensions | Description | Status |
|---|-----|-----------|-------------|--------|
| 1 | **Verre classique** | 256x512 px | Verre transparent, forme evasee | ❌ A CREER |
| 2 | **Calebasse** | 256x512 px | Recipient traditionnel, bois sculpte | ❌ A CREER |
| 3 | **Tasse** | 256x512 px | Tasse emaille, motifs colores | ❌ A CREER |
| 4 | **Gourde** | 256x512 px | Gourde traditionnelle | ❌ A CREER |

Pour chaque container : `container_[nom].png` (forme) + `liquid_[nom].png` (masque remplissage)

**Total boissons :** ~28 tuiles + 8 containers = ~36 fichiers PNG-24 ≈ **3.5 Mo**

**Specs techniques :** Identiques aux ingredients (256x256, PNG-24, contour 2px, style moderne)
**Outil recommande :** Meme pipeline que les ingredients standards

---

## 1.6 Sprite Atlas Tuiles

| Atlas | Contenu | Taille max | Fichier Unity |
|-------|---------|-----------|---------------|
| **MarcheAtlas** | Ingredients + Obstacles | 2048x2048 | `SpriteAtlases/MarcheAtlas.spriteatlas` |
| **CuisineAtlas** | Fillers + Specials | 2048x2048 | `SpriteAtlases/CuisineAtlas.spriteatlas` |
| **BeverageAtlas** | Tuiles boissons + Containers | 2048x2048 | `SpriteAtlases/BeverageAtlas.spriteatlas` |

| Parametre | Valeur |
|-----------|--------|
| Padding | 4px |
| Format | ETC2 RGBA (Android) / ASTC 6x6 (iOS) |
| Mip Maps | OFF |
| Filter | Bilinear |
| Tight Packing | ON |

---

# ========================================
# SECTION 2 - INTERFACE UTILISATEUR (UI)
# ========================================

## 2.1 Boutons

> Style "3D slab" avec face superieure claire, bords arrondis (radius 24px), ombre portee douce.
> Tous en 9-slice pour etirement sans distorsion.

### Specifications techniques
| Parametre | Valeur |
|-----------|--------|
| Canvas source | 512x128 px |
| Export | 256x64 px PNG-24 |
| 9-Slice borders | L:24 R:24 T:24 B:24 |

### Outils recommandes
| Outil | Pourquoi |
|-------|----------|
| **Figma** | Parfait pour UI, components reutilisables, export precise | Gratuit |
| **Adobe Illustrator** | Vectoriel, 9-slice propre | Abo CC |
| **Affinity Designer** | Bon pour les boutons vectoriels | 69.99€ |

### Style Primary (CTA)
| Etat | Fichier | Couleurs |
|------|---------|---------|
| Normal | `btn_primary_normal.png` | Face #F4A261 / Bord #C47C3B |
| Pressed | `btn_primary_pressed.png` | Face #D4813F / Bord #A05C1A |
| Disabled | `btn_primary_disabled.png` | Face #C0C0C0 / Bord #909090 |

### Style Secondary
| Etat | Fichier | Couleurs |
|------|---------|---------|
| Normal | `btn_secondary_normal.png` | Outline #F4A261 / Fond transparent |
| Pressed | `btn_secondary_pressed.png` | Fond #F4A26130 |
| Disabled | `btn_secondary_disabled.png` | Outline #909090 |

### Style Danger
| Etat | Fichier | Couleurs |
|------|---------|---------|
| Normal | `btn_danger_normal.png` | #E63946 / Bord #A01020 |
| Pressed | `btn_danger_pressed.png` | #C01528 |
| Disabled | `btn_danger_disabled.png` | Standard gris |

**Total : 9 fichiers** ≈ 50 Ko

---

## 2.2 Boutons Circulaires Power-Up

| Canvas | Export | Fichier | Description |
|--------|--------|---------|-------------|
| 256x256 | 128x128 | `btn_powerup_base_normal.png` | Fond circulaire, bord ombre |
| 256x256 | 128x128 | `btn_powerup_base_active.png` | Glow, plus lumineux |
| 256x256 | 128x128 | `btn_powerup_base_pressed.png` | Enfonce, sombre |
| 256x256 | 128x128 | `btn_powerup_base_disabled.png` | Delave |
| 256x256 | 128x128 | `btn_powerup_cooldown_mask.png` | Masque radial blanc (fill cooldown) |

---

## 2.3 Icones Power-Up (9 + 3 Legendaires) ❌ TOUS MANQUANTS

> **CRITIQUE :** Le code `PowerUpType.cs` genere des placeholders colores 32x32 car aucune icone n'existe.
> `Resources.Load<Sprite>("PowerUpIcons/{type}")` renvoie null pour tous.
> Chemin attendu : `Assets/Resources/PowerUpIcons/`

### Specifications techniques
| Parametre | Valeur |
|-----------|--------|
| Canvas source | 256x256 px |
| Export | **128x128 px** PNG-24 |
| Style | Flat design, contour 2px, glow integre subtil |
| Fond | Transparent |
| Lisibilite | Reconnaissable a 48x48px sur device budget |

### Outils recommandes
| Outil | Pourquoi |
|-------|----------|
| **Figma** | Design d'icones vectoriel, export pixel-perfect | Gratuit |
| **Illustrator** | Precision vectorielle maximale | Abo CC |
| **Affinity Designer** | Excellent pour icones avec effets | 69.99€ |

### Power-ups standards (9)
| # | Nom code | Nom affiche | Icone suggeree | Couleur dominante |
|---|----------|------------|----------------|------------------|
| 1 | PoussePousse | Pousse-Pousse | Chariot a bras/brouette ivoirienne, roue avant | Vert #2ECC71 |
| 2 | AllumeFeu | Allume-Feu | Flamme avec allumette croisee | Rouge-orange #E74C3C |
| 3 | Melangeur | Melangeur | Tourbillon/spirale de cuillere en bois | Bleu #3498DB |
| 4 | OeilDeMamie | Oeil de Mamie | Oeil ouvert avec eclat lumineux, cils | Violet #9B59B6 |
| 5 | PanierDAvance | Panier d'Avance | Panier tresse avec ingredients debordants | Orange #E67E22 |
| 6 | Pilon | Pilon | Pilon en bois + mortier, vue 3/4 | Brun #8B4513 |
| 7 | MainDeMamie | Main de Mamie | Main ouverte avec scintillements | Rose-dore #F39C12 |
| 8 | Sablier | Sablier | Sablier avec flammes a l'interieur | Jaune #F1C40F |
| 9 | DerniereChance | Derniere Chance | Coeur avec flamme, ange gardien | Rouge #E74C3C |

### Power-ups Legendaires (3)
| # | Nom code | Nom affiche | Icone suggeree | Couleur |
|---|----------|------------|----------------|---------|
| 1 | Adjovan | Adjovan | Feuille magique brillante + aura dorée | Dore #FFD700 |
| 2 | Kankankan | Kankankan | Bouclier mystique, motifs Akan | Violet royal #6A0DAD |
| 3 | SelDuVillage | Sel du Village | Cristaux de sel etincelants, calebasse | Blanc nacre #F0F8FF |

> Chemin attendu legendaires : `Assets/Resources/LegendaryIcons/`

**Total : 12 fichiers** 128x128 ≈ 200 Ko

---

## 2.4 Icones Generales UI ❌ TOUS MANQUANTS

### Specifications techniques
| Taille | Export | Usage |
|--------|--------|-------|
| 256x256 source | **96x96 px** PNG-24 | HUD, menus |
| 256x256 source | **64x64 px** PNG-24 | Boutons, listes |
| 512x512 source | **128x128 px** PNG-24 | Ecrans principaux |

### Outils recommandes
| Outil | Pourquoi |
|-------|----------|
| **Figma** | Design system avec variants pour chaque etat | Gratuit |
| **Iconjar** | Organisation et export batch d'icones | macOS |

### Liste exhaustive
| # | Fichier | Usage | Notes |
|---|---------|-------|-------|
| 1 | `icon_score.png` | HUD score | Etoile/trophee |
| 2 | `icon_moves.png` | Compteur mouvements (COUPS) | Pied ou empreinte |
| 3 | `icon_cauri.png` | Monnaie cauris | Coquillage cauri dore, style epure |
| 4 | `icon_fire_gauge.png` | Jauge de feu | Flamme simple |
| 5 | `icon_heart_full.png` | Vie pleine | Coeur rouge |
| 6 | `icon_heart_empty.png` | Vie vide | Coeur gris contour |
| 7 | `icon_star_full.png` | Etoile obtenue | Etoile jaune #FFCC00 |
| 8 | `icon_star_empty.png` | Etoile non obtenue | Etoile grise #4D4D4D |
| 9 | `icon_star_half.png` | Demi-etoile (optionnel) | Moitie remplie |
| 10 | `icon_lock.png` | Niveau verrouille | Cadenas |
| 11 | `icon_play.png` | Jouer | Triangle play |
| 12 | `icon_pause.png` | Pause | Deux barres |
| 13 | `icon_settings.png` | Reglages | Engrenage |
| 14 | `icon_music_on.png` | Musique activee | Note musicale |
| 15 | `icon_music_off.png` | Musique desactivee | Note baree |
| 16 | `icon_sfx_on.png` | SFX actives | Haut-parleur |
| 17 | `icon_sfx_off.png` | SFX desactives | Haut-parleur barre |
| 18 | `icon_vibration_on.png` | Vibrations on | Telephone vibre |
| 19 | `icon_vibration_off.png` | Vibrations off | Telephone inerte |
| 20 | `icon_home.png` | Accueil | Maison |
| 21 | `icon_map.png` | Carte | Carte stylisee |
| 22 | `icon_shop.png` | Boutique | Panier/sac |
| 23 | `icon_close.png` | Fermer popup | X |
| 24 | `icon_back.png` | Retour | Fleche gauche |
| 25 | `icon_info.png` | Information | i dans cercle |
| 26 | `icon_share.png` | Partager | Fleche partage |
| 27 | `icon_leaderboard.png` | Classement | Podium |
| 28 | `icon_recipe.png` | Livre recettes | Livre ouvert |
| 29 | `icon_check.png` | Valider | Coche verte |
| 30 | `icon_timer.png` | Chronometre | Sablier ou horloge |
| 31 | `icon_ad_watch.png` | Regarder pub | Play dans rectangle |
| 32 | `icon_plus.png` | Ajouter | + dans cercle |
| 33 | `icon_friends.png` | Amis | Deux silhouettes |
| 34 | `icon_gift.png` | Cadeau/recompense | Boite cadeau |
| 35 | `icon_refresh.png` | Rafraichir | Fleche circulaire |

**Total : 35 fichiers** ≈ 200 Ko

---

## 2.5 Panneaux et Frames UI ❌ MANQUANTS

### Specifications techniques
| Type | Canvas | Export | 9-Slice |
|------|--------|--------|---------|
| Popup | 512x512 | 256x256 PNG-24 | 32px |
| HUD horizontal | 512x256 | 256x128 PNG-24 | 24px |
| HUD vertical | 256x512 | 128x256 PNG-24 | 24px |

### Liste
| # | Fichier | Description | Couleurs |
|---|---------|-------------|---------|
| 1 | `panel_popup_dark.png` | Popup principal, fond sombre | #1A1A2E + bord dore #FFD700 |
| 2 | `panel_popup_light.png` | Popup clair (tutoriel) | #FFF8E7 + bord brun |
| 3 | `panel_hud_top.png` | Barre HUD superieure | Semi-transparent #00000080 arrondi bas |
| 4 | `panel_hud_bottom.png` | Barre HUD inferieure | Semi-transparent arrondi haut |
| 5 | `panel_hud_side.png` | Panel lateral (panier, jauge) | Semi-transparent, bord leger |
| 6 | `panel_tooltip.png` | Bulle d'info | Blanc/creme avec queue |
| 7 | `panel_card.png` | Carte niveau / recette | Creme + ombre |
| 8 | `panel_badge.png` | Badge notification | Cercle rouge ou dore |
| 9 | `panel_dialog.png` | Bulle de dialogue Mamie | Blanc avec fleche |
| 10 | `panel_recipe_page.png` | Page du livre de recettes | Parchemin/papier vieilli |

---

## 2.6 Grid Frame (Encadrement Grille) ❌ MANQUANT

> Element visuel signature du jeu. Bordure decorative autour de la grille de match-3.

| # | Fichier | Canvas | Export | Description |
|---|---------|--------|--------|-------------|
| 1 | `grid_frame.png` | 1024x1024 | 512x512 PNG-24 | Cadre bois sculpte, coins decoratifs, 9-slice coins 96px |
| 2 | `grid_frame_glow.png` | 1024x1024 | 512x512 PNG-24 | Version aura lumineuse (fever mode) |

**Specs artistiques :**
- Texture bois : grain horizontal, teinte acajou #5C2D0E
- Coins : motif decoratif geometrique, 96x96px
- Style : moderne, mi-chemin flat et illustration

**Outil recommande :** Procreate ou Photoshop pour le rendu bois realiste

---

## 2.7 Jauges et Indicateurs ❌ MANQUANTS

| # | Fichier | Canvas | Export | Description |
|---|---------|--------|--------|-------------|
| 1 | `gauge_fire_bg.png` | 128x512 | 64x256 PNG-24 | Fond jauge feu (bord fonce, interieur vide) |
| 2 | `gauge_fire_fill.png` | 128x512 | 64x256 PNG-24 | Remplissage gradient rouge→orange→jaune |
| 3 | `gauge_fire_top.png` | 128x128 | 64x64 PNG-24 | Embout superieur (tete flamme) |
| 4 | `gauge_fire_bottom.png` | 128x128 | 64x64 PNG-24 | Embout inferieur |
| 5 | `progress_dish_bg.png` | 128x128 | 64x64 PNG-24 | Fond circulaire fill radial |
| 6 | `progress_dish_fill.png` | 128x128 | 64x64 PNG-24 | Remplissage radial dore |
| 7 | `progress_dish_border.png` | 128x128 | 64x64 PNG-24 | Contour decoratif |

---

## 2.8 Textes Stylises ❌ MANQUANTS

| # | Fichier | Dimensions | Description |
|---|---------|------------|-------------|
| 1 | `text_djakouadjo.png` | 1024x256 PNG-24 | "DJAKOUADJO!" effets feu + or |
| 2 | `text_bien.png` | 512x128 PNG-24 | "Bien!" |
| 3 | `text_super.png` | 512x128 PNG-24 | "Super!" |
| 4 | `text_excellent.png` | 512x128 PNG-24 | "Excellent!" |
| 5 | `combo_x2.png` | 256x256 PNG-24 | "x2" style bold |
| 6 | `combo_x3.png` | 256x256 PNG-24 | "x3" |
| 7 | `combo_x4.png` | 256x256 PNG-24 | "x4" |
| 8 | `combo_x5plus.png` | 256x256 PNG-24 | "x5+" flamboyant |

**Outil recommande :** Illustrator ou Procreate pour le lettering a la main

---

# ========================================
# SECTION 3 - PERSONNAGES MAMIE (6 personnages)
# ========================================

> **CRITIQUE :** Le jeu a 6 personnages Mamie definis dans les SO mais aucun n'a de portrait ni de face parts (sauf NAN pour Live2D).
> Les champs `portrait` et `faceParts` sont null pour tous.

## 3.1 Portraits statiques (6 Mamies x 4 emotions)

### Specifications techniques
| Parametre | Valeur |
|-----------|--------|
| Canvas source | 512x512 px |
| Export | **256x256 px** PNG-24 |
| Style | Illustration moderne et chaleureuse, visage expressif, accessoires culturels |
| Contour | Souple 2px noir |
| Fond | Transparent |

### Outils recommandes
| Outil | Pourquoi | Budget |
|-------|----------|--------|
| **Procreate** (iPad) | Meilleur pour portraits expressifs, brosses naturelles | 12.99€ |
| **Clip Studio Paint** | Excellent pour personnages, expressions faciales | 49.99€ |
| **Photoshop** | Standard industrie, brushes illimites | Abo CC |
| **Krita** | Gratuit, brosses naturelles, bon pour portraits | Gratuit |

### Les 6 Mamies

| # | Nom | Ville | Personnalite | Description physique suggeree |
|---|-----|-------|-------------|------------------------------|
| 1 | **Mamie Adjoua** | Abidjan | Joviale, chaleureuse | Ronde, foulard colore, grands yeux rieurs, collier de perles |
| 2 | **Mamie Affoue** | Yamoussoukro | Sage, posee | Elegante, cheveux gris, lunettes rondes, robe pagnes |
| 3 | **Mamie Awa** | Bouake | Energique, espiegle | Mince, sourire malicieux, bijoux en or, turban haut |
| 4 | **Mamie Kadi** | Korhogo | Stricte mais bienveillante | Traits anguleux, regard percant, tatouages traditionnels |
| 5 | **Mamie Lou** | San Pedro | Douce, maternelle | Visage rond, yeux doux, tablier cuisine, bras ouverts |
| 6 | **Mamie Therese** | Man | Fiere, traditionaliste | Port de tete altier, bijoux senoufo, expression determinee |

### Emotions par Mamie (4 fichiers chacune)
```
mamie_[nom]_happy.png     ← Sourire large, yeux plisses
mamie_[nom]_sad.png       ← Coin bouche bas, yeux baisses
mamie_[nom]_neutral.png   ← Expression calme, regard direct
mamie_[nom]_excited.png   ← Bouche ouverte, yeux grands, joie
```

**Total : 6 x 4 = 24 portraits** ≈ 2.5 Mo

---

## 3.2 Face Parts (systeme modulaire SO_MamieFaceParts)

> Le code attend 10 sprites par Mamie pour le systeme d'expressions animees.

### Parties faciales par personnage
| # | Champ SO | Fichier | Taille export |
|---|----------|---------|---------------|
| 1 | face | `[nom]_face_base.png` | 512x512 |
| 2 | hair | `[nom]_hair.png` | 512x512 |
| 3 | eyeLeft | `[nom]_eye_left.png` | 128x128 |
| 4 | eyeRight | `[nom]_eye_right.png` | 128x128 |
| 5 | pupilLeft | `[nom]_pupil_left.png` | 64x64 |
| 6 | pupilRight | `[nom]_pupil_right.png` | 64x64 |
| 7 | eyebrowLeft | `[nom]_eyebrow_left.png` | 128x64 |
| 8 | eyebrowRight | `[nom]_eyebrow_right.png` | 128x64 |
| 9 | upperLip | `[nom]_upper_lip.png` | 128x64 |
| 10 | lowerLip | `[nom]_lower_lip.png` | 128x64 |

### Specs par partie
- **face_base** : Visage complet sans cheveux/yeux/bouche, peau unie avec volume
- **hair** : Cheveux + coiffe, doit s'aligner pixel-perfect sur face_base
- **eye_left/right** : Blanc de l'oeil avec iris, position calibree
- **pupil_left/right** : Pupille seule, sera animee (regard suit action)
- **eyebrow** : Sourcil detache, sera anime (monte/descend pour expressions)
- **upper/lower_lip** : Levres, seront animees pour parole et expressions

**Outil recommande :** Procreate ou Photoshop avec calques separes, template de positionnement fourni
**Livrable :** PSD/PSB multi-calques + exports PNG individuels

**Total : 6 Mamies x 10 parts = 60 fichiers**

---

## 3.3 Live2D

### Assets a creer
- `texture_00.png` 2048x2048 (texture atlas personnage)
- Modele .moc3 + .cdi3.json + .controller

### Animations Live2D a creer
| # | Animation | Trigger | Duree |
|---|-----------|---------|-------|
| 1 | `idle_breathing.motion3.json` | Permanent | 3s loop |
| 2 | `idle_blink.motion3.json` | Aleatoire 3-5s | 0.15s |
| 3 | `react_happy.motion3.json` | Match 4+ | 1.2s |
| 4 | `react_surprised.motion3.json` | Cascade x3+ | 0.8s |
| 5 | `react_thinking.motion3.json` | Hint needed | 2s loop |
| 6 | `react_sad.motion3.json` | Fire < 20% | 1.5s |
| 7 | `react_angry.motion3.json` | Near defeat | 1.2s |
| 8 | `react_victory_dance.motion3.json` | Level complete | 2.5s |
| 9 | `react_encouragement.motion3.json` | Tap portrait | 1.0s |

**Outil obligatoire :** Live2D Cubism Editor 5.x (licence ~$300/an pro)

---

# ========================================
# SECTION 4 - ILLUSTRATIONS PLATS (50+ plats)
# ========================================

> Le jeu contient 50+ plats ivoiriens dans les SO. Chaque plat a besoin de 3 assets.

### Specifications techniques
| Parametre | Valeur |
|-----------|--------|
| Canvas source | 512x512 px |
| Export principal | **256x256 px** PNG-24 (vue 3/4 dessus) |
| Export miniature | **64x64 px** PNG-24 (icone HUD objectif) |
| Export verrouille | **256x256 px** PNG-24 (silhouette grise) |
| Style | Illustration appetissante, plat servi dans assiette/bol |

### Outils recommandes
| Outil | Pourquoi | Budget |
|-------|----------|--------|
| **Procreate** | Rendu appetissant, textures alimentaires realistes | 12.99€ |
| **Photoshop** | Detail et retouche fine, calques multiples | Abo CC |
| **Clip Studio Paint** | Bon compromis illustration/rapidite | 49.99€ |

### Plats confirmes dans les SO (21 nommes + 30 numerotes)

#### Plats nommes (prioritaire)
| # | Nom code SO | Plat | Ingredients principaux |
|---|------------|------|----------------------|
| 1 | Alloco | Alloco (banane frite) | BananePlantain, Piment, Oignon |
| 2 | AttiekePoisson | Attieke au poisson | Attieke, Poisson, Tomate |
| 3 | Garba | Garba (attieke + thon) | Attieke, Thon, Oignon |
| 4 | Kedjenou | Kedjenou de poulet | Poulet, Tomate, Aubergine |
| 5 | FoutouBanane | Foutou banane | BananePlantain, Viande, Gombo |
| 6 | PlacaliSauceGraine | Placali sauce graine | Placali, GrainePalme, Viande |
| 7 | Dish_Choukouya | Choukouya | Viande, Piment, Oignon |
| 8 | Dish_Foutou_igname | Foutou igname | Igname, Viande, Gombo |
| 9 | Dish_Kabato | Kabato | FarineMais, Sucre, Lait |
| 10 | Dish_Poisson_braise | Poisson braise | Poisson, Tomate, Oignon |
| 11 | Dish_Riz_gras | Riz gras | Riz, Tomate, Viande |
| 12 | Dish_Riz_sauce_graine | Riz sauce graine | Riz, GrainePalme, Poisson |
| 13 | Dish_Sauce_arachide | Sauce arachide | Arachide, Poulet, Tomate |
| 14 | Dish_Sauce_claire | Sauce claire | Poisson, Aubergine, Gombo |
| 15 | Dish_To_sauce_dah | To sauce dah | FarineMil, FeuilleDah, Viande |

#### Plats numerotes (Dish_16 a Dish_50)
35 plats supplementaires dont les visuels doivent correspondre au dishName dans le SO.

### Nommage des fichiers
```
dish_alloco.png              ← illustration principale 256x256
dish_alloco_small.png        ← miniature 64x64
dish_alloco_locked.png       ← silhouette grise 256x256
```

**Total : ~50 plats x 3 = 150 fichiers** ≈ 10 Mo source → 3 Mo compresse

---

# ========================================
# SECTION 5 - BACKGROUNDS ET ENVIRONNEMENTS
# ========================================

## 5.1 Backgrounds Gameplay (3 zones x 3 couches)

### Specifications techniques
| Parametre | Valeur |
|-----------|--------|
| Canvas source | 2160x3840 px (2x target pour parallax) |
| Export | 1080x1920 px |
| Format | JPG Q85 (far/mid) ou PNG-24 (near, alpha) |
| Unity max size | 1024 (downscale auto) |
| Compression | ETC2 RGB (JPG) / ETC2 RGBA (PNG) |
| Mip Maps | ON |

### Outils recommandes
| Outil | Pourquoi | Budget |
|-------|----------|--------|
| **Photoshop** | Composition multi-calques, filtres, profondeur | Abo CC |
| **Procreate** | Peinture numerique, atmosphere | 12.99€ |
| **GIMP** | Alternative gratuite, calques | Gratuit |
| **Clip Studio Paint** | Bon pour les decors illustres | 49.99€ |

### Zone 1 - Abidjan (Niveaux 1-20)
| # | Fichier | Couche | Description |
|---|---------|--------|-------------|
| 1 | `bg_abidjan_far.jpg` | Far (lent) | Skyline Abidjan, murs colores, ciel bleu |
| 2 | `bg_abidjan_mid.jpg` | Mid | Etageres cuisine, epices, pots, tissus colores |
| 3 | `bg_abidjan_near.png` | Near (alpha) | Plantes, vapeur au premier plan |

### Zone 2 - Village (Niveaux 21-40)
| # | Fichier | Couche | Description |
|---|---------|--------|-------------|
| 4 | `bg_village_far.jpg` | Far | Village, palmeraies, ciel orange |
| 5 | `bg_village_mid.jpg` | Mid | Cuisine exterieure, foyer, marmites |
| 6 | `bg_village_near.png` | Near | Herbes, bambou, fumee |

### Zone 3 - Savane (Niveaux 41-60)
| # | Fichier | Couche | Description |
|---|---------|--------|-------------|
| 7 | `bg_savane_far.jpg` | Far | Savane coucher soleil, baobabs |
| 8 | `bg_savane_mid.jpg` | Mid | Cuisine du nord, tajines |
| 9 | `bg_savane_near.png` | Near | Herbe haute, flammes foyer |

**Total : 6 JPG + 3 PNG** ≈ 15-20 Mo source → 6 Mo GPU

---

## 5.2 Background Menu Principal ❌ MANQUANT

| # | Fichier | Dimensions | Description |
|---|---------|-----------|-------------|
| 1 | `bg_menu_far.jpg` | 1080x1920 | Cuisine chaleureuse, lumiere tamisee |
| 2 | `bg_menu_mid.jpg` | 1080x1920 | Plan de travail, ingredients, ustensiles |
| 3 | `bg_menu_particles.png` | 1080x1920 | Vapeur/epices flottantes (alpha, UV scroll) |

---

## 5.3 Carte de Cote d'Ivoire (World Map) ❌ MANQUANT

> Reference code : `CoteIvoireMapUI.cs`, `MapNodeUI.cs`

### Outils recommandes
| Outil | Pourquoi |
|-------|----------|
| **Illustrator** | Precision cartographique vectorielle |
| **Procreate** | Style illustre "papier ancien" |
| **Figma** | Noeuds interactifs, prototypage |

| # | Fichier | Dimensions | Description |
|---|---------|-----------|-------------|
| 1 | `map_ci_background.jpg` | 2048x2048 | Carte stylisee CI, papier vieilli, regions colorees |
| 2 | `map_ci_overlay.png` | 2048x2048 | Routes, rivieres, decorations (alpha) |
| 3 | `map_node_available.png` | 128x128 | Assiette fumante (noeud jouable) |
| 4 | `map_node_completed.png` | 128x128 | Assiette + check dore |
| 5 | `map_node_locked.png` | 128x128 | Cadenas |
| 6 | `map_node_current.png` | 128x128 | Noeud actif (pulsation) |
| 7 | `map_path.png` | 64x64 | Segment chemin (9-slice) |
| 8 | `map_zone_abidjan.png` | 512x512 | Illustration zone Abidjan |
| 9 | `map_zone_village.png` | 512x512 | Illustration zone interieure |
| 10 | `map_zone_savane.png` | 512x512 | Illustration zone nord |

---

# ========================================
# SECTION 6 - PARTICULES ET VFX
# ========================================

## 6.1 Particules de base ❌ MANQUANTES

> Textures pour ParticleSystem. Simples, blanches (teintees par code), alpha smooth.

| Canvas | Export | Blend |
|--------|--------|-------|
| 128x128 | 64x64 PNG-24 | Additive ou Alpha Blend |

### Outil recommande
| Outil | Pourquoi |
|-------|----------|
| **Photoshop** | Filtres gaussian blur, formes simples |
| **GIMP** | Meme workflow, gratuit |
| **Aseprite** | Si particules pixel-art | 19.99€ |

| # | Fichier | Description |
|---|---------|-------------|
| 1 | `particle_star.png` | Etoile 4 branches, centre lumineux, bords flous |
| 2 | `particle_spark.png` | Etincelle allongee |
| 3 | `particle_circle_soft.png` | Disque gaussian blur |
| 4 | `particle_circle_hard.png` | Disque bord net |
| 5 | `particle_smoke.png` | Nuage flou irregulier |
| 6 | `particle_confetti_square.png` | Carre 16x16 uni |
| 7 | `particle_confetti_strip.png` | Rectangle fin ruban |
| 8 | `particle_leaf.png` | Feuille stylisee |
| 9 | `particle_ember.png` | Particule feu |
| 10 | `particle_bubble.png` | Bulle ronde reflet |
| 11 | `particle_splash.png` | Eclaboussure eau |
| 12 | `particle_shockwave.png` | Anneau onde de choc |

---

## 6.2 Spritesheets VFX ❌ MANQUANTES

| # | Fichier | Grille | Frames | Duree | Description |
|---|---------|--------|--------|-------|-------------|
| 1 | `vfx_match_burst_ss.png` | 4x4 | 16 | 0.4s | Explosion match |
| 2 | `vfx_elan_ray_ss.png` | 8x2 | 16 | 0.3s | Rayon Elan |
| 3 | `vfx_explosion_shockwave_ss.png` | 4x4 | 16 | 0.35s | Onde Explosion |
| 4 | `vfx_dish_complete_ss.png` | 4x4 | 16 | 1.0s | Celebration plat |
| 5 | `vfx_level_complete_ss.png` | 4x4 | 16 | 1.5s | Celebration victoire |

**Taille par sheet :** 1024x1024 px ≈ 200-500 Ko

**Outil recommande :** Adobe Animate, After Effects + spritesheet exporter, ou Aseprite

---

## 6.3 Textures Shader ❌ MANQUANTES

> Import sRGB OFF (linear), compression R8/BC4.

| # | Fichier | Dimensions | Description |
|---|---------|-----------|-------------|
| 1 | `noise_perlin.png` | 256x256 PNG-8 | Bruit Perlin tileable |
| 2 | `noise_cellular.png` | 256x256 PNG-8 | Bruit cellulaire organique |
| 3 | `gradient_radial.png` | 256x256 PNG-8 | Gradient radial pour vignette |
| 4 | `gradient_linear_v.png` | 4x256 PNG-8 | Gradient vertical masque |
| 5 | `ramp_fire.png` | 256x4 PNG-24 | Ramp feu bleu→rouge→orange→jaune |
| 6 | `ramp_combo.png` | 256x4 PNG-24 | Ramp combo blanc→jaune→rouge |
| 7 | `pattern_01.png` | 512x512 PNG-8 | Motif geometrique triangles (tileable) |
| 8 | `pattern_02.png` | 512x512 PNG-8 | Motif geometrique hexagones |
| 9 | `pattern_03.png` | 512x512 PNG-8 | Motif geometrique losanges |
| 10 | `shimmer_streak.png` | 256x64 PNG-8 | Trainee reflet shader Shimmer |

**Outil recommande :** Photoshop (Filter > Render), Substance Designer (noise), Illustrator (patterns geometriques)

---

# ========================================
# SECTION 7 - ECRANS ET OVERLAYS
# ========================================

## 7.1 Ecran de Chargement ❌ MANQUANT

| # | Fichier | Dimensions | Description |
|---|---------|-----------|-------------|
| 1 | `loading_marmite_ss.png` | 512x512 (4x4, 128/frame) | Spritesheet marmite qui bout, 16 frames |
| 2 | `loading_spoon_bar.png` | 512x64 PNG-24 | Cuillere bois, 9-slice progress bar |
| 3 | `loading_spoon_fill.png` | 512x64 PNG-24 | Remplissage (sauce) |
| 4 | `loading_logo.png` | 512x256 PNG-24 | Logo "Mamie Cuisine" haute qualite |

---

## 7.2 Overlays Gameplay ❌ MANQUANTS

| # | Fichier | Dimensions | Description |
|---|---------|-----------|-------------|
| 1 | `overlay_vignette.png` | 1024x1024 PNG-8 | Vignette border glow |
| 2 | `overlay_screen_flash.png` | 4x4 PNG-24 | Blanc pur (alpha par code) |
| 3 | `overlay_pause_bg.png` | 4x4 PNG-24 | Noir semi-transparent |
| 4 | `transition_iris_mask.png` | 1024x1024 PNG-8 | Masque iris wipe |

---

## 7.3 Ecran Victoire / Defaite ❌ MANQUANTS

| # | Fichier | Dimensions | Description |
|---|---------|-----------|-------------|
| 1 | `victory_bg_burst.png` | 1024x1024 PNG-24 | Rayons lumineux starburst dores |
| 2 | `victory_banner.png` | 1024x256 PNG-24 | Banderole "Bravo!" decoree |
| 3 | `defeat_crack_overlay.png` | 1080x1920 PNG-24 | Fissures de verre subtiles |
| 4 | `star_large_full.png` | 256x256 PNG-24 | Grande etoile pleine |
| 5 | `star_large_empty.png` | 256x256 PNG-24 | Grande etoile vide |

---

# ========================================
# SECTION 8 - FONTS TYPOGRAPHIE
# ========================================

## 8.1 Police Titres (Decorative)

| Parametre | Valeur |
|-----------|--------|
| Candidats | **Baloo 2** (Google Fonts, gratuit), **Londrina Solid**, ou custom |
| Fichier | `MamieCuisine-Title.ttf` |
| Usage | Titres, CTA, DJAKOUADJO, nom du jeu |
| TMP SDF | Atlas 2048x2048, Sampling 64, Padding 4 |
| Presets | Normal, Outline 2px #000, Shadow (2,2) |

## 8.2 Police Corps (Clean)

| Parametre | Valeur |
|-----------|--------|
| Candidats | **Nunito** (Google Fonts), **Poppins**, **Inter** |
| Fichiers | `Regular.ttf` + `Bold.ttf` |
| Usage | HUD, descriptions, valeurs numeriques |
| TMP SDF | Atlas 1024x1024, Sampling 32, Padding 4 |
| Characters | FR + EN complet + chiffres + ponctuation |

**Outil :** TextMeshPro Font Asset Creator (inclus Unity)
**Total : 3 TTF → 3 Atlas TMP** ≈ 12-24 Mo GPU

---

# ========================================
# SECTION 9 - ATLAS ET ORGANISATION
# ========================================

## 9.1 Sprite Atlas Unity

| Atlas | Contenu | Taille | Status |
|-------|---------|--------|--------|
| **MarcheAtlas** | Ingredients + Obstacles | 2048x2048 | A creer |
| **CuisineAtlas** | Fillers + Specials | 2048x2048 | A creer |
| **BeverageAtlas** | Tuiles boissons + Containers | 2048x2048 | A creer |
| **UIAtlas_Icons** | Icones + Portraits Mamie | 2048x2048 | A creer |
| **UIAtlas_Panels** | Boutons + Panels + Frames + Jauges | 2048x2048 | A creer |
| **UIAtlas_HUD** | HUD animes, textes stylises | 1024x1024 | A creer |
| **VFXAtlas** | Particules + textures shader | 1024x1024 | A creer |
| **MapAtlas** | Noeuds carte, chemins, decorations | 1024x1024 | A creer |

## 9.2 Arborescence cible

```
Assets/_Project/Art/
├── Atlases/
│   ├── MarcheAtlas.spriteatlas
│   ├── CuisineAtlas.spriteatlas
│   ├── BeverageAtlas.spriteatlas
│   ├── UIAtlas_Icons.spriteatlas
│   ├── UIAtlas_Panels.spriteatlas
│   ├── UIAtlas_HUD.spriteatlas
│   ├── VFXAtlas.spriteatlas
│   └── MapAtlas.spriteatlas
├── Backgrounds/
│   ├── Abidjan/
│   ├── Village/
│   ├── Savane/
│   └── Menu/
├── Characters/
│   └── Mamie/
│       ├── Live2D/
│       ├── NAN/
│       ├── Adjoua/
│       ├── Affoue/
│       ├── Awa/
│       ├── Kadi/
│       ├── Lou/
│       ├── Therese/
│       └── Portraits/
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
    ├── PowerUpIcons/                 (→ aussi dans Resources/)
    └── VFX/
        ├── Particles/
        └── Spritesheets/
```

---

# ========================================
# SECTION 10 - OUTILS PAR TYPE DE TACHE
# ========================================

| Tache | Outil principal | Alternative | Budget |
|-------|-----------------|-------------|--------|
| **Tuiles/Ingredients** | Procreate (iPad) | Krita, Affinity Designer | 12.99€ / Gratuit / 69.99€ |
| **Icones UI** | Figma | Illustrator, Affinity Designer | Gratuit / Abo CC / 69.99€ |
| **Boutons/Panels** | Figma | Illustrator | Gratuit / Abo CC |
| **Portraits Mamie** | Procreate ou Clip Studio Paint | Photoshop, Krita | 12.99€-49.99€ / Abo CC / Gratuit |
| **Face parts Mamie** | Photoshop (calques) | Procreate + export | Abo CC / 12.99€ |
| **Illustrations plats** | Procreate | Photoshop, Clip Studio | 12.99€ / Abo CC / 49.99€ |
| **Backgrounds** | Photoshop | Procreate, GIMP | Abo CC / 12.99€ / Gratuit |
| **Carte CI** | Illustrator | Procreate, Figma | Abo CC / 12.99€ / Gratuit |
| **Animations Live2D** | Live2D Cubism Editor 5 | - | ~$300/an pro |
| **Spritesheets VFX** | Adobe Animate | Aseprite, After Effects | Abo CC / 19.99€ |
| **Textures shader** | Photoshop + Substance | GIMP, AwesomeBump | Abo CC / Gratuit |
| **Motifs geometriques** | Illustrator (pattern) | Inkscape, Figma | Abo CC / Gratuit |
| **Fonts custom** | FontForge | Glyphs Mini | Gratuit / 49.99€ |
| **Compression PNG** | TinyPNG / ImageOptim | PNGGauntlet | Web gratuit / Mac gratuit |
| **Sprite Atlas** | Unity 2D Sprite (natif) | TexturePacker | Inclus / $39.95 |
| **TMP Font Asset** | Unity TMP Creator | - | Inclus |

---

# ========================================
# SECTION 11 - RECAPITULATIF BUDGET
# ========================================

## Volume total

| Categorie | Fichiers | Source | GPU compresse |
|-----------|----------|--------|---------------|
| Tuiles (ingredients, fillers, specials, boissons) | ~65 | ~6 Mo | ~2 Mo |
| UI (boutons, panels, icones, jauges, power-ups) | ~100 | ~5 Mo | ~2 Mo |
| Backgrounds gameplay (3 zones) | 9 | ~18 Mo | ~6 Mo |
| Background menu | 3 | ~5 Mo | ~2 Mo |
| Carte CI | 10 | ~10 Mo | ~4 Mo |
| Fonts (TMP SDF) | 3 atlas | ~3 Mo | ~6 Mo |
| Particules + textures shader | ~25 | ~2 Mo | ~0.5 Mo |
| Spritesheets VFX | 5 | ~3 Mo | ~2 Mo |
| Illustrations plats (50 x 3) | ~150 | ~10 Mo | ~3 Mo |
| Personnages Mamie (portraits + face parts) | ~80 | ~8 Mo | ~2 Mo |
| Live2D (existant + animations) | 1 texture + 9 motions | ~1 Mo | ~1 Mo |
| Ecrans (victoire, defaite, loading, overlays) | ~15 | ~3 Mo | ~1 Mo |
| Textes stylises | 8 | ~1 Mo | ~0.3 Mo |
| **TOTAL** | **~475 fichiers** | **~75 Mo source** | **~32 Mo GPU** |

**Bilan APK :** ~32 Mo assets graphiques + ~10 Mo audio + ~15 Mo binaries Unity = **~57 Mo** (dans budget 80 Mo)

---

# ========================================
# SECTION 12 - PRIORITES DE PRODUCTION
# ========================================

```
PRIORITE 1 - BLOQUANT GAMEPLAY (Sprint actuel)
├── 12 icones Power-Up (9 normaux + 3 legendaires)  [128x128]
│   → Resources/PowerUpIcons/ et Resources/LegendaryIcons/
├── 6 portraits Mamie (au moins neutral)             [256x256]
│   → SO_MamieData.portrait
├── Boutons UI (3 styles x 3 etats = 9 fichiers)    [256x64]
├── Icones de base (cauri, coeur, etoile, moves)     [96x96]
├── Panneaux principaux (popup dark, HUD)            [256x256]
├── Grid frame                                        [512x512]
├── Jauges (fire gauge bg + fill)                     [64x256]
├── 35 sprites ingredients                               [256x256]
├── 5 sprites fillers                                    [256x256]
├── 3 sprites specials                                   [256x256]
├── 2 backgrounds grille                                 [1920x1080]
└── Sprites obstacles (Caisse, Obstacle)                 [256x256]

PRIORITE 2 - EXPERIENCE COMPLETE (1-2 sprints)
├── 15 illustrations plats principaux                 [256x256]
│   → Alloco, Garba, Kedjenou, Foutou, Placali...
├── 60 face parts (6 Mamies x 10 parts)              [variable]
├── 28 tuiles boissons                                [256x256]
├── 8 containers boissons                             [256x512]
├── Backgrounds gameplay Zone 1 Abidjan (3 couches)  [1080x1920]
├── Background menu (3 couches)                       [1080x1920]
├── Toutes les icones UI restantes (35 total)         [96x96]
├── Panneaux restants (card, tooltip, dialog, badge)
├── Font titres + corps → TMP SDF
└── Ecran victoire/defaite assets                     [variable]

PRIORITE 3 - POLISH ET CONTENU (2-4 sprints)
├── 35 illustrations plats supplementaires            [256x256]
├── Backgrounds Zone 2 Village + Zone 3 Savane
├── Carte Cote d'Ivoire complete (10 assets)
├── Particules VFX (12 fichiers)
├── Textes stylises (DJAKOUADJO, combos)
├── Overlays et transitions
├── Loading screen marmite spritesheet
└── Logo "Mamie Cuisine"

PRIORITE 4 - FINITION PREMIUM (post-launch)
├── Spritesheets VFX animes (5 sheets)
├── Textures shader (noise, patterns)
├── Animations Live2D Mamie (9 motions)
├── Portraits Mamie supplementaires (emotions)
├── Grid frame glow (fever mode)
├── Illustrations plats locked + miniatures
└── Variants saisonniers / evenementiels
```

---

# ========================================
# SECTION 13 - BRIEF ARTISTE (A ENVOYER)
# ========================================

## Checklist livraison artiste

Pour chaque lot livre :
- [ ] Tous les sprites aux dimensions specifiees
- [ ] PNG-24 avec canal alpha (sauf backgrounds JPG)
- [ ] Nommage conforme (snake_case, prefixe type)
- [ ] Structure dossiers respectee
- [ ] Fichiers sources (.psd, .ai, .procreate) fournis
- [ ] Preview sheet (mosaique de tous les sprites du lot)
- [ ] Couleurs conformes a SO_ColorPalette.cs
- [ ] Test lisibilite a 64x64px (zoom out)
- [ ] Contours noirs 2-3px sur tous les elements de jeu
- [ ] Pas de details < 4px (invisibles sur device budget)

## References visuelles
- **Style general :** Moderne, flat colore avec profondeur subtile. Ref : Candy Crush (clarte) + Bejeweled (eclat)
- **Palette :** Couleurs vives et saturees, contrastes forts, inspirations culinaires africaines
- **Mood :** Chaleureux, appetissant, festif, familial, contemporain
- **Eviter :** Realisme photographique, ombres dures, palette froide, style retro ou vintage

## Workflow d'import
1. Artiste livre PNG dans dossier `Livraison_Sprites/`
2. Integrer dans `Assets/_Project/Sprites/` ou `Art/` selon categorie
3. `SpriteImportProcessor.cs` applique compression auto
4. Assigner dans `TileSpriteConfig` ou `SO_MamieData` ou `SO_PowerUpData`
5. Valider dans PrototypeGrid scene
6. Test build Android device budget
