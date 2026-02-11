# 🍲 MAMIE CUISINE — Document de Game Design

## Jeu mobile de cuisine ivoirienne — Match-3 addictif

**Version 2.0** — Mise à jour : grilles optimisées, identité visuelle Wax Moderne, intégration Mamie, spécifications UI/UX complètes.

---

## 1. CONCEPT GÉNÉRAL

**Mamie Cuisine** est un jeu mobile de puzzle match-3 centré sur la cuisine ivoirienne. Le joueur voyage à travers la Côte d'Ivoire, découvre les plats emblématiques de chaque ville, fait son marché pour collecter les ingrédients, puis cuisine les plats en alignant les bons ingrédients sur une grille.

**Deux phases de gameplay distinctes par niveau :**

1. **Le Marché** — Match-3 classique sous pression de budget. Collecter un maximum d'ingrédients.
2. **La Cuisine** — Match-3 de recette. Aligner 3 ingrédients différents de la recette pour produire des plats.

Le tout est ponctué d'un **Défi Mamie** (boss level) qui teste la maîtrise du joueur avec des contraintes spéciales.

**Public cible :** Joueurs casual (15-45 ans), diaspora ivoirienne, amateurs de culture africaine. Optimisé pour les **téléphones d'entrée et milieu de gamme** populaires en Afrique de l'Ouest (Tecno, Infinix, Itel, Redmi).

**Plateformes :** iOS et Android.

---

## 2. STRUCTURE D'UN NIVEAU

Chaque niveau est associé à **un plat** et à **une ville** de Côte d'Ivoire.

```
NIVEAU [X] : [NOM DU PLAT] — [VILLE]
│
├── STAGE 1 : 🛒 Marché
│   Match-3 classique, collecte d'ingrédients sous pression budget
│   Grille 7 colonnes × 8 lignes (56 cases)
│
├── STAGE 2 : 🍳 Cuisine
│   Match de recette (3 ingrédients différents alignés = 1 plat)
│   Grille 6 colonnes × 7 lignes (42 cases)
│
├── STAGE 3 : 👵 Défi Mamie (Boss)
│   Cuisine avec contrainte spéciale
│   Grille 6 colonnes × 7 lignes (42 cases), prégénérée
│
└── 🏆 Score final → Recette débloquée → Niveau suivant
```

Le joueur doit terminer chaque stage pour débloquer le suivant. En cas d'échec, il recommence uniquement le stage raté, pas tout le niveau.

---

## 3. LA MONNAIE : LES CAURIS

### 3.1 Présentation

La monnaie du jeu s'appelle les **Cauris**, en référence aux coquillages utilisés comme monnaie traditionnelle en Afrique de l'Ouest. Les cauris forment un portefeuille **global et persistant** qui ne se réinitialise jamais entre les niveaux.

### 3.2 Sources de revenus

| Source | Montant |
|---|---|
| Début du jeu (cadeau de bienvenue) | 500 cauris |
| Compléter un stage (selon étoiles) | 20 à 50 cauris |
| Compléter un niveau entier (3 stages) | 100 cauris bonus |
| Battre le Défi Mamie | 150 cauris bonus |
| Rejouer un ancien niveau avec 3 étoiles | 30 cauris |
| Récompense quotidienne (connexion) | 25 à 75 cauris (augmente chaque jour consécutif) |
| Publicité récompensée (optionnelle) | 50 cauris |
| Achat in-app | Packs de cauris |

### 3.3 Dépenses

Les cauris servent **exclusivement au marché et aux power-ups**. Chaque stage marché a un **budget fixe** prélevé sur la réserve globale du joueur.

Exemples de budgets marché par zone de progression :

| Zone | Budget marché |
|---|---|
| Niveaux 1-10 (Abidjan) | 150 cauris |
| Niveaux 11-20 (Bouaké, Yamoussoukro) | 200 cauris |
| Niveaux 21-30 (Man, Korhogo) | 250 cauris |
| Niveaux 30+ (niveaux avancés) | 300 cauris |

**Mécanique clé :** Si le joueur rate un stage cuisine et veut recommencer le marché pour avoir de meilleurs ingrédients, il doit **repayer le budget marché**. Cela crée une tension permanente : se débrouiller avec ses ingrédients moyens ou dépenser pour retenter un meilleur marché.

### 3.4 Filet de sécurité

Si le joueur tombe sous **100 cauris**, le jeu offre un **"Crédit Mamie"** : 200 cauris gratuits, disponible une fois par jour. Cela garantit que personne n'est jamais bloqué.

---

## 4. STAGE 1 — LE MARCHÉ

### 4.1 Principe

Le marché est un match-3 classique et rapide. Le joueur aligne 3 ou plus du même ingrédient pour le collecter dans son panier. Le budget en cauris s'écoule en temps réel, créant une pression constante.

### 4.2 Paramètres de la grille

| Paramètre | Valeur |
|---|---|
| Taille de la grille | **7 colonnes × 8 lignes (56 cases)** |
| Format | Rectangle vertical (optimisé mode portrait) |
| Taille minimum des tuiles | **46pt de large** (téléphone budget 320pt) à **50pt** (milieu de gamme 370pt) |
| Types de tuiles | 3 ingrédients de la recette du plat |
| Fillers | Aucun — tout est ingrédient utile |
| Cap de collecte total | **24 ingrédients maximum** |
| Cap par ingrédient | **8 unités maximum par type** |

**Pourquoi 7×8 :** L'analyse des benchmarks (Royal Match, Candy Crush) et des tailles d'écrans cibles (Tecno Spark, Infinix Hot, Itel) montre qu'une grille de 8×8 produit des tuiles de 40pt — en dessous du minimum Apple (44pt) et inconfortable sur téléphones budget. La grille 7×8 garantit des tuiles de 46-50pt, lisibles partout, tout en offrant 56 cases pour un rythme frénétique. Les 7 colonnes exploitent la largeur, les 8 lignes exploitent la hauteur en mode portrait.

### 4.3 Les ingrédients sur la grille

La grille du marché ne contient que les **3 ingrédients nécessaires à la recette** du niveau en cours. Il n'y a aucun filler. Chaque ingrédient a une **couleur, forme et icône** clairement distinctes.

**Exemple — Niveau Garba :**

| Ingrédient | Couleur | Icône |
|---|---|---|
| Attiéké | Jaune | Boule d'attiéké |
| Poisson (thon) | Bleu-gris | Poisson entier |
| Huile | Orange | Bouteille d'huile |

Trois types de tuiles seulement sur la grille = beaucoup de matchs possibles = rythme rapide et satisfaisant. C'est volontairement simple et frénétique.

### 4.4 Collecte et panier

Chaque match remplit le panier :

| Action | Ingrédients collectés |
|---|---|
| Match de 3 | +1 de cet ingrédient |
| Match de 4 | +2 de cet ingrédient + crée une tuile spéciale Élan |
| Match de 5 | +3 de cet ingrédient + crée une tuile spéciale Tornade |
| Match en L | +2 de cet ingrédient + crée une tuile spéciale Explosion |

