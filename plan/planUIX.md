# Plan UI/UX - Mamie Cuisine
**Objectif :** Transformer Mamie Cuisine en reference visuelle du match-3 mobile africain en 2026
**Benchmark :** Royal Match, Candy Crush Saga, Toon Blast, Homescapes
**Contrainte :** 30 FPS stable sur Tecno Spark 10 / APK < 80 Mo / RAM < 300 Mo

---

## Vue d'ensemble

Le plan est divise en **5 phases** progressives. Chaque phase apporte un saut qualitatif visible et testable. L'ordre est concu pour maximiser l'impact percu le plus tot possible.

```
Phase 1 - Fondations & Juice        (2 semaines)  ← impact immediat
Phase 2 - VFX & Feedback visuel     (2 semaines)  ← wow factor
Phase 3 - Ecrans & Transitions      (2 semaines)  ← experience complete
Phase 4 - Polish & Micro-details    (2 semaines)  ← finition premium
Phase 5 - Performance & Accessibilite (1 semaine) ← optimisation finale
```

---

# Phase 1 - Fondations & Tile Juice
**Duree :** 2 semaines
**Agents leads :** UI/UX + Gameplay
**Prerequis :** Aucun

## Objectifs
- Integrer DOTween Pro comme moteur d'animation UI
- Creer le systeme Canvas uGUI de base
- Rendre chaque interaction avec les tuiles satisfaisante ("juicy")
- Mettre en place le HUD de gameplay anime

---

## 1.1 Integration DOTween Pro (UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 1.1.1 | Installer DOTween Pro via Package Manager | Importer le package, configurer les modules (UI, TextMeshPro, Physics) via DOTween Utility Panel | DOTween.Init() appele au boot, pas d'erreur console |
| 1.1.2 | Migrer TileView.AnimateMoveTo vers DOTween | Remplacer les coroutines manuelles par `transform.DOMove()` avec `Ease.OutBack` | Meme comportement visuel, code plus propre, < 0.5ms par tween |
| 1.1.3 | Migrer GravitySystem animations | Remplacer le RunParallel coroutine par DOTween Sequences | Cascades identiques, utilisation de `DOTween.Sequence()` |
| 1.1.4 | Creer TweenPresets.cs | Classe statique avec presets reutilisables : PopIn, PopOut, PunchScale, ShakePosition, BounceIn, ElasticOut | Presets accessibles depuis tout le projet |
| 1.1.5 | Configurer DOTween pour budget phones | SetCapacity(200, 50), recycler les tweens, SetAutoKill(true) | Pas de GC spike > 1ms lie aux tweens |

---

## 1.2 Tile Juice System (Gameplay + UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 1.2.1 | Squash & Stretch au swap | Pendant le swap : scale X 1.2/Y 0.8 au depart, X 0.8/Y 1.2 a l'arrivee, retour 1.0 avec Ease.OutElastic | Effet caoutchouc visible et satisfaisant |
| 1.2.2 | Bounce a l'atterrissage (gravity) | Quand une tuile termine sa chute : DOPunchScale(Vector3(0, -0.15f, 0), 0.2f, 1) | Rebond elastique a chaque arret |
| 1.2.3 | Pop de destruction | A la destruction : DOScale(1.3f, 0.08f) puis DOScale(0f, 0.07f) + DOFade(0, 0.07f) simultane | Tuile grossit puis disparait avec punch |
| 1.2.4 | Shake au swap invalide | Si swap refuse : DOShakePosition(0.3f, 0.1f, 10) + retour position initiale | Feedback clair que le move est invalide |
| 1.2.5 | Pulse de selection | Quand une tuile est touchee : DOScale en boucle 1.0 → 1.08 → 1.0 (PingPong, 0.4s) + legere rotation DORotate(0,0,2) | Tuile selectionnee clairement identifiable |
| 1.2.6 | Anticipation au swipe | Au debut du swipe, la tuile bouge de 0.1 unit dans la direction du doigt (DOMove partiel) | Sensation de "prise" sur la tuile |
| 1.2.7 | Stagger d'apparition initiale | Au debut du niveau, tuiles apparaissent en cascade top→bottom avec 0.02s de delai par ligne, DOScale(0→1, 0.2s, Ease.OutBack) | Grille se "remplit" de maniere vivante |

