# Plan: Map World-Class - Analyse & Upgrade

> Analyse experte multi-agent de la carte Cote d'Ivoire
> Date: 2026-03-22
> Equipe: UI/UX, Gameplay, Audio, Architecture

---

## DIAGNOSTIC: Etat actuel vs Standards 2026

### Ce qui existe
- `CoteIvoireMapUI.cs` : ScrollRect vertical avec 50 noeuds
- `MapNodeUI.cs` : 3 etats (locked/available/completed) par simple changement de couleur
- `LevelInfoPopupUI.cs` : Popup enrichie avec ingredients, Mamie, budget -- mais Show/Hide instantane (SetActive)
- `LevelUnlockedPopupUI.cs` : Animation basique scale 0->1.2->1.0 via coroutine
- `MapPrefabWiringEditor.cs` : Genere les 50 noeuds dans l'editeur
- `LevelManager.cs` : Progression lineaire, PlayerPrefs JSON

### Verdict brutal
**Ce n'est PAS une carte -- c'est une ListView.** Les jeux de reference (Candy Crush, Royal Match, Cookie Run Kingdom, Monopoly GO) traitent la carte comme le coeur emotionnel du jeu. Actuellement, Mamie Cuisine a des cercles colores dans un ScrollRect. L'ecart est enorme mais comblable.

---

## 1. UI/UX -- CE QUI MANQUE CRITIQUEMENT