Le panier s'affiche en temps réel à droite de la grille :

```
🧺 MON PANIER
  🟡 Attiéké    ██████░░  6/8
  🐟 Poisson    ████░░░░  4/8
  🔵 Huile      ████████  8/8 ✅ PLEIN
```

**Quand un ingrédient atteint 8/8**, ses tuiles sur la grille deviennent **grises et non-matchables**. Le joueur est forcé de collecter les autres ingrédients. Cette mécanique empêche le déséquilibre et pousse le joueur à scanner toute la grille.

### 4.5 Le budget et la pression

Le budget du stage (ex: 200 cauris) s'affiche en haut de l'écran sous forme d'un **porte-monnaie visuel**. Les pièces tombent une par une au rythme de **1 cauri par seconde**.

Le joueur doit collecter le maximum d'ingrédients avant que le budget ne tombe à zéro. Il n'y a pas de nombre de moves limité — seulement le temps (mesuré en cauris).

### 4.6 Fin du marché

Le budget atteint 0 → la marchande lance un dialogue :

> *"C'est fini oh ! Avance avec ce que tu as !"*

Transition vers un écran récapitulatif du panier. Le jeu affiche un avertissement si un ingrédient est trop faible :

> *"⚠️ Peu de poisson… la cuisine va être compliquée !"*

Le joueur passe alors au stage cuisine.

---

## 5. STAGE 2 — LA CUISINE

### 5.1 Principe

La cuisine est le cœur du jeu. Le joueur doit **aligner 3 ingrédients différents de la recette** côte à côte pour produire un plat. Ce n'est plus du match-3 classique (aligner 3 identiques) mais du **match de recette** (aligner 3 différents qui forment la recette).

C'est la mécanique signature du jeu qui le distingue de Candy Crush.

### 5.2 Paramètres de la grille

| Paramètre | Valeur |
|---|---|
| Taille de la grille | **6 colonnes × 7 lignes (42 cases)** |
| Format | Rectangle vertical, tuiles ~15% plus grosses que le marché |
| Taille minimum des tuiles | **53pt de large** (téléphone budget) à **58pt** (milieu de gamme) |
| Tuiles ingrédients | Les ingrédients collectés au marché (max 24) |
| Tuiles fillers | Complètent les cases restantes (18 à 30 selon la collecte) |
| Objectif | Produire X plats (varie selon le niveau) |
| Pression | Jauge de feu |

**Pourquoi 6×7 :** La cuisine étant plus stratégique (match de recette = repérage de 3 ingrédients différents), les tuiles doivent être plus grosses et lisibles. Les 6 colonnes donnent des tuiles de 53-58pt — proches de Royal Match et très confortables. La réduction de la grille (42 vs 56 cases) crée aussi une rupture de rythme bienvenue : le joueur passe d'une grille dense et frénétique (marché) à une grille aérée et stratégique (cuisine).

### 5.3 Répartition de la grille

La grille est générée à partir du panier du marché. Les ingrédients collectés sont répartis aléatoirement sur la grille, et les cases restantes sont remplies de fillers.

**Exemple — Niveau Garba :**
- Panier : 7 attiéké + 8 poisson + 6 huile = 21 ingrédients
- Grille : 21 ingrédients + 21 fillers = 42 cases

Plus le joueur a bien joué au marché, plus sa grille contient d'ingrédients et moins de fillers. Un bon marché = une cuisine plus facile.

**Proportions typiques sur grille 6×7 :**

| Qualité du marché | Ingrédients | Fillers | Ratio |
|---|---|---|---|
| Excellent (24/24) | 24 | 18 | 57% ingrédients — facile |
| Bon (18-23) | ~20 | ~22 | 48% — standard |
| Moyen (12-17) | ~15 | ~27 | 36% — difficile |
| Faible (<12) | <12 | >30 | <29% — très difficile |

### 5.4 Les tuiles ingrédients

En cuisine, les ingrédients apparaissent sous leur forme **préparée** (visuellement différents du marché pour marquer la transition) :

**Exemple — Niveau Garba :**

| Ingrédient | Au marché (brut) | En cuisine (préparé) |
|---|---|---|
| Attiéké | Boule d'attiéké entière | Attiéké égrainé dans un bol |
| Poisson | Poisson entier | Poisson coupé en morceaux |
| Huile | Bouteille d'huile | Huile versée dans une poêle |

Les couleurs dominantes restent les mêmes pour que le joueur s'y retrouve, mais l'aspect visuel change pour renforcer la sensation de progression (on est passé du marché à la cuisine).

### 5.5 Les fillers

Les fillers sont des **éléments de cuisine** qui ne font pas partie de la recette mais ont des effets utiles. Ils se matchent en mode classique : **3 fillers identiques alignés = effet activé**.

| Filler | Icône | Effet quand 3 sont alignés |
|---|---|---|
| 🟫 **Charbon** | Morceau de charbon | Recharge la jauge de feu (+15%) |
| 🟨 **Cube Maggi** | Cube d'assaisonnement | Bonus de points : le prochain plat complété vaut ×2 |
| 🌶️ **Piment** | Piment rouge | Multiplicateur de score ×2 actif pendant 8 secondes |
| 💧 **Eau** | Goutte d'eau | Détruit toutes les tuiles **fillers** dans un rayon de 2 cases autour du match (les ingrédients sont épargnés et restent en place) |
| 🥄 **Ustensile** | Cuillère en bois | Neutre — donne des points basiques, sert principalement à remplir la grille |

**Point important :** Les fillers offrent un dilemme stratégique constant. Matcher des fillers maintient le feu et peut activer des bonus puissants, mais ne produit pas de plat. Le joueur doit équilibrer en permanence entre avancer la recette et gérer ses bonus/feu.

### 5.6 Comment faire un plat — La mécanique de recette

**Règle fondamentale :** Aligner les **3 ingrédients de la recette**, tous différents, côte à côte sur une même ligne (horizontale ou verticale) = **1 plat produit**.

**L'ordre n'a pas d'importance.** Attiéké-Poisson-Huile = Poisson-Huile-Attiéké = Huile-Attiéké-Poisson. Toute permutation est valide tant que les 3 sont adjacents en ligne droite.

**Exemple visuel sur la grille (6×7) :**

```
🟡 🔵 🐟 🟫 🟡 🌶️
🐟 🟨 🟡 🔵 🟫 🐟
🔵 🐟 🟡 🟨 🔵 🟡
🟫 🟡 🐟 🔵 💧 🟡
🌶️ 🔵 🟡 🐟 🟡 🟫
🟡 🐟 🟫 🟡 🔵 🐟
🔵 🟡 🐟 🟨 🟡 🔵

🟡 = Attiéké   🐟 = Poisson   🔵 = Huile
🟫 = Charbon   🟨 = Maggi   🌶️ = Piment   💧 = Eau
```