---

## 1.3 HUD Gameplay Anime (UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 1.3.1 | Score Counter anime | TextMeshPro avec DOCounter (int lerp du score precedent au nouveau). PunchScale(1.2f) a chaque changement. Couleur flash jaune pendant 0.2s | Score qui "roule" de maniere satisfaisante |
| 1.3.2 | Moves Counter avec urgence | Badge arrondi. Quand moves <= 5 : DOColor rouge + DOPunchScale pulse en boucle. Quand moves == 1 : texte qui tremble (DOShakePosition) | Tension visible sur les derniers coups |
| 1.3.3 | Combo Counter popup | Texte qui apparait au-dessus de la grille : "x2", "x3"... Scale 0→1.5→1.0 (Ease.OutBack) + DOMove vers le haut de 50px + DOFade apres 1s | Combos clairement celebres |
| 1.3.4 | Fire Gauge refonte | Barre verticale avec : gradient dynamique (vert→jaune→orange→rouge), particules flammes au sommet, glow pulse quand > 80%, tremblement quand < 20% | Jauge vivante et informative |
| 1.3.5 | Dish Progress tracker | Icones circulaires des plats objectifs. Fill radial anime quand un ingredient est collecte. Check mark avec DOPunchScale + particules quand un plat est complete | Progression des recettes toujours visible |
| 1.3.6 | Panier animation | Quand un ingredient est collecte : sprite qui vole du point de match vers le panier avec courbe de Bezier (DOPath). Le panier fait un petit bounce a la reception | Lien visuel clair entre match et collection |
| 1.3.7 | Power-up buttons refonte | Boutons circulaires avec : glow pulse quand disponibles (DOFade en boucle), DOPunchScale au tap, cooldown radial fill anime, icone shake quand pret | Boutons attractifs et informatifs |

---

## 1.4 Canvas Architecture (UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 1.4.1 | Creer GameplayCanvas | Canvas (Screen Space - Overlay), CanvasScaler (Scale with Screen Size, ref 1080x1920, Match 0.5) | Canvas adaptatif a toutes les resolutions |
| 1.4.2 | Layout HUD Top | Horizontal layout : [Score] [Level info] [Moves]. Ancrage top, padding safe area | Barre superieure toujours visible et propre |
| 1.4.3 | Layout HUD Bottom | Horizontal layout pour les power-ups. Ancrage bottom, padding safe area + navigation bar | Boutons accessibles au pouce |
| 1.4.4 | Layout HUD Lateral | Fire gauge a droite, Panier/Dish progress a gauche. VerticalLayoutGroup | Elements lateraux non-intrusifs |
| 1.4.5 | SafeAreaAdapter.cs | Composant qui ajuste un RectTransform aux safe areas (notch, barre systeme, coins arrondis) | UI jamais cachee par le hardware |
| 1.4.6 | UIManager.cs | Singleton qui gere les layers (Background, Gameplay, HUD, Popup, Overlay). Z-ordering garanti | Gestion propre des couches UI |

---

# Phase 2 - VFX & Feedback Visuel
**Duree :** 2 semaines
**Agents leads :** UI/UX + Gameplay
**Prerequis :** Phase 1

## Objectifs
- Systeme de particules pour chaque action gameplay
- Shaders custom pour les effets visuels
- Camera effects pour les moments forts
- Feedback visuel complet pour chaque event

---