### 1.1 Probleme fondamental: Aucune narration visuelle
| Element | Actuel | Standard 2026 |
|---|---|---|
| Background | Rectangle beige (#D9C7A5) | Art illustre par zone (Abidjan lagune, savane Nord) |
| Chemin entre niveaux | Aucun | Route/sentier sinueux reliant les noeuds |
| Noeud disponible | Cercle blanc + glow statique | Bounce continu + fleche attention + particules |
| Noeud 3 etoiles | Meme teinte gold, statique | Shimmer periodique sur les etoiles |
| Popup level info | SetActive instantane | DOTween Sequence: scale OutBack + fade + stagger |
| Celebration unlock | Scale basique + etoiles | Confetti + particles + haptic + audio |
| Zone transition | Rien | Cross-fade background + ambient audio shift |
| Parallax | Aucun | 2 couches (background 30%, props 70%) |

### 1.2 Animations manquantes (DOTween)

**Noeud courant (le plus important):**
```csharp
// Bounce continu: scale 1.0 -> 1.12 -> 1.0, 0.9s
_nodeIcon.transform.DOScale(1.12f, 0.45f)
    .SetEase(Ease.InOutSine)
    .SetLoops(-1, LoopType.Yoyo);
// Glow pulse: alpha 0.2 -> 0.8
glowImage.DOFade(0.8f, 0.6f)
    .SetEase(Ease.InOutSine)
    .SetLoops(-1, LoopType.Yoyo);
// Fleche bouncing au-dessus du noeud
arrowRT.DOAnchorPosY(+8f, 0.5f)
    .SetEase(Ease.InOutSine)
    .SetLoops(-1, LoopType.Yoyo);
```

**Tap feedback sur noeud:**
```csharp
_nodeIcon.transform.DOPunchScale(Vector3.one * 0.18f, 0.3f, 2, 0.5f);
_nodeIcon.DOColor(Color.white, 0.08f).SetLoops(2, LoopType.Yoyo);
HapticManager.Light();
```

**Popup LevelInfo entree:**
```csharp
Sequence showSeq = DOTween.Sequence();
showSeq.Append(_popupPanelRT.DOScale(1f, 0.28f).SetEase(Ease.OutBack, 1.4f));
showSeq.Join(_popupCanvasGroup.DOFade(1f, 0.2f));
showSeq.Join(_dishImageRT.DOAnchorPos(original, 0.35f).SetEase(Ease.OutBack).SetDelay(0.08f));
showSeq.Join(_mamieGroupRT.DOAnchorPos(original, 0.3f).SetEase(Ease.OutCubic).SetDelay(0.12f));
// Etoiles en stagger elastic
for (int i = 0; i < 3; i++)
    showSeq.Insert(0.22f + i * 0.07f, _starImages[i].transform.DOScale(1f, 0.3f).SetEase(Ease.OutElastic));
// Bouton Commencer en dernier
showSeq.Append(_playButtonRT.DOScale(1f, 0.3f).SetEase(Ease.OutBack, 2f));
```

**Celebration unlock complete:**
```csharp
Sequence seq = DOTween.Sequence();
seq.Append(_backdropCG.DOFade(0.7f, 0.2f));
seq.Append(_panelTransform.DOScale(1f, 0.35f).SetEase(Ease.OutBack, 2.2f));
seq.Insert(0.2f, _dishIconRT.DOScale(1f, 0.5f).SetEase(Ease.OutElastic));
seq.Insert(0.2f, _dishIconRT.DOLocalRotate(Vector3.zero, 0.35f).SetEase(Ease.OutBack));
for (int i = 0; i < stars.Length; i++)
    seq.Insert(0.5f + i * 0.12f, stars[i].transform.DOScale(1f, 0.35f).SetEase(Ease.OutElastic));
seq.InsertCallback(0.35f, () => confettiSystem?.Play());
seq.InsertCallback(0.2f, () => HapticManager.Medium());
```

### 1.3 Architecture Canvas (performance budget phones)
Passer de 1 Canvas a 3:
- **Canvas static** (sortOrder 15): Backgrounds zone, chemin/route, props decoratifs
- **Canvas dynamique** (sortOrder 16): Noeuds MapNodeUI (avec NestedCanvas)
- **Canvas overlay** (sortOrder 17): Header, popups, boutons

**Regle de budget tweens:** Seul le noeud courant a un tween en boucle. Les noeuds hors viewport sont pauses via `ScrollRect.onValueChanged`.

### 1.4 Systeme de chemin (path)
- Sprite statique par zone (pre-bake dans l'editeur)
- `PathProgressUI.cs` avec `Image.fillAmount` anime pour la progression
- Zero cout runtime (juste un sprite place derriere les noeuds)

### 1.5 Parallax 2 couches
```csharp
// MapParallaxController.cs - LateUpdate
float worldDelta = delta * contentHeight;
_backgroundLayer.anchoredPosition += new Vector2(0f, worldDelta * 0.3f);
_propLayer.anchoredPosition += new Vector2(0f, worldDelta * 0.7f);
```

---

## 2. GAMEPLAY -- BOUCLES DE RECOMPENSE

### 2.1 Diagnostique: une seule boucle
Actuellement: terminer niveau N -> debloquer N+1. C'est le schedule le plus faible possible (Fixed Ratio 1). Les jeux top-grossing superposent 3-4 schedules.

### 2.2 Systeme "Etoiles de Mamie" -- Portes de zone
Chaque zone requiert un total cumulatif d'etoiles pour passer:
| Zone | Niveaux | Etoiles requises | Max possible |
|---|---|---|---|
| 2 | 11-15 | 15 etoiles | 30 |
| 3 | 16-25 | 35 etoiles | 45 |
| 4 | 26-35 | 60 etoiles | 75 |
| 5 | 36-50 | 90 etoiles | 105 |

**Psychologie:** Endowed progress (la barre est deja partiellement remplie). Goal gradient (l'effort augmente en approchant du but). Loss aversion (les etoiles gagnees seraient "gachees" si on arrete).

### 2.3 Recompenses de completion de zone
- **Zone Clear (toutes etoiles):** 200 Cauris + badge "Chef's Hat" permanent sur la zone
- **Zone Silver (2+ etoiles partout):** Power-up aleatoire + musique de zone
- **Zone Gold (3 etoiles partout):** Costume Mamie exclusif + shimmer permanent + titre ("Maitresse d'Abidjan")

### 2.4 Indicateurs Boss/Defi Mamie sur la carte
Les niveaux avec `skipMamieChallenge == false` doivent etre visuellement distincts:
- Noeud agrandi avec portrait Mamie
- Icone de contrainte (horloge pour ViteVite, cadenas pour SansMaggi)
- Quand verrouille: silhouette avec "?" pour creer l'anticipation

### 2.5 Systeme de "Near Miss" (quasi-reussite)
Si un joueur a 2 etoiles et son fire avg etait 63/66 pour la 3e etoile, afficher une mini barre a 95%. Stocker `AverageFireValue` dans `LevelProgressData`.

### 2.6 Cinq nouveaux systemes visibles sur la carte

**Systeme 1: "Carnet de Recettes"** -- Badge collection 12/50 plats maitrises. Chaque 3-etoiles ajoute une page. Le joueur qui voit 47/50 ne peut pas s'arreter (Pokemon effect).

**Systeme 2: "Etoile de Zone"** (Zone Star Gate) -- Arche decorative entre zones avec compteur d'etoiles et barre de remplissage. Deblocage avec animation.

**Systeme 3: "Flamme Quotidienne"** (Play Streak) -- Icone flamme qui croit avec chaque jour consecutif de jeu. Streaks de 3/7/14/30 jours donnent des recompenses croissantes.

**Systeme 4: "Defi de Mamie"** (Boss Preview) -- Le prochain niveau Mamie Challenge est toujours mis en avant avec portrait + icone contrainte + banniere "DEFI!".

**Systeme 5: "Marche du Jour"** (Daily Highlighted Level) -- Chaque jour, un niveau complete reapparait avec x2 Cauris + 25% chance de power-up. Calcul deterministe: `DayOfYear % completedLevelCount`.

### 2.7 Hooks culturels ivoiriens

**"Maquis" social** -- Tous les 5 niveaux, un noeud non-gameplay montrant les plats maitrises (comme un vrai maquis/restaurant informel).

**"Tontine"** -- Les portes de zone sont framees comme une tontine (systeme d'epargne tournante). "Vous avez contribue 18/30 etoiles a la tontine d'Abidjan!"

**"Jour de Marche"** -- Rotation tous les 2-3 jours avec +50% ingredients. Miroir des vrais jours de marche ivoiriens.

### 2.8 Schedule de dopamine optimise
| Schedule | Actuel | A ajouter |
|---|---|---|
| Fixed Ratio | Niveau -> unlock (faible) | Zone complete -> reward |
| Fixed Interval | Login daily (modere) | Free chest visible sur carte |
| **Variable Ratio** | Aucun | 15% chance "Pluie de Cauris" apres victoire |
| **Variable Interval** | Aucun | "Surprise de Mamie" random 1-3 jours sur un noeud |

---

## 3. AUDIO & HAPTIC -- PAYSAGE SONORE

### 3.1 La carte est actuellement 100% SILENCIEUSE
Aucun son, aucun haptic, aucun ambient. C'est le probleme le plus facile a resoudre avec le plus grand impact sensoriel.

### 3.2 Musique de carte
- **Concept:** "Voyage en Cote d'Ivoire" -- Kora + Djembe + Balafon, 96 BPM
- **Caractere:** Melodique, en mouvement, distinctement ouest-africain
- **Loop:** 32 bars (~120s), crossfade 1.5s depuis la musique du menu
- **Instrument principal:** Kora (harpe-luth mandingue)

### 3.3 Ambiance par zone
| Zone | Son principal | Caractere |
|---|---|---|
| 1 - Abidjan | Ocean + klaxons taxi-brousse + oiseaux urbains | Dense, urbain, lagune |
| 2 - Interieur | Cigales + djembe distant + vent savane | Ouvert, spacieux |
| 3 - Centre-Ouest | Oiseaux foret + cascade + pluie distance | Dense, tropical, humide |
| 4 - Nord-Est | Vent sec + rapaces + balafon solitaire | Epars, aride |
| 5 - Avance | Fete de quartier + Coupe-Decale faint | Celebratoire, plein |

**Crossfade entre zones:** 0.8s quand le scroll traverse une frontiere de zone. 2 AudioSources A/B (meme pattern que AudioManager).

### 3.4 Palette SFX complete
| Interaction | Son | Instrument | Duree |
|---|---|---|---|
| Carte ouvre | `sfx_map_open.wav` | Kora flourish ascendant | 0.4s |
| Scroll debut | `sfx_map_scroll_start.wav` | Kora upstroke | 0.2s |
| Scroll stop | `sfx_map_scroll_stop.wav` | Kora string damp | 0.1s |
| Tap noeud | `sfx_map_node_tap.wav` | Balafon frappe unique | 0.3s |
| Popup show | `sfx_map_popup_show.wav` | Kora 2 notes (grave-aigu) | 0.3s |
| Popup close | `sfx_map_popup_close.wav` | Kora note descendante | 0.2s |
| Commencer | `sfx_map_commencer.wav` | Djembe slap + balafon run | 0.4s |
| Node unlock | `sfx_map_node_unlock.wav` | Djembe 4 temps | 0.8s |
| Unlock shimmer | `sfx_map_unlock_shimmer.wav` | Kora tremolo | 0.6s |
| Star ping | `sfx_map_star_ping.wav` | Kora harmonique (pitch x1.0/1.15/1.30) | 0.15s |
| Zone transition | `sfx_map_zone_transition.wav` | Djun-djun (tambour basse) | 0.5s |

**Format:** WAV PCM 22050 Hz mono 16-bit pour SFX. OGG Vorbis Q4 44100 Hz stereo pour musique. OGG Q3 22050 Hz pour ambiances.
**Budget memoire total carte:** < 2 MB

### 3.5 Haptic patterns
| Moment | Type | Duree |
|---|---|---|
| Tap noeud | Light | 10ms |
| Popup show | Light | 10ms |
| Commencer | Medium | 30ms |
| Level unlock | Heavy + Light + Light | 80ms + 10ms + 10ms |
| Star ping (chaque) | Light | 10ms |
| Zone transition | Custom | 40ms |

### 3.6 Nouveau fichier: MapAudioController.cs
- Souscrit a: `MapScreenEvent`, `MapLevelSelectedEvent`, `LevelUnlockedEvent`, `MapZoneChangedEvent`
- Gere 2 AudioSources ambient (A/B crossfade)
- Joue tous les SFX carte via `AudioManager.Instance.PlaySFX()`
- Controle le context "Map" dans MusicController

---

## 4. ARCHITECTURE -- PERFORMANCE

### 4.1 Indexation des configs (Quick Win -- P1)
`LevelManager.GetLevelConfig()` fait une recherche lineaire O(50) appelee 50 fois = O(2500). Fix:
```csharp
private Dictionary<int, SO_LevelConfig> _levelConfigIndex;
// Build in OnSingletonInitialized, O(1) lookup
```
+ API batch:
```csharp
public void GetBatchProgress(int startLevel, int endLevel,
    out int[] stars, out int[] scores, out bool[] unlocked)
```

### 4.2 Virtualisation du scroll (P1)
- **Pool de 15-20 MapNodeUI** (taille max d'une zone)
- Seule la zone active + 1 buffer de chaque cote est instanciee
- Quand le scroll traverse une frontiere de zone: release ancienne zone, acquire nouvelle
- **Economie: ~300 composants UI en moins** a tout moment

### 4.3 Ajout de GameState.Map (P2)
```csharp
Map = 5, // Transitions valides: MainMenu->Map, Map->Loading, Map->MainMenu, Results->Map
```
Permet analytics, transitions propres, et decouplage de MainMenu.

### 4.4 SaveSystem.cs (P2)
- Persistence fichier: `Application.persistentDataPath + "/save_v{version}.json"`
- Schema versioning + migration chain
- Backup automatique (.bak)
- Interface ISaveable (deja existante dans Interfaces.cs)
- Writes debounces (max 1 fois/5s)
- Checksum CRC32 anti-corruption
- Migration depuis PlayerPrefs au premier lancement

### 4.5 Chargement progressif (P2)
```csharp
IEnumerator RefreshNodesProgressively(int focusZone)
{
    RefreshZone(focusZone);      // Frame 1: zone courante
    yield return null;
    RefreshZone(focusZone - 1);  // Frame 2: zones adjacentes
    RefreshZone(focusZone + 1);
    yield return null;
    // Frame 3+: zones restantes
}
```

### 4.6 Nouveaux GameEvents necessaires
- `MapScreenOpenedEvent` -- analytics + lazy loading
- `MapScrollPositionChangedEvent` -- virtualisation scroll
- `MapZoneChangedEvent` -- audio ambient crossfade + UI zone transition
- `ProgressSyncCompletedEvent` -- preparation sync serveur
- `LevelProgressBatchUpdatedEvent` -- refresh batch apres sync

### 4.7 RaycastTarget audit
Desactiver `raycastTarget` sur tous les elements non-interactifs (backgrounds, etoiles, textes, chemins, decorations). Ajouter un pass automatique dans `MapPrefabWiringEditor.BuildMapUI()`.

---

## 5. PLAN D'IMPLEMENTATION PRIORISE

### Phase 1 -- Quick Wins (2 jours, impact massif)
| # | Tache | Fichier | Effort | Impact |
|---|---|---|---|---|
| 1a | Migrer `Text` -> `TextMeshProUGUI` partout | MapNodeUI, CoteIvoireMapUI, LevelUnlockedPopupUI | 2h | Prerequis pour tout le reste |
| 1b | Popup Show/Hide anime (DOTween) | LevelInfoPopupUI | 3h | Le jeu parait 10x plus poli |
| 1c | Bounce noeud courant + fleche attention | MapNodeUI | 2h | Element le plus visible |
| 1d | Dictionary indexing LevelManager | LevelManager | 1h | Elimine O(n^2) |

### Phase 2 -- High Impact (2 jours)
| # | Tache | Fichier | Effort | Impact |
|---|---|---|---|---|
| 2a | Map enter/exit animations | CoteIvoireMapUI | 2h | Transition pro |
| 2b | Node tap feedback (PunchScale + Color) | MapNodeUI | 30min | Gratification immediate |
| 2c | Zone name TMPro + slide animation | CoteIvoireMapUI | 1h | Storytelling |
| 2d | Node unlock animation complete | MapNodeUI | 3h | Moment emotionnel |
| 2e | HapticManager.cs creation | Nouveau fichier | 2h | Tous les haptics |

### Phase 3 -- Structural (1 semaine)
| # | Tache | Fichier | Effort | Impact |
|---|---|---|---|---|
| 3a | Architecture 3 Canvas + viewport culling | MapPrefabWiringEditor, CoteIvoireMapUI | 4h | Performance critique |
| 3b | Sprite chemin/route par zone | MapPrefabWiringEditor + PathProgressUI.cs | 4h | Storytelling majeur |
| 3c | LevelUnlockedPopupUI overhaul complet | LevelUnlockedPopupUI | 4h | Celebration memorable |
| 3d | RaycastTarget audit automatise | MapPrefabWiringEditor | 1h | Performance |
| 3e | MapAudioController.cs + SFX carte | Nouveau fichier | 4h | Carte vivante |
| 3f | GameState.Map + transitions | GameState, GameManager | 1.5h | Architecture propre |

### Phase 4 -- Storytelling Layer (2 semaines)
| # | Tache | Fichier | Effort | Impact |
|---|---|---|---|---|
| 4a | Zone background art + cross-fade | CoteIvoireMapUI | 6h (+art) | Identite visuelle |
| 4b | Parallax 2 couches | MapParallaxController.cs | 2h | Profondeur |
| 4c | Zone ambiance audio (5 zones) | MapAudioController | 4h (+audio) | Immersion |
| 4d | Props decoratifs par zone | MapPrefabWiringEditor | 3h | World-building |
| 4e | Portes de zone (Star Gates) | MapZoneData, CoteIvoireMapUI | 6h | Meta-progression |

### Phase 5 -- Engagement & Polish (2 semaines)
| # | Tache | Fichier | Effort | Impact |
|---|---|---|---|---|
| 5a | Carnet de Recettes | RecipeBookUI.cs | 4h | Collection drive |
| 5b | Flamme Quotidienne (streak) | PlayStreakManager.cs | 3h | Retention |
| 5c | Marche du Jour (daily level) | DailyMarketManager.cs | 3h | Replay |
| 5d | Boss level preview sur carte | MapNodeUI | 3h | Anticipation |
| 5e | Near-miss display | MapNodeUI + LevelProgressData | 3h | Re-engagement |
| 5f | SaveSystem.cs | Nouveau fichier | 4h | Future-proofing |
| 5g | 3-star shimmer loop | MapNodeUI | 1h | Polish |

---

## 6. NOUVEAUX FICHIERS REQUIS

| Fichier | Responsable |
|---|---|
| `Scripts/Utils/HapticManager.cs` | UI agent |
| `Scripts/UI/MapParallaxController.cs` | UI agent |
| `Scripts/UI/PathProgressUI.cs` | UI agent |
| `Scripts/Audio/MapAudioController.cs` | Audio agent |
| `Scripts/Core/SaveSystem.cs` | Architect agent |
| `Scripts/Economy/PlayStreakManager.cs` | Gameplay agent |
| `Scripts/Economy/DailyMarketManager.cs` | Gameplay agent |
| `Scripts/UI/RecipeBookUI.cs` | UI agent |
| `Scripts/UI/MapFriendGhostUI.cs` | UI agent (later) |

---

## 7. ASSETS AUDIO REQUIS (18 fichiers)

12 SFX clips (WAV 22050Hz mono) + 1 musique carte (OGG) + 5 ambiances zone (OGG)
Budget memoire total: < 2 MB
Voir section 3.4 pour la liste complete.

---

## CONCLUSION

La carte actuelle est fonctionnelle mais emotionnellement morte. Les 5 chantiers prioritaires pour un impact maximum:

1. **Animations DOTween** sur popups + noeuds (2 jours -> le jeu parait 10x plus poli)
2. **Audio + Haptic** (carte vivante vs. silencieuse)
3. **Chemin visuel** entre noeuds (ScrollRect -> vraie carte)
4. **Portes de zone** (meta-progression -> replay motivation)
5. **Background art par zone** (identite Cote d'Ivoire -> storytelling)

Chaque phase est independante et livrable incrementalement. La Phase 1 peut demarrer immediatement sans aucune dependance.