Le joueur repère en ligne 1 : 🔵 🐟 puis un 🟫 qui bloque. S'il swap le 🟫 avec le 🟡 juste au-dessous, il crée 🟡 🔵 🐟 = **Attiéké + Huile + Poisson = 1 GARBA !** 🎉

Les 3 tuiles disparaissent, les tuiles du dessus tombent, potentielle cascade.

### 5.7 Les deux types de match coexistent

C'est la richesse de la grille cuisine :

| Type de match | Comment | Résultat |
|---|---|---|
| **Match recette** | 3 ingrédients différents de la recette alignés | Produit 1 plat |
| **Match filler** | 3 fillers identiques alignés | Active l'effet du filler |

Le joueur scanne la grille en cherchant ces deux types d'opportunités. Les ingrédients ne se matchent jamais entre eux en mode classique (3 attiéké alignés ne font rien). Seul le combo recette fonctionne pour les ingrédients.

### 5.8 Cascades et nouvelles tuiles

Quand des tuiles disparaissent (ingrédients consommés par un match recette, ou fillers détruits par un match filler ou un effet spécial), les tuiles au-dessus tombent par gravité (classique). Les cases vides en haut de la grille sont remplies par de nouvelles tuiles tirées du **pool de réserve** :

- Le pool contient les **ingrédients restants** du panier (non encore apparus sur la grille) + des **fillers aléatoires**
- Plus le joueur avance dans le stage, plus les ingrédients se raréfient dans le pool
- En fin de partie, les nouvelles tuiles sont majoritairement des fillers → la grille devient naturellement plus difficile

Les cascades peuvent provoquer des matchs automatiques (recette ou filler). Une cascade qui produit un plat automatiquement est un moment très satisfaisant.

### 5.9 Guidage visuel

Pour aider le joueur à repérer les coups recette :

- Quand **2 ingrédients différents de la recette** sont déjà adjacents, une **légère lueur dorée** apparaît entre eux. Le joueur comprend intuitivement qu'il faut compléter la séquence avec le 3ème ingrédient.
- Si aucun coup recette n'est possible, le jeu met subtilement en surbrillance un coup filler possible (comme Candy Crush le fait après quelques secondes d'inactivité).
- Un affichage permanent de la recette en cours se trouve au-dessus de la grille :

```
🍲 GARBA    3/5 plats
[🟡 Attiéké] + [🐟 Poisson] + [🔵 Huile]
```

### 5.10 La jauge de feu

La jauge de feu est affichée verticalement à gauche de la grille. Elle représente le feu sous la marmite et fonctionne comme un **timer déguisé en mécanique de cuisine**.

**Les zones de la jauge :**

```
CHAUD 🔥🔥🔥🔥🔥  ← Plats valent ×3 points
BON   🔥🔥🔥🔥    ← Plats valent ×2 points
OK    🔥🔥🔥      ← Plats valent ×1 (normal)
TIÈDE 🔥🔥        ← Plats valent ×0.5 points
FROID 🔥          ← Danger ! 5 secondes pour matcher
ÉTEINT 💀         ← Partie terminée
```

**Comportement de la jauge :**

| Action | Effet sur le feu |
|---|---|
| Match recette (plat produit) | Gros boost (+20% de la jauge) |
| Match filler (quelconque) | Petit boost (+5%) |
| Match charbon spécifiquement | Boost moyen (+15%) |
| Cascade (chaque étape) | Maintient le feu, empêche la baisse |
| Cascade ×3 ou plus | Boost significatif (+10%) |
| Inactivité (2 secondes sans match) | Le feu commence à baisser |
| Inactivité prolongée | Baisse accélérée |