## 2.1 Particle System Manager (UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 2.1.1 | VFXPoolManager.cs | Pool de ParticleSystems par type d'effet. Pre-warm 5 instances par type. Auto-recycle quand l'emission est terminee | Zero allocation a runtime, < 0.3ms par effet |
| 2.1.2 | Match Burst particles | Burst de 8-12 particules aux couleurs de l'ingredient. Vitesse radiale, gravite legere, fade out 0.4s. Taille 0.1-0.2 units | Explosion coloree satisfaisante a chaque match |
| 2.1.3 | Cascade Sparkle trail | Trainee de particules dorées qui suit les tuiles en cascade. Emission continue pendant la chute. Billboard sprites etoile | Cascades visuellement spectaculaires |
| 2.1.4 | Elan (line clear) VFX | Rayon lumineux horizontal/vertical, largeur 0.3 units, duree 0.3s. Particules le long de la ligne. Flash blanc au point d'activation | Sensation de puissance |
| 2.1.5 | Explosion (3x3) VFX | Onde de choc circulaire (sprite scale 0→3 + fade). Debris de tuiles qui volent. Camera shake 0.15s | Impact massif |
| 2.1.6 | Tornade VFX | Particules en spirale ascendante (velocity over lifetime : orbite). Duree 0.5s. Aspiration des tuiles cibles vers le centre | Effet tourbillon impressionnant |
| 2.1.7 | Dish Complete celebration | Confettis (50 particules, couleurs wax). Etoiles dorees centrales. Flash screen blanc 0.05s. Texte "Plat Complete!" avec DOPunchScale | Moment de victoire memorable |
| 2.1.8 | Fire Gauge ember particles | Particules flamme au sommet de la jauge. Intensite proportionnelle au niveau. Quand gauge pleine : eruption de particules | Jauge vivante et dynamique |

---

## 2.2 Shaders Custom (UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 2.2.1 | UIGlow.shader | Shader URP pour halo lumineux. Proprietes : _GlowColor, _GlowIntensity, _GlowRadius. Compatible Sprite et UI Image | Glow visible et performant (1 draw call) |
| 2.2.2 | TileDissolve.shader | Dissolution noise-based pour destruction de tuiles. Proprietes : _DissolveAmount (0→1), _EdgeColor, _EdgeWidth. URP Lit Sprite | Alternative visuelle au simple fade out |
| 2.2.3 | OutlinePulse.shader | Contour anime pour selection/suggestion. Proprietes : _OutlineColor, _OutlineWidth, _PulseSpeed. Anime par _Time | Tuile selectionnee/suggeree bien visible |
| 2.2.4 | GradientBar.shader | Gradient multi-stop pour la fire gauge. Proprietes : _FillAmount, _Color1-4, _Threshold1-3. Anime avec glow pulse | Jauge avec degrade fluide et vivant |
| 2.2.5 | KawaseBlur.shader | Blur multi-pass pour background des popups. 3 passes max pour performance. RenderTexture downsample x4 | Popups avec background floute elegant |
| 2.2.6 | Shimmer.shader | Reflet lumineux qui traverse les tuiles speciales. Proprietes : _ShimmerSpeed, _ShimmerAngle, _ShimmerWidth | Tuiles speciales identifiables au premier regard |
| 2.2.7 | WaxPattern.shader | Motif geometrique wax anime pour transitions. Proprietes : _PatternScale, _Progress (0→1), _Color1, _Color2 | Transitions culturellement distinctives |

---

## 2.3 Camera Effects (Gameplay)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 2.3.1 | CameraShake.cs | Perlin noise shake. Parametres : duree, magnitude, frequence. Intensite variable selon l'event | Shake naturel, pas mecanique |
| 2.3.2 | ScreenFlash.cs | Overlay plein ecran blanc/dore. DOFade(alpha 0.3→0, duree 0.1s). Declenche sur mega-combo et dish complete | Flash impact sans etre agressif |
| 2.3.3 | ScreenBorderGlow.cs | Vignette coloree qui s'intensifie avec les cascades. Gradient : cascade x2 = bleu subtil, x3 = violet, x4+ = dore | Intensite visuelle progressive |
| 2.3.4 | CameraZoom.cs (subtil) | Leger zoom (ortho size -0.2) pendant les cascades, retour apres. DOTween avec Ease.InOutSine | Sensation d'immersion accrue |

---