**Vitesse de baisse progressive :** Les 30 premières secondes du stage, le feu baisse lentement (période d'adaptation). Puis la vitesse de baisse augmente graduellement. En fin de stage, il faut matcher régulièrement pour maintenir le feu.

**Pourquoi ça marche :** Le joueur n'a pas besoin de comprendre les chiffres. Il ressent instinctivement que s'il arrête de jouer, ça refroidit. La jauge crée une urgence constante mais jamais brutale. Matcher des fillers maintient le feu même si ça ne produit pas de plat — c'est le dilemme central du gameplay.

### 5.11 Conditions de fin du stage cuisine

| Issue | Condition | Résultat |
|---|---|---|
| ✅ **Victoire** | L'objectif de plats est atteint (ex: 5 garbas) | Étoiles attribuées, passage au stage suivant |
| ❌ **Échec — Feu éteint** | La jauge atteint 0 avant l'objectif | Le joueur recommence le stage |
| ❌ **Échec — Plus de coups** | Aucun match (recette ou filler) n'est possible sur la grille | Le joueur recommence le stage |

### 5.12 Système d'étoiles (stage cuisine)

| Étoiles | Condition |
|---|---|
| ⭐ | Objectif de plats atteint |
| ⭐⭐ | Objectif atteint + jauge de feu moyenne en zone "bon" ou mieux pendant le stage |
| ⭐⭐⭐ | Objectif atteint + jauge de feu moyenne en zone "chaud" + au moins 2 cascades de 3+ étapes |

---

## 6. STAGE 3 — DÉFI MAMIE (BOSS)

### 6.1 Concept

Chaque ville de la carte a sa **Mamie** — un personnage récurrent, exigeant mais bienveillant. Le Défi Mamie est un stage bonus qui reprend la mécanique cuisine (match de recette à 3 ingrédients) mais ajoute une **contrainte spéciale** unique.

### 6.2 Déroulement

Mamie apparaît avec un dialogue d'introduction :

> *"Ah petit(e), tu crois tu sais cuisiner là ? Montre-moi voir…"*

Elle annonce la contrainte. Le joueur joue la cuisine avec cette contrainte active. La grille est **prégénérée par le jeu** (pas liée au marché) pour garantir que le défi est équilibré et faisable. La grille utilise le même format **6×7 (42 cases)** que la cuisine normale.

### 6.3 Types de défis (rotation par niveau)

| Défi | Nom | Description |
|---|---|---|
| 🚫 | **"Sans Maggi !"** | Les cubes Maggi deviennent des **obstacles** : ils bloquent des cases et ne peuvent pas être matchés. Il faut les détruire en activant une Explosion ou une Tornade à côté d'eux. |
| ⏩ | **"Vite vite !"** | La jauge de feu baisse **2× plus vite** que d'habitude. |
| 🥡 | **"Avec les restes"** | Grille prégénérée avec **très peu d'ingrédients** et beaucoup de fillers. Chaque ingrédient est précieux. |
| 🍽️ | **"Plat VIP"** | La recette demande **4 ingrédients** au lieu de 3. Il faut aligner 4 tuiles différentes. Beaucoup plus difficile. |
| 🔢 | **"Commande spéciale"** | Mamie demande un nombre précis de plats en un **nombre limité de moves** (ex: 3 plats en 15 moves). Pas de jauge de feu, seuls les moves comptent. |
| 🎯 | **"Goût parfait"** | La jauge de feu doit rester **en zone verte pendant 80% du stage**. Tout passage en zone orange ou en dessous fait baisser un compteur de qualité. |

### 6.4 Récompenses

| Résultat | Récompense |
|---|---|
| Échec | Rien, mais le joueur peut réessayer gratuitement (pas de coût en cauris). Mamie est dure mais juste. |
| Victoire (1-2 étoiles) | 150 cauris + 1 **Étoile Mamie** (monnaie rare) |
| Victoire parfaite (3 étoiles) | 150 cauris + 1 Étoile Mamie + 1 **Ingrédient Légendaire** (aléatoire parmi les 3) |

### 6.5 Les Étoiles Mamie

Monnaie rare accumulée au fil des victoires boss. Elles servent à débloquer des **cosmétiques** dans la boutique :

- Tabliers pour le personnage
- Décorations de cuisine (arrière-plan du stage cuisine)
- Avatars et cadres de profil
- Musiques alternatives

---

## 7. POWER-UPS ET COMBOS

### 7.1 Tuiles spéciales créées par les combos

Ces tuiles spéciales sont créées sur la grille quand le joueur réalise un combo au-dessus du match de 3. Elles sont valables **au marché et en cuisine**.

| Combo | Comment le déclencher | Tuile spéciale créée |
|---|---|---|
| **Match de 4** | 4 tuiles alignées (même type) | 💫 **Élan** |
| **Match de 5** | 5 tuiles alignées (même type) | 🌪️ **Tornade** |
| **Match en L** | Forme de L (3+3 tuiles du même type) | 💥 **Explosion** |

**Détail des tuiles spéciales :**

| Tuile | Visuel | Effet quand elle est impliquée dans un match |
|---|---|---|
| 💫 **Élan** | Tuile avec des flèches directionnelles | Détruit toute une ligne (horizontale ou verticale selon le sens du match d'origine). **Au marché** : toutes les tuiles sont détruites et collectées. **En cuisine** : seuls les fillers de la ligne sont détruits, les ingrédients restent en place. |
| 🌪️ **Tornade** | Tuile arc-en-ciel tourbillonnante | Le joueur tape dessus et choisit un **type de tuile**. **Au marché** : toutes les tuiles du type choisi disparaissent et sont collectées. **En cuisine** : seuls les types de fillers peuvent être ciblés (pas les ingrédients). Toutes les tuiles du filler choisi disparaissent. |
| 💥 **Explosion** | Tuile qui pulse avec une onde de choc | Détruit les tuiles dans un **carré 3×3** autour d'elle. **Au marché** : tout est détruit et collecté. **En cuisine** : seuls les fillers du carré sont détruits, les ingrédients restent en place. |

### 7.2 Impact des destructions — Règle critique

Les effets de destruction fonctionnent **différemment au marché et en cuisine**. Les ingrédients collectés au marché sont durement gagnés — le jeu les protège en cuisine.

**Au marché — Destruction totale, collecte totale :**

Les effets spéciaux (Élan, Explosion, Tornade) détruisent **toutes les tuiles** sur leur passage. Tous les ingrédients détruits sont **collectés** normalement dans le panier. Une Élan qui détruit une ligne de 7 tuiles collecte tous les ingrédients de cette ligne. Les tuiles spéciales sont donc extrêmement puissantes au marché.

**En cuisine — Les ingrédients sont protégés :**

Les effets spéciaux (Élan, Explosion, Tornade, Eau) ne détruisent que les **fillers**. Les tuiles ingrédients dans la zone d'effet sont **épargnées** et restent en place sur la grille. Elles ne bougent pas, ne sont pas consommées, ne sont pas perdues.

Conséquences stratégiques en cuisine :
- Les tuiles spéciales servent à **nettoyer les fillers** qui encombrent la grille, libérant de l'espace pour que les ingrédients se rapprochent et tombent ensemble par gravité
- Une Explosion au milieu d'un amas de fillers peut dégager la zone et permettre aux ingrédients de se regrouper → opportunité de match recette
- Une Tornade ciblant un type de filler (ex: "tous les ustensiles") nettoie massivement la grille sans toucher un seul ingrédient
- Le joueur peut utiliser les tuiles spéciales **sans crainte** de perdre ses précieux ingrédients → moment de soulagement et de plaisir
- Après une destruction, les tuiles tombent par gravité. Comme seuls les fillers disparaissent, les ingrédients glissent et se rapprochent naturellement → les destructions **augmentent** les chances de former un match recette dans la cascade qui suit

Ce système récompense doublement le joueur : il nettoie la grille ET il augmente la densité d'ingrédients dans la zone, rendant les matchs recette plus probables.

### 7.3 Combos de tuiles spéciales entre elles

Si deux tuiles spéciales sont adjacentes et qu'on les swappe ensemble, un **méga-effet** se déclenche :

| Combinaison | Méga-effet |
|---|---|
| 💫 Élan + 💫 Élan | Détruit une ligne ET une colonne (croix complète). En cuisine : fillers uniquement. |
| 💫 Élan + 💥 Explosion | Détruit 3 lignes et 3 colonnes (croix épaisse). En cuisine : fillers uniquement. |
| 💥 Explosion + 💥 Explosion | Détruit un carré 5×5. En cuisine : fillers uniquement. |
| 💫 ou 💥 + 🌪️ Tornade | Transforme tous les fillers du type choisi en Élan ou Explosion, qui s'activent ensuite en chaîne. |
| 🌪️ Tornade + 🌪️ Tornade | Détruit **tous les fillers** de la grille. Effet dévastateur et rare. Les ingrédients restent et retombent par gravité, créant potentiellement des matchs recette en cascade. |

Ces méga-combos sont rares, spectaculaires, et créent les moments mémorables que les joueurs partagent. L'animation et le son doivent être exceptionnels sur ces combos.

### 7.4 Effets des combos au marché

| Action | Ingrédients collectés | Tuile spéciale créée |
|---|---|---|
| Match de 3 | +1 | Aucune |
| Match de 4 | +2 | 💫 Élan |
| Match de 5 | +3 | 🌪️ Tornade |
| Match en L | +2 | 💥 Explosion |
| Activation Élan (ligne détruite) | +1 par ingrédient sur la ligne | — |
| Activation Tornade (type choisi) | +1 par tuile du type détruit | — |
| Activation Explosion (3×3) | +1 par ingrédient dans la zone | — |

### 7.5 Effet des cascades

| Cascade | Effet au marché | Effet en cuisine |
|---|---|---|
| Cascade ×2 (2 matchs automatiques) | +2 secondes de budget | Boost feu léger |
| Cascade ×3 | +4 secondes + animation spéciale | Boost feu moyen + bonus ×2 points |
| Cascade ×5+ | +8 secondes + cri "DJAKOUADJO!" | Feu en zone max + bonus ×5 + animation de folie |

### 7.6 Power-ups achetables

Le joueur peut équiper **1 power-up maximum** avant chaque stage. Ils s'achètent avec des cauris.

| Power-up | Utilisable | Coût | Effet |
|---|---|---|---|
| 🛒 **Pousse-pousse** | Marché uniquement | 30 cauris | Le budget démarre avec +5 secondes supplémentaires |
| 🔥 **Allume-feu** | Cuisine uniquement | 30 cauris | La jauge de feu démarre en zone verte au lieu d'orange |
| 🔀 **Mélangeur** | Cuisine uniquement | 40 cauris | 1 utilisation activable : mélange et redistribue aléatoirement toutes les tuiles de la grille |
| 👀 **Œil de Mamie** | Marché et Cuisine | 25 cauris | Met en surbrillance le meilleur coup possible pendant 3 secondes. 2 utilisations par stage. |
| ⭐ **Panier d'avance** | Marché uniquement | 50 cauris | Le marché démarre avec 3 ingrédients déjà dans le panier (1 de chaque type) |

### 7.7 Ingrédients Légendaires

Les ingrédients légendaires sont des power-ups **ultra-rares et consommables** (usage unique). Ils s'obtiennent exclusivement en récompense d'une victoire parfaite (3 étoiles) au Défi Mamie.

| Ingrédient Légendaire | Icône | Effet en cuisine |
|---|---|---|
| 🌿 **Adjovan** | Feuille d'adjovan dorée | **Joker universel.** Se substitue à n'importe quel ingrédient dans un match recette. Le joueur place l'Adjovan sur la grille : il prend la forme de l'ingrédient manquant pour compléter un combo recette. Extrêmement puissant pour débloquer des situations difficiles. |
| 🫚 **Kankankan** | Racine de kankankan luminescente | **Feu éternel.** La jauge de feu est bloquée au maximum (zone "chaud") pendant 20 secondes. Tous les plats produits pendant cette durée valent ×3. Idéal pour les phases finales d'un stage difficile. |
| 🧂 **Sel du village** | Grain de sel cristallin brillant | **Double portion.** Pendant 15 secondes, chaque match recette produit **2 plats au lieu de 1**. Permet de rattraper un retard ou d'exploser le score. |

**Utilisation :** Avant le début d'un stage cuisine, le joueur peut choisir d'équiper un ingrédient légendaire en plus de son power-up acheté. L'ingrédient apparaît dans un slot dédié et s'active en le tapant pendant le stage. Une fois utilisé, il est consommé et disparaît de l'inventaire.

---

## 8. SCORING ET ÉTOILES

### 8.1 Score par stage

**Stage Marché :**

Le score du marché n'est pas chiffré. Le résultat est le **contenu du panier** qui impacte directement la difficulté de la cuisine. Le marché est un moyen, pas une fin.

**Stage Cuisine :**

| Élément | Points |
|---|---|
| 1 plat produit | 100 points de base |
| Multiplicateur de zone de feu | ×0.5 (tiède) / ×1 (OK) / ×2 (bon) / ×3 (chaud) |
| Plat produit par cascade (automatique) | +50 points bonus |
| Match filler charbon | 10 points |
| Match filler Maggi | 20 points (+ effet ×2 sur prochain plat) |
| Match filler piment | 15 points (+ effet ×2 global 8 secondes) |
| Match filler eau | 10 points |
| Match filler ustensile | 5 points |
| Combo cascade ×3 | +200 points bonus |
| Combo cascade ×5+ | +500 points bonus |

**Stage Défi Mamie :**

Même système de scoring que la cuisine, avec un multiplicateur global ×1.5 sur tous les points (les défis Mamie valent plus car ils sont plus durs).

### 8.2 Étoiles par stage

| Étoiles | Condition |
|---|---|
| ⭐ | Objectif du stage atteint |
| ⭐⭐ | Objectif atteint + jauge de feu moyenne ≥ zone "bon" |
| ⭐⭐⭐ | Objectif atteint + jauge de feu moyenne ≥ zone "chaud" + au moins 2 cascades ×3+ |

### 8.3 Score global du niveau

Le score total du niveau = somme des scores des 3 stages. Les étoiles du niveau = minimum d'étoiles entre les 3 stages (le maillon faible détermine la note globale). Cela encourage à rejouer pour améliorer le stage le plus faible.

---

## 9. PROGRESSION ET CARTE

### 9.1 La carte de Côte d'Ivoire

La progression se fait sur une **carte illustrée de la Côte d'Ivoire**. Chaque point sur la carte est un niveau (un plat d'une ville). Le joueur avance de ville en ville. Chaque ville a sa **Mamie locale** avec une personnalité unique (voir section 11.5).

### 9.2 Exemples de niveaux par zone

**Zone 1 — Abidjan (Niveaux 1-10) :**

| Niveau | Plat | Quartier/Commune | Ingrédients |
|---|---|---|---|
| 1 | Alloco | Cocody | Banane plantain, Huile, Piment |
| 2 | Attiéké Poisson | Treichville | Attiéké, Poisson, Oignon |
| 3 | Garba | Adjamé | Attiéké, Thon, Huile |
| 4 | Placali sauce graine | Yopougon | Placali, Graine de palme, Viande |
| 5 | Kedjenou | Marcory | Poulet, Tomate, Aubergine |

**Zone 2 — Intérieur du pays (Niveaux 11-20) :**

| Niveau | Plat | Ville | Ingrédients |
|---|---|---|---|
| 11 | Kabato | Bouaké | Farine de maïs, Eau, Sucre |
| 12 | Tô sauce dah | Korhogo | Farine de mil, Gombo, Poisson fumé |
| 13 | Riz sauce graine | Man | Riz, Graine de palme, Crabe |
| 14 | Foutou banane | Daloa | Banane plantain, Igname, Sauce |

**Zones suivantes** : San-Pédro, Bondoukou, Odienné, etc. Chaque zone débloque 8-10 niveaux.

### 9.3 Tutoriel (Niveaux 1-3)

Les 3 premiers niveaux servent de **tutoriel progressif** :

- **Niveau 1** : Tutoriel marché guidé (on montre au joueur comment matcher). Cuisine très simple avec beaucoup d'ingrédients et peu de fillers. L'objectif est bas (2 plats). La jauge de feu baisse très lentement. Le Défi Mamie est absent.
- **Niveau 2** : Marché libre. Cuisine normale mais objectif facile (3 plats). Introduction des fillers et de leurs effets. Premier Défi Mamie très simple (contrainte légère).
- **Niveau 3** : Gameplay complet. Introduction des tuiles spéciales (Élan). Le joueur est maintenant autonome.

---

## 10. IDENTITÉ VISUELLE — STYLE "WAX MODERNE"

### 10.1 Direction artistique

Le style **Wax Moderne** fusionne la géométrie des tissus wax ouest-africains avec un rendu cartoon 2D flat et moderne. Les motifs wax sont intégrés subtilement (textures de fond, motifs sur les tuiles, bordures) sans surcharger l'interface.

### 10.2 Palette de couleurs

**Couleurs principales :**

| Couleur | Code | Usage |
|---|---|---|
| Orange mangue | #FF8C42 | Couleur dominante, boutons principaux, huile |
| Jaune attiéké | #FFD166 | Ingrédients, récompenses, attiéké |
| Rouge piment | #E63946 | Urgence, jauge de feu, piment |
| Vert feuille | #2D6A4F | Succès, victoire, légumes |
| Bleu indigo | #1D3557 | Fond, texte, poisson |
| Brun bois | #8B5E3C | Marché, éléments naturels |

**Couleurs d'accent :**

| Couleur | Code | Usage |
|---|---|---|
| Or | #FFB800 | Combos, étoiles, cauris |
| Rose vif | #FF006E | Multiplicateurs, moments spéciaux |

### 10.3 Design des tuiles

**Principe :** Chaque tuile se distingue par 3 attributs simultanés : Couleur + Forme + Motif wax subtil. Cela garantit la lisibilité même pour les joueurs daltoniens.

**Tuiles ingrédients (au marché) :**
- Forme : **arrondie**, brillante, avec reflet
- Exemples : Attiéké = cercle jaune, Poisson = losange bleu, Huile = goutte orange
- Motif wax léger en filigrane sur chaque tuile

**Tuiles fillers (en cuisine) :**
- Forme : **anguleuse**, mate, sans reflet
- Exemples : Charbon = carré brun, Maggi = rectangle doré, Piment = triangle rouge
- Contraste visuel immédiat avec les ingrédients

**Tuiles spéciales :**
- 💫 Élan : Flèches directionnelles animées, halo lumineux
- 🌪️ Tornade : Arc-en-ciel tourbillonnant
- 💥 Explosion : Pulsation ondulante, lueur rouge-or

### 10.4 Ambiances des phases de jeu

**🛒 Marché :**
- Fond : Bois naturel, bâche wax colorée au-dessus
- Éléments : Panier en osier (jauge panier), porte-monnaie en cuir (budget)
- Ambiance : Chaud, vivant, populaire
- Lumière : Soleil de midi, ombres douces

**🍳 Cuisine :**
- Fond : Carrelage coloré avec motifs wax géométriques
- Éléments : Marmite en aluminium (jauge feu), plan de travail propre, vapeur légère
- Ambiance : Concentré, chaleureux, professionnel
- Lumière : Intérieur lumineux, reflets sur l'aluminium

**👵 Défi Mamie :**
- Même fond cuisine + bandeau Mamie en haut (15% hauteur écran)
- Filtre de couleur légèrement plus saturé (tension)
- Éléments de la contrainte visibles (obstacles, timer spécial)

### 10.5 Ambiance sonore

| Phase | Musique | Effets sonores |
|---|---|---|
| Marché | Coupé-décalé léger, percussions africaines, tempo rapide | Brouhaha de marché, klaxons, appels des marchandes, bruit de pièces |
| Cuisine | Zouglou doux, rythme mid-tempo, montée en intensité avec la jauge de feu | Grésillement d'huile, couteau qui coupe, marmite qui bout, cling de la cuillère |
| Défi Mamie | Musique dramatique, tam-tam, tension | Voix de Mamie qui commente, exclamations |
| Victoire | Fanfare festive, coupé-décalé joyeux | Applaudissements, "C'est chaud !" |
| Échec | Musique douce et encourageante | Mamie : "C'est pas grave, recommence !" |

---

## 11. UI/UX ET INTÉGRATION MAMIE

### 11.1 Layouts en mode portrait

**Layout Marché (7×8) :**

```
┌──────────────────────────┐
│  💰 187 cauris restants  │  ← Porte-monnaie visuel
│  ─────────────────────── │
│   ┌────────────────┐ 🧺  │
│   │ ○ ○ ○ ○ ○ ○ ○ │ 6/8 │  ← Grille 7 colonnes
│   │ ○ ○ ○ ○ ○ ○ ○ │ 4/8 │     × 8 lignes
│   │ ○ ○ ○ ○ ○ ○ ○ │ 8/8 │
│   │ ○ ○ ○ ○ ○ ○ ○ │     │  ← Panier à droite
│   │ ○ ○ ○ ○ ○ ○ ○ │     │
│   │ ○ ○ ○ ○ ○ ○ ○ │     │
│   │ ○ ○ ○ ○ ○ ○ ○ │     │
│   │ ○ ○ ○ ○ ○ ○ ○ │     │
│   └────────────────┘     │
│  [👀] [🛒]              │  ← Power-ups, zone pouce
└──────────────────────────┘
```

**Layout Cuisine (6×7) :**

```
┌──────────────────────────┐
│ 🍲 GARBA    3/5 plats    │  ← Recette + objectif
│ 🟡 + 🐟 + 🔵            │  ← Rappel ingrédients
│  ─────────────────────── │
│ 🔥│ ┌──────────────┐    │
│ 🔥│ │ ○ ○ ○ ○ ○ ○  │    │  ← Grille 6 colonnes
│ 🔥│ │ ○ ○ ○ ○ ○ ○  │    │     × 7 lignes
│ 🔥│ │ ○ ○ ○ ○ ○ ○  │    │
│   │ │ ○ ○ ○ ○ ○ ○  │    │  ← Jauge feu à gauche
│   │ │ ○ ○ ○ ○ ○ ○  │    │
│   │ │ ○ ○ ○ ○ ○ ○  │    │
│   │ │ ○ ○ ○ ○ ○ ○  │    │
│   │ └──────────────┘    │
│  [🔀] [🌿]              │  ← Power-ups, zone pouce
└──────────────────────────┘
```

**Différence ressentie :** Les tuiles en cuisine sont ~15% plus grosses que celles du marché. Le joueur passe d'une grille dense et frénétique à une grille aérée et stratégique.

### 11.2 Spécifications tactiles

| Paramètre | Valeur |
|---|---|
| Geste principal | Swipe (swap tuiles adjacentes) |
| Geste secondaire | Tap (activer Tornade, power-up) |
| Geste pause | Swipe down |
| Taille minimum tuile | 46pt (marché budget) / 53pt (cuisine budget) |
| Taille idéale tuile | 50pt (marché) / 58pt (cuisine) |
| Zone morte de swipe | 5pt (éviter faux positifs) |
| Concurrent matching | **Activé** — le joueur peut swiper pendant les cascades (style Royal Match) |

### 11.3 Spécifications animations

Toutes les animations sont **ultra-rapides** pour maintenir le flow. Le concurrent matching (possibilité de jouer pendant les animations) est la clé du rythme addictif.

| Animation | Durée | Notes |
|---|---|---|
| Swap (échange tuiles) | 0.20s | Fluide, élastique |
| Disparition (match) | 0.15s | Pop avec particules |
| Chute gravité | 0.18s/case | Rebond léger à l'atterrissage |
| Production plat | 1.0s | **Moment star** — fusion dorée, vapeur, grésillement |
| Activation Élan | 0.30s | Rayon lumineux traversant la ligne |
| Activation Explosion | 0.35s | Onde de choc circulaire |
| Activation Tornade | 0.50s | Spirale aspirante |
| Méga-combo | 0.80s | Écran tremble, flash lumineux |

### 11.4 Feedback triple (Visuel + Son + Haptic)

Chaque action significative déclenche un feedback sur **3 canaux simultanés** :

| Événement | Visuel | Son | Haptic |
|---|---|---|---|
| Match de 3 (filler) | Disparition avec étincelles | "Pop" léger | Vibration courte (10ms) |
| Match de 3 (recette = PLAT) | **Fusion dorée**, vapeur, icône plat | Grésillement + "ding" satisfaisant | Vibration montante culminante (50ms) |
| Match de 4 (Élan créé) | Flèches apparaissent sur tuile | "Shwiiing!" | Vibration directionnelle (20ms) |
| Match de 5 (Tornade créée) | Tourbillon arc-en-ciel | Son de vent montant | Vibration spirale (30ms) |
| Activation Élan | Rayon lumineux traversant la ligne | "Shwiiing!" puissant | Vibration ligne (40ms) |
| Activation Explosion | Onde de choc 3×3 | "BOOM" sourd | Vibration forte unique (60ms) |
| Tornade + Tornade | Tous les fillers aspirés | Vent violent + crash | Vibration longue décroissante (100ms) |
| Cascade ×3 | Texte "COMBO ×3!" avec flammes | Montée musicale | Triple vibration rapide |
| Cascade ×5+ | Écran tremble + texte "DJAKOUADJO!" | Cri + explosion musicale | Vibration longue puissante (150ms) |
| Feu en zone "Chaud" | Halo rouge-or autour de la grille | Crépitement constant | Micro-vibrations continues |
| Feu en zone "Froid" | Écran s'assombrit, givre aux bords | Tic-tac angoissant | Vibrations d'alerte |

### 11.5 Intégration Mamie — Stratégie 5 couches

**Principe fondamental :** Mamie est le cœur émotionnel du jeu. Elle est **omniprésente SANS être sur la grille** pendant le puzzle. Benchmark : Royal Match (King Robert), Homescapes (Austin) — le personnage principal n'apparaît jamais sur l'écran de puzzle, seulement entre les niveaux et en voix off.

**Couche 1 — Voix invisible (pendant le gameplay) :**

Commentaires audio ponctuels pendant le jeu, sans apparition visuelle sur la grille. Le joueur entend Mamie dans son oreille :

| Situation | Exemples de phrases (français ivoirien) |
|---|---|
| Bon coup | "Ça c'est bien !" / "Ah, tu commences à comprendre !" |
| Combo ×3+ | "Djakouadjo ! Tu gères oh !" |
| Feu qui baisse | "Attention ! Le feu va mourir !" / "Souffle dessus !" |
| Plat produit | "Hmm, ça sent bon !" / "C'est comme ça même !" |
| Échec | "C'est pas grave, recommence !" / "Même moi je rate parfois…" |
| Inactivité 3s | "Tu dors là ?" / "Bouge un peu !" |

Fréquence : 1 commentaire toutes les 15-20 secondes maximum. Jamais intrusif.

**Couche 2 — Hôtesse entre les niveaux :**

Mamie apparaît en **plein écran** aux moments de transition :

| Moment | Apparition |
|---|---|
| Pré-marché | Mamie donne la mission : "Aujourd'hui on fait du garba ! Va me chercher ça au marché" |
| Pré-cuisine | Mamie inspecte le panier et commente : "Bon, t'as pas beaucoup de poisson mais on va se débrouiller" |
| Post-cuisine (victoire ⭐) | Mamie goûte, fait la moue : "C'est passable…" |
| Post-cuisine (victoire ⭐⭐) | Mamie sourit : "Pas mal du tout !" |
| Post-cuisine (victoire ⭐⭐⭐) | Mamie danse : "Mon petit(e) est devenu(e) chef !" |
| Échec | Mamie console : "Ça va aller, on recommence" |

**Couche 3 — Boss level (Défi Mamie) :**

Pendant le Défi Mamie, un **bandeau narratif** occupe les 15% supérieurs de l'écran :
- Visage de Mamie + bulle avec la contrainte
- Le bandeau s'affiche 3 secondes puis disparaît (la grille récupère l'espace)
- Mamie réapparaît en plein écran à la victoire/défaite