## 2.4 Text Popups System (UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 2.4.1 | FloatingTextManager.cs | Pool de TextMeshPro. Spawn au point du match. Animation : scale 0→1 (OutBack) + move up 80px + fade out. Duree totale 1s | Textes fluides sans allocation |
| 2.4.2 | Match quality texts | "Bien!" (match 3, blanc), "Super!" (match 4, jaune, plus gros), "Excellent!" (match 5, orange, encore plus gros), "DJAKOUADJO!" (5+ cascade, rouge, plein ecran, shake) | Chaque match celebre proportionnellement |
| 2.4.3 | Score delta popup | "+50", "+100"... apparait au point du match. Couleur selon la valeur. Rejoint le score counter avec courbe bezier | Lien visuel entre action et score |
| 2.4.4 | Multiplicateur combo | "x2", "x3"... de plus en plus gros et colore. Reste visible tant que la cascade continue. Pulse a chaque nouveau combo | Multiplicateur toujours visible |
| 2.4.5 | Messages contextuels | "Dernier coup!" (quand moves == 1), "Objectif atteint!" (quand dish complete), "Feu maximum!" (quand fire gauge pleine) | Informations gameplay communiquees visuellement |

---

# Phase 3 - Ecrans & Transitions
**Duree :** 2 semaines
**Agents leads :** UI/UX
**Prerequis :** Phase 1, Phase 2

## Objectifs
- Chaque ecran est un moment visuel soigne
- Transitions fluides et thematiques entre les ecrans
- Menus interactifs et animes
- Experience utilisateur complete du lancement au game over

---

## 3.1 Main Menu (UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 3.1.1 | Background parallax | 3 layers (fond cuisine, etageres, vapeur/epices). Mouvement subtil au gyroscope ou touch position. Defilement lent automatique | Profondeur visuelle immersive |
| 3.1.2 | Logo animation entree | Logo "Mamie Cuisine" : lettres arrivent une par une (DOScale + DOFade, 0.05s entre chaque), puis PunchScale global | Entree memorable |
| 3.1.3 | Boutons cascade | Boutons principaux (Jouer, Carte, Boutique, Reglages) arrivent un par un depuis la droite (DOAnchorPosX + DOFade, 0.1s delai entre chaque) | Navigation claire et animee |
| 3.1.4 | Mamie Live2D en menu | Mamie visible sur le cote. Idle animation (clignements, respiration). Reagit au tap (surprise → sourire). Phrase aleatoire au tap | Personnage vivant et attachant |
| 3.1.5 | Daily reward indicator | Badge notification sur le bouton. Pulse dore. Chiffre du jour en overlay | Incitation a ouvrir le jeu chaque jour |
| 3.1.6 | Ambiance menu | Particules legeres (vapeur, epices flottantes). Lumiere chaude animee (intensite subtile en boucle) | Atmosphere chaleureuse de cuisine africaine |

---

## 3.2 Level Start Sequence (UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 3.2.1 | Briefing screen | Affiche : nom du plat, ingredients requis (icones), objectif, nombre de moves. Tous les elements arrivent en sequence animee | Joueur comprend l'objectif avant de jouer |
| 3.2.2 | Countdown 3-2-1 | Chiffres geants au centre. Chacun : DOScale(0→1.5, OutBack) + DOScale(1.5→0.8) + DOFade. Duree 0.6s par chiffre. "C'est parti!" a la fin | Moment de preparation excitant |
| 3.2.3 | Grid reveal | Apres countdown : grille apparait avec stagger animation (Phase 1.2.7). Camera fait un leger zoom in (ortho size ajustement) | Debut de partie dynamique |
| 3.2.4 | HUD slide-in | Elements HUD arrivent depuis les bords (top, bottom, sides) avec DOAnchorPos + Ease.OutBack. Delai 0.1s entre chaque element | HUD se met en place elegamment |

---

## 3.3 Level End Screens (UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 3.3.1 | Victory screen - Score | Background dore semi-transparent. Score count-up anime (DOCounter rapide). PunchScale a chaque palier (1 etoile, 2 etoiles, 3 etoiles) | Satisfaction de voir son score monter |
| 3.3.2 | Victory screen - Etoiles | 3 etoiles arrivent une par une. Chaque etoile obtenue : tombe d'en haut avec DOAnchorPosY + rotation + bounce. Etoile vide = grise. Particules dorees a l'impact | Moment de recompense iconique |
| 3.3.3 | Victory screen - Plats | Les plats prepares defilent avec nom et image. DOScale entree + slide. Nouveau plat = badge "Nouveau!" pulse | Fierte culinaire |
| 3.3.4 | Victory screen - Boutons | "Niveau suivant" (vert, pulse doux), "Rejouer" (bleu), "Carte" (marron). Apparition en cascade | Navigation post-victoire claire |
| 3.3.5 | Defeat screen | Ecran assombri. Texte "Pas assez de coups..." Mamie triste (Live2D emotion). Bouton "Reessayer" large et pulse. Option "Ajouter 5 coups" (rewarded ad) | Defaite non-punitive, encourageante |
| 3.3.6 | New Record celebration | Si nouveau record : confettis supplementaires, texte "NOUVEAU RECORD!" dore en rotation, camera shake joyeux | Records celebres dignement |

---

## 3.4 Transitions Thematiques (UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 3.4.1 | TransitionManager.cs | Singleton gerant les transitions. Queue de transitions. Callback OnTransitionMidpoint pour le changement de scene reel | Transitions jamais interrompues |
| 3.4.2 | Wax Wipe transition | Motif geometrique wax (shader WaxPattern) qui couvre l'ecran de gauche a droite puis se retire. Couleurs alternees selon la destination | Transition signature culturelle |
| 3.4.3 | Circle Iris transition | Cercle qui se ferme sur un point (la tuile matchee ou le centre). Noir → scene change → cercle s'ouvre. Classique et efficace | Transition cinematique |
| 3.4.4 | Fade + Slide transition | Ecran actuel slide vers la gauche + fade. Nouvel ecran arrive par la droite. Duree 0.4s | Transition standard rapide |
| 3.4.5 | Marmite Loading screen | Marmite au centre qui bout (sprite sheet animation). Progress bar en forme de cuillere en bois qui se remplit. Tips aleatoires en bas | Loading screen engageant et thematique |
| 3.4.6 | Market → Kitchen transition | Ingredients selectionnes volent du panier vers une marmite. La marmite se ferme. Wipe vers la cuisine | Transition narrative entre les 2 stages |

---

## 3.5 Pause & Settings (UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 3.5.1 | Pause overlay refonte | Background blur (KawaseBlur shader). Menu central slide-in depuis le haut. Boutons : Reprendre, Reglages, Quitter | Pause elegante et non-jarring |
| 3.5.2 | Resume countdown | Quand on reprend : overlay semi-transparent, 3-2-1 anime (meme style que level start), disparait a "1" | Joueur a le temps de se preparer |
| 3.5.3 | Settings polish | Sliders custom avec thumb anime. Toggles avec animation on/off (DOAnchorPosX du knob + changement couleur). Preview audio en temps reel | Reglages premium et reactifs |

---

# Phase 4 - Polish & Micro-Details
**Duree :** 2 semaines
**Agents leads :** UI/UX + Audio
**Prerequis :** Phase 1, 2, 3

## Objectifs
- Micro-interactions partout
- Coherence visuelle totale
- Audio-visual sync
- Details qui font la difference entre "bon" et "exceptionnel"

---

## 4.1 Micro-Interactions (UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 4.1.1 | Touch ripple effect | Cercle qui s'etend depuis le point de touch (sprite + DOScale + DOFade). Rayon max 0.5 units. Duree 0.3s | Feedback tactile visuel immediat |
| 4.1.2 | Swipe trail | Trainee legere derriere le doigt pendant le swipe. 3-4 sprites en queue avec alpha decroissant. Couleur selon l'ingredient | Geste du joueur rendu visible |
| 4.1.3 | Hint system | Apres 5s d'inactivite : tuiles suggerees font un DOPunchScale subtil + shimmer shader actif. Apres 10s : fleche animee indiquant le move | Aide au joueur sans intrusion |
| 4.1.4 | Idle ambiance | Particules vapeur legere au-dessus de la grille. Tuiles font un micro-mouvement aleatoire (DOMove ±0.02 units, 2-3s random interval) | Grille vivante meme sans input |
| 4.1.5 | Button press juice | Tous les boutons UI : DOScale(0.92f) au press, DOScale(1.05f) puis DOScale(1.0f) au release avec Ease.OutBack. Haptic feedback | Chaque bouton est satisfaisant a presser |
| 4.1.6 | Number changes | Tout nombre qui change (score, cauris, moves) : color flash + scale punch. Augmentation = vert flash. Diminution = rouge flash | Changements numeriques toujours remarques |