**Couche 4 — Carte et galerie :**

Chaque ville sur la carte a sa **Mamie locale**, avec un look et une personnalité uniques :

| Ville | Mamie | Personnalité |
|---|---|---|
| Adjamé (Abidjan) | Mamie Adjoua | Directe, parle fort, reine du garba |
| Cocody (Abidjan) | Mamie Affoué | Élégante, exigeante, standards hauts |
| Treichville (Abidjan) | Mamie Lou | Chaleureuse, rigolote, accent nouchi |
| Korhogo | Mamie Awa | Sénoufo, calme mais redoutable |
| Man | Mamie Thérèse | Yacouba, généreuse, portions énormes |
| Bouaké | Mamie Kadi | Baoulé, rusée, défis retors |

Les Mamies se débloquent et s'ajoutent à une **galerie de personnages** consultable. Le joueur peut voir leur portrait, leur spécialité culinaire, et leurs statistiques boss.

**Couche 5 — Micro-détails omniprésents :**

| Élément | Présence de Mamie |
|---|---|
| Logo de l'app | Silhouette de Mamie avec marmite |
| Écran de chargement | Mamie qui goûte avec une cuillère |
| Notifications push | "Mamie Adjoua te demande : tu reviens cuisiner ?" |
| Cahier de recettes | Commentaires manuscrits de Mamie sur chaque recette |
| Crédit Mamie (filet de sécurité) | "Mamie te prête 200 cauris, rembourse quand tu peux" |
| Noms des power-ups | "Œil de Mamie", "Crédit Mamie" |
| Vies | "Énergie de cuisine" (flammes de Mamie) |