---

## 4.2 Audio-Visual Sync (Audio + UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 4.2.1 | SFX par ingredient | Son unique a chaque type d'ingredient au match. Court (< 0.2s), melodique. Gamme pentatonique pour que les combos sonnent bien ensemble | Match sonore distinctif |
| 4.2.2 | Combo crescendo audio | Son de base + layer supplementaire par niveau de combo. Volume et pitch augmentent. DJAKOUADJO = sample vocal complet | Audio qui monte en intensite avec le gameplay |
| 4.2.3 | UI feedback sounds | Sons courts pour : tap bouton, swipe, invalid move, score increase, star earned, popup open/close | Chaque interaction a un retour sonore |
| 4.2.4 | Haptic patterns | Tap = impact leger (15ms). Match = medium (25ms). Combo x3+ = double (15ms + 15ms avec 50ms gap). DJAKOUADJO = pattern long (success pattern) | Vibrations coherentes avec l'intensite |
| 4.2.5 | Musique reactive | BPM de la musique module la vitesse des animations idle. Lors des cascades : layer musical supplementaire s'ajoute | Musique et gameplay en symbiose |
| 4.2.6 | Mamie voice reactions | Mamie dit "Bravo!" (combo), "Ah ah!" (cascade), "Waouh!" (special), "Aie aie!" (fire gauge basse). 2-3 variations par trigger. Cooldown 8s | Personnage vivant et reactif |

---

## 4.3 Coherence Visuelle (UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 4.3.1 | UIStyleGuide.cs | Classe statique : couleurs officielles, font sizes (Title 48, Header 36, Body 24, Caption 18), spacings (S 8, M 16, L 24, XL 32), corner radius | Style uniforme dans toute l'app |
| 4.3.2 | Custom fonts | 2 fonts : titre decorative afro-inspiree (Londrina Solid ou custom), corps clean (Nunito ou Poppins). TextMeshPro SDF avec outline et shadow presets | Typographie distinctive et lisible |
| 4.3.3 | Icon set unification | Toutes les icones en style flat avec outline 2px. Palette wax. Tailles : 64x64 (bouton), 96x96 (HUD), 128x128 (menu) | Icones coherentes partout |
| 4.3.4 | Button style system | 3 styles : Primary (orange fill, white text), Secondary (outline, colored text), Tertiary (text only). Chacun avec states normal/pressed/disabled | Boutons consistants |
| 4.3.5 | Grid frame decoratif | Bordure en bois sculpte (motifs Baoule). Coins decoratifs. Sprite slice 9-patch pour adaptation | Encadrement de la grille premium |
| 4.3.6 | Background system | 3 backgrounds par zone de la carte (Abidjan = moderne, Interieur = rural, Nord = savane). Parallax 2 layers. Interchange via SO | Variete visuelle selon la progression |

---

## 4.4 Mamie Character Polish (UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 4.4.1 | Mamie reactions gameplay | Emotions Live2D liees aux events : Happy (match 4+), Surprised (cascade x3+), Thinking (hint needed), Sad (fire gauge < 20%), Angry (near defeat) | Mamie est un coach emotionnel |
| 4.4.2 | Mamie celebration | A la victoire : animation speciale de danse/joie. Confettis autour d'elle. Dur 2s | Victoire partagee avec Mamie |
| 4.4.3 | Mamie tutorial expressions | Pendant les dialogues tutoriel : emotions synchronisees au texte. Sourcils, bouche, yeux changent selon le propos | Dialogue expressif et engageant |
| 4.4.4 | Mamie miniature HUD | Petit portrait de Mamie dans le HUD (coin). Change d'expression selon l'etat du jeu. Tap = phrase d'encouragement aleatoire | Presence constante et utile |

---

# Phase 5 - Performance & Accessibilite
**Duree :** 1 semaine
**Agents leads :** QA + UI/UX
**Prerequis :** Phase 1, 2, 3, 4

## Objectifs
- Toutes les animations a 30 FPS stable sur Tecno Spark 10
- Accessibilite (daltonisme, taille texte, sous-titres)
- Tests sur 7 appareils cibles
- Optimisation memoire UI

---

## 5.1 Performance Optimization (QA)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 5.1.1 | Particle budget system | Max particles on screen : 200. LOD system : budget phones = particules reduites de 50%. Profiler check | < 2ms pour tous les VFX combines |
| 5.1.2 | Shader LOD | Shaders avec variantes low-quality (pas de blur, glow simplifie). Auto-detect via SystemInfo.graphicsMemorySize | Shaders fonctionnent sur Mali-G52 |
| 5.1.3 | DOTween cleanup | Audit : kill all tweens on scene change. MaxTweeners(200). Pool recycling. Verifier zero leak | Pas de memory leak DOTween |
| 5.1.4 | Atlas sprites UI | Packer tous les sprites UI dans 1-2 atlas (2048x2048 max). Reduire draw calls UI a < 15 par frame | Batching UI optimal |
| 5.1.5 | Canvas optimization | Subdiviser le GameplayCanvas en sous-canvas (HUD statique vs HUD dynamique) pour eviter les rebuilds inutiles | Canvas rebuild < 0.5ms |
| 5.1.6 | Profiling 7 devices | Test sur : Tecno Spark 10, Infinix Hot 30, Samsung A14, iPhone SE2, Redmi 12, Huawei Y9, Samsung S21 | 30 FPS stable sur tous les devices cibles |

---

## 5.2 Accessibilite (UI/UX)

| # | Tache | Detail technique | Critere d'acceptation |
|---|-------|-----------------|----------------------|
| 5.2.1 | Mode daltonien | Option dans Settings. Ajoute des icones/formes sur chaque ingredient en plus de la couleur. 3 modes : Protanopie, Deuteranopie, Tritanopie | Jeu jouable sans distinction de couleur |
| 5.2.2 | Taille texte | 3 options : Normal, Grand, Tres Grand. Multiplie les font sizes (1x, 1.25x, 1.5x). Affecte tous les TextMeshPro | Textes lisibles pour tous |
| 5.2.3 | Sous-titres ameliores | Background semi-opaque derriere les sous-titres. Position ajustable (haut/bas). Taille liee au setting texte | Sous-titres toujours lisibles |
| 5.2.4 | Contraste UI | Verifier ratio contraste >= 4.5:1 (WCAG AA) pour tous les textes sur tous les backgrounds. Ajuster si necessaire | Conformite WCAG AA |
| 5.2.5 | Touch targets | Tous les boutons interactifs >= 48x48 dp (44pt iOS). Espacement minimum 8dp entre boutons adjacents | Boutons faciles a toucher |

---

# Inventaire des fichiers a creer

## Nouveaux Scripts (estimations)