**Résultat de la stratégie 5 couches :** Mamie est dans l'oreille du joueur pendant le jeu, dans ses yeux entre les niveaux, et dans son esprit tout le temps. Elle ne gêne jamais le gameplay mais elle EST le jeu émotionnellement.

---

## 12. SYSTÈMES D'ADDICTION ET DE RÉTENTION

### 12.1 Vies et énergie

Le joueur a **5 vies** maximum. Chaque échec de stage coûte 1 vie. Les vies se régénèrent à raison de **1 vie toutes les 30 minutes**. Les amis peuvent envoyer des vies.

Thématiquement, les vies s'appellent **"Énergie de cuisine"** et sont représentées par des flammes.

### 12.2 Connexion quotidienne

| Jour consécutif | Récompense |
|---|---|
| Jour 1 | 25 cauris |
| Jour 2 | 35 cauris |
| Jour 3 | 50 cauris |
| Jour 4 | 50 cauris + 1 power-up Œil de Mamie |
| Jour 5 | 75 cauris |
| Jour 6 | 75 cauris + 1 power-up Mélangeur |
| Jour 7 | 100 cauris + 1 ingrédient légendaire aléatoire |

Le compteur se réinitialise si le joueur manque un jour.

### 12.3 Cahier de recettes

Un **cahier de recettes** se remplit à chaque niveau complété. Chaque page montre :
- Une belle illustration du plat
- La liste des vrais ingrédients
- La vraie recette simplifiée
- Les commentaires manuscrits de Mamie
- Le score record du joueur sur ce niveau
- Les étoiles obtenues