```
Assets/_Project/Scripts/UI/
├── Core/
│   ├── UIManager.cs                    (Phase 1)
│   ├── SafeAreaAdapter.cs              (Phase 1)
│   ├── UIStyleGuide.cs                 (Phase 4)
│   └── CanvasLayerManager.cs           (Phase 1)
├── HUD/
│   ├── ScoreDisplay.cs                 (Phase 1)
│   ├── MovesDisplay.cs                 (Phase 1)
│   ├── ComboDisplay.cs                 (Phase 1)
│   ├── FireGaugeDisplay.cs             (Phase 1)
│   ├── DishProgressDisplay.cs          (Phase 1)
│   ├── PanierAnimation.cs             (Phase 1)
│   └── PowerUpButton.cs               (Phase 1)
├── Screens/
│   ├── MainMenuScreen.cs              (Phase 3)
│   ├── LevelStartSequence.cs          (Phase 3)
│   ├── VictoryScreen.cs               (Phase 3)
│   ├── DefeatScreen.cs                (Phase 3)
│   ├── PauseOverlay.cs                (Phase 3)
│   └── LoadingScreen.cs               (Phase 3)
├── Transitions/
│   ├── TransitionManager.cs           (Phase 3)
│   ├── WaxWipeTransition.cs           (Phase 3)
│   ├── CircleIrisTransition.cs        (Phase 3)
│   └── FadeSlideTransition.cs         (Phase 3)
├── VFX/
│   ├── VFXPoolManager.cs              (Phase 2)
│   ├── MatchBurstVFX.cs              (Phase 2)
│   ├── CascadeSparkleVFX.cs          (Phase 2)
│   ├── SpecialTileVFX.cs             (Phase 2)
│   ├── FloatingTextManager.cs         (Phase 2)
│   └── ScreenEffects.cs              (Phase 2)
├── Camera/
│   ├── CameraShake.cs                 (Phase 2)
│   ├── ScreenFlash.cs                 (Phase 2)
│   └── ScreenBorderGlow.cs           (Phase 2)
├── Animation/
│   ├── TweenPresets.cs                (Phase 1)
│   ├── ButtonJuice.cs                 (Phase 4)
│   ├── NumberAnimator.cs              (Phase 4)
│   └── HintSystem.cs                  (Phase 4)
└── Accessibility/
    ├── ColorBlindMode.cs              (Phase 5)
    └── TextSizeManager.cs             (Phase 5)
```

## Nouveaux Shaders

```
Assets/_Project/Shaders/
├── UIGlow.shadergraph                 (Phase 2)
├── TileDissolve.shadergraph           (Phase 2)
├── OutlinePulse.shadergraph           (Phase 2)
├── GradientBar.shadergraph            (Phase 2)
├── KawaseBlur.shader                  (Phase 2)
├── Shimmer.shadergraph                (Phase 2)
└── WaxPattern.shadergraph             (Phase 2)
```

## Assets a produire (travail artiste)

```
Assets/_Project/Art/
├── UI/
│   ├── Buttons/          (3 styles x 3 states = 9 sprites)
│   ├── Icons/            (~30 icones)
│   ├── Frames/           (grid frame 9-patch, panel frames)
│   ├── Backgrounds/      (3 zones x 3 layers = 9 images)
│   └── Fonts/            (2 fonts TMP SDF)
├── VFX/
│   ├── Particles/        (star, spark, smoke, confetti sprites)
│   └── Textures/         (noise, gradient, wax pattern)
└── Transitions/
    └── WaxPatterns/      (3-4 motifs geometriques)
```

---

# Metriques de succes

| Metrique | Objectif |
|----------|----------|
| FPS moyen (Tecno Spark 10) | >= 30 FPS stable |
| Draw calls UI | < 15 par frame |
| Temps de transition | < 0.6s |
| Temps chargement niveau | < 2s |
| Memoire UI totale | < 40 Mo |
| Taille APK impact UI | < +15 Mo |
| Score "satisfaction" testeurs | > 4/5 sur le feel des tuiles |
| Crash rate UI | 0% |
| WCAG AA compliance | 100% des textes |
| Touch target compliance | 100% des boutons >= 48dp |

---

# Dependances externes

| Package | Version | Usage |
|---------|---------|-------|
| DOTween Pro | 1.2.x+ | Toutes les animations UI et gameplay |
| TextMeshPro | Inclus Unity 6 | Tous les textes |
| Unity UI | Inclus Unity 6 | Canvas, uGUI |
| Universal RP | 17.x (deja installe) | Shaders custom |
| Shader Graph | Inclus URP 17 | Shaders visuels |

---

# Timeline resumee

| Semaine | Phase | Livrable principal |
|---------|-------|--------------------|
| S1-S2 | Phase 1 | Tile juice + HUD anime + DOTween |
| S3-S4 | Phase 2 | VFX complets + Shaders + Camera FX |
| S5-S6 | Phase 3 | Tous les ecrans + Transitions wax |
| S7-S8 | Phase 4 | Micro-interactions + Audio sync + Polish |
| S9 | Phase 5 | Perf + Accessibilite + Tests devices |

**Total : 9 semaines pour une UI/UX de niveau premium**