C'est un objectif de collection et un bonus éducatif. La diaspora ivoirienne trouvera un intérêt personnel à débloquer toutes les recettes.

### 12.4 Événements saisonniers

| Événement | Période | Contenu spécial |
|---|---|---|
| Noël / Nouvel An | Décembre | Niveaux spéciaux : poulet braisé, riz gras de fête |
| Tabaski | Variable | Niveaux spéciaux : plats de mouton |
| Fête des Mères | Mai | Défis Mamie spéciaux avec récompenses doubles |
| Indépendance (7 août) | Août | Événement patriotique, plats de toutes les régions |
| Plat de la semaine | Chaque semaine | 1 niveau temporaire avec récompenses exclusives |

### 12.5 Social

- **Classement entre amis** : "Qui est le meilleur cuisinier ?"
- **Envoi de vies** entre amis
- **Envoi de plats** : envoyer un plat terminé à un ami (cosmétique, il reçoit une notification avec l'illustration)
- **Défis entre amis** : jouer le même niveau et comparer les scores

---

## 13. MONÉTISATION

### 13.1 Principes

La monétisation respecte le joueur. Le jeu est entièrement jouable gratuitement. Les achats accélèrent la progression mais ne la conditionnent jamais.

### 13.2 Sources de revenus

| Source | Description |
|---|---|
| **Packs de cauris** | 500, 1500, 5000 cauris à des prix progressifs |
| **Packs de power-ups** | Lots de power-ups à prix réduit |
| **Pass "Chef VIP"** (mensuel) | Niveaux exclusifs, pas de publicités, 1 ingrédient légendaire/semaine, 100 cauris/jour, cosmétiques exclusifs |
| **Cosmétiques** | Tabliers, cuisines, avatars (purement visuels, achetables en Étoiles Mamie) |
| **Publicités récompensées** | Le joueur choisit de regarder une pub pour 50 cauris ou 1 vie |
| **Publicité interstitielle** | Pub courte entre les stages (supprimée pour les VIP) |

### 13.3 Ce qui n'est PAS en vente

- Les étoiles Mamie (uniquement gagnées en jeu)
- Les victoires de stage (pas de "skip level")
- Les ingrédients légendaires individuels (uniquement via Mamie ou Pass VIP)

---

## 14. RÉSUMÉ DE LA BOUCLE DE JEU COMPLÈTE

```
1. Le joueur choisit un niveau sur la carte de Côte d'Ivoire
   │
2. MARCHÉ (grille 7×8, match-3 classique)
   ├── Budget en cauris qui s'écoule (1 cauri/seconde)
   ├── 3 types d'ingrédients sur la grille
   ├── Cap : 8 par ingrédient, 24 total
   ├── Combos → tuiles spéciales (Élan, Tornade, Explosion)
   ├── Tuiles : 46-50pt de large (lisibles sur tous téléphones)
   └── Fin : budget épuisé → panier constitué
   │
3. CUISINE (grille 6×7, match de recette)
   ├── Ingrédients du panier + fillers sur la grille
   ├── Aligner 3 ingrédients différents = 1 plat
   ├── Matcher 3 fillers identiques = effets bonus
   ├── Jauge de feu = timer déguisé (×0.5 à ×3 multiplicateur)
   ├── Tuiles spéciales détruisent les fillers uniquement (ingrédients protégés)
   ├── Tuiles : 53-58pt de large (~15% plus grosses que le marché)
   └── Fin : objectif atteint (victoire) OU feu éteint/bloqué (échec)
   │
4. DÉFI MAMIE (grille 6×7, match de recette + contrainte)
   ├── Grille prégénérée (indépendante du marché)
   ├── Contrainte unique par niveau (6 types en rotation)
   └── Récompenses rares : cauris, étoiles Mamie, ingrédients légendaires
   │
5. FIN DU NIVEAU
   ├── Score total = somme des 3 stages
   ├── Étoiles = minimum des 3 stages
   ├── Recette débloquée dans le cahier
   ├── Cauris gagnés ajoutés au portefeuille
   └── Prochain niveau débloqué sur la carte
```

---

## 15. SPÉCIFICATIONS TECHNIQUES RÉSUMÉES

### 15.1 Grilles et tuiles

| Paramètre | Marché | Cuisine / Défi Mamie |
|---|---|---|
| Grille | 7 colonnes × 8 lignes | 6 colonnes × 7 lignes |
| Cases totales | 56 | 42 |
| Format | Rectangle vertical | Rectangle vertical |
| Taille tuile (téléphone budget 320pt) | 46pt | 53pt |
| Taille tuile (milieu de gamme 370pt) | 50pt | 58pt |
| Taille tuile (flagship 390pt) | 53pt | 62pt |
| Standard Apple (minimum 44pt) | ✅ > 44pt | ✅ > 44pt |

### 15.2 Cap et équilibre

| Paramètre | Valeur |
|---|---|
| Cap par ingrédient (marché) | 8 unités |
| Cap total (marché) | 24 ingrédients |
| Grille cuisine | 42 cases |
| Ratio idéal ingrédients/fillers | ~57%/43% (marché excellent) |
| Nombre de types de fillers | 5 (Charbon, Maggi, Piment, Eau, Ustensile) |

### 15.3 Téléphones cibles

| Catégorie | Exemples | Largeur écran | Support |
|---|---|---|---|
| Budget | Tecno Spark, Itel A-series, Redmi A | 320-340pt | ✅ Optimisé prioritaire |
| Milieu de gamme | Infinix Hot, Samsung Galaxy A, Redmi Note | 360-380pt | ✅ Expérience standard |
| Haut de gamme | iPhone 14+, Samsung Galaxy S, Pixel | 390-430pt | ✅ Expérience premium |

---

*Document de game design — Mamie Cuisine — Version 2.0*
*Mise à jour : grilles optimisées (7×8 marché / 6×7 cuisine), cap 24 ingrédients, identité Wax Moderne, intégration Mamie 5 couches, spécifications UI/UX et animations complètes.*
