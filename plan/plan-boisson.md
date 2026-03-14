# MAMIE CUISINE - Phase Boisson : "Le Verre Qui Se Remplit"

## Plan d'Intégration — Document Agents

> **Objectif** : Remplacer l'actuel stage "Défi Mamie" (`MamieChallenge`) par la Phase Boisson.
> Le flow devient : **Marché → Cuisine → Boisson → Résultats**.
> Ce document contient TOUTES les instructions nécessaires pour implémenter et tester cette intégration.

---

## Table des Matières

1. [Vue d'ensemble](#vue-densemble)
2. [Gameplay](#le-concept--gameplay)
3. [Grille & Récipients](#la-grille--forme-du-récipient)
4. [Catalogue Boissons (50 niveaux)](#les-boissons--catalogue-complet-50-niveaux)
5. [Déroulement d'une Partie](#déroulement-dune-partie)
6. [Progression de Difficulté](#progression-de-difficulté)
7. [Tuiles Spéciales](#tuiles-spéciales)
8. [Score & Étoiles](#système-de-score-et-étoiles)
9. [Intégration Flow](#intégration-dans-le-flow)
10. [Réactions de Mamie](#réactions-de-mamie)
11. [Architecture Technique](#architecture-technique)
12. [Modifications Fichiers Existants](#modifications-des-fichiers-existants)
13. [Tests](#tests)
14. [Estimation](#estimation-de-développement)

---

## Vue d'ensemble

La Phase Boisson est le **3ème stage** de chaque niveau, après le Marché et la Cuisine. Le joueur prépare la boisson qui accompagne le plat. C'est un **bonus stage** : plus simple et plus court que les phases précédentes, c'est une récompense jouable, pas un 3ème défi.

### Flow complet d'un niveau

```
MARCHÉ (match-3, 60-120s)
    ↓ collecte d'ingrédients
CUISINE (match-3, 120-180s)
    ↓ plat cuisiné
BOISSON (match-3, 45-75s) ← REMPLACE MamieChallenge
    ↓ boisson préparée
RÉSULTATS
```

### Principes de design

| Principe | Détail |
|----------|--------|
| **Plus simple que la Cuisine** | Le joueur a mérité ce moment. Pas de surcharge cognitive |
| **Même core mechanic** | Swap + match de tuiles. Pas de nouvelle mécanique à apprendre |
| **Bonus, pas punition** | L'échec ne fait pas perdre la victoire du niveau, juste un bonus réduit |
| **Visuellement frais** | Grille en forme de récipient + liquide qui monte = sensation nouvelle |
| **Ancré dans le réel** | Chaque geste correspond à la vraie préparation de la boisson |
| **Court** | 45-75 secondes, 10-20 coups maximum |

---

## Le Concept : Gameplay

### Ce que le joueur voit

```
           ╔════════╗
           ║ ROBINET ║
           ╚══╤══╤══╝
              │  │         ← le liquide coule en continu
              ▼  ▼
      ┌────────────────┐
      │  🌺  🍬  🧊  🍋 │   ← tuiles au-dessus du liquide (jouables)
      │  🍋  🌺  🍬  🧊 │
      │  🧊  🍋  🌺  🍬 │
      │~~~~~~~~~~~~~~~~│   ← NIVEAU DU LIQUIDE (monte en temps réel)
      │  🍬  🧊  🍋  🌺 │   ← tuiles sous le liquide (noyées, injouables)
      │  🌺  🍬  🧊  🍋 │
      └────────────────┘
         forme du verre

      ┌─ RECETTE ──────┐
      │ 🌺 ×12 [████░░] │   ← compteurs d'ingrédients à remplir
      │ 🍬 ×8  [██████] │
      │ 🍋 ×4  [███░░░] │
      │ 🧊 ×6  [████░░] │
      └─────────────────┘
```

### Les deux forces opposées

```
   LE ROBINET                    LE JOUEUR
       ↓                            ↓
 Verse du liquide              Matche des tuiles
 Le niveau MONTE               Le niveau BAISSE
       ↓                            ↓
   DÉBORDEMENT        ←→       BOISSON PRÊTE
    (défaite)                    (victoire)
```

Le robinet coule **en temps réel**, lentement mais sans s'arrêter. Le liquide coloré (rouge bissap, jaune gingembre...) monte dans le verre. Le joueur matche les tuiles-ingrédients pour compléter la recette. Chaque match fait baisser légèrement le niveau.

### Les tuiles

Chaque boisson a **4-5 types de tuiles**, toutes liées à la vraie recette :

| Tuile | Rôle gameplay | Effet sur le niveau de liquide |
|-------|---------------|-------------------------------|
| **Ingrédient principal** (ex: fleur d'hibiscus) | Remplit le compteur de recette | Baisse normale |
| **Sucre** | Remplit le compteur + bonus score | Baisse normale |
| **Citron / Arôme** | Remplit le compteur + ralentit le robinet 3s | Baisse normale |
| **Glaçon** | Le power-up naturel | Match-3 = baisse FORTE. Match-4+ = GEL du robinet 3s |
| **Filler** (ex: peau de fruit, pépin) | Encombre la grille | Baisse faible |

Les **glaçons** sont le mécanisme clé de survie :
- Match de 3 glaçons → le niveau baisse d'une rangée entière
- Match de 4+ glaçons → le robinet se GÈLE pendant 3 secondes (l'eau ne coule plus)
- Les glaçons sont plus rares que les autres tuiles → le joueur les cherche stratégiquement

### Condition de victoire / défaite

| Résultat | Condition | Ce qui se passe |
|----------|-----------|-----------------|
| **Victoire** | Tous les compteurs de la recette sont remplis | Le robinet se ferme (clac!), Mamie prend le verre et le sert |
| **Défaite** | Le liquide atteint le bord du verre et déborde | Le liquide coule sur la table, Mamie fait les gros yeux |
| **Victoire parfaite** | Recette complète + liquide en dessous de 50% | Animation bonus, Mamie danse, score x2 |

### Le dilemme stratégique

> "Je vois un match de sucre mais j'ai déjà assez de sucre. Est-ce que je le fais quand même pour baisser le niveau ? Ou je cherche les fleurs d'hibiscus qu'il me manque ?"

> "Il y a 2 glaçons côte à côte, mais le 3ème est noyé sous le liquide. Je dois d'abord baisser le niveau avec d'autres matchs pour le récupérer."

---

## La Grille : Forme du Récipient

La grille n'est **pas rectangulaire**. Elle prend la forme du récipient de la boisson.

### Formes disponibles

#### Verre classique (Bissap, Jus de mangue)
```
R6 :  [_][_][_][_][_][_][_]   7 cases
R5 :  [_][_][_][_][_][_][_]   7
R4 :   [_][_][_][_][_][_]     6
R3 :    [_][_][_][_][_]       5
R2 :      [_][_][_]           3
R1 :        [_][_]            2
                        TOTAL = 30
```
Large en haut, étroit en bas. Le fond étroit crée un goulot : peu de matchs possibles, les cascades sont fréquentes.

#### Bouteille (Gnamakoudji, Jus de tamarin)
```
R7 :        [_][_]            2 (goulot)
R6 :        [_][_]            2
R5 :     [_][_][_][_]         4 (épaule)
R4 :   [_][_][_][_][_][_]     6 (corps)
R3 :   [_][_][_][_][_][_]     6
R2 :     [_][_][_][_]         4 (base)
R1 :       [_][_]             2
                        TOTAL = 26
```
Le goulot étroit (2 cases) est un bottleneck stratégique. Les tuiles tombent en file indienne.

#### Canari en argile (Tchapalo, Banji)
```
R7 :        [_][_]            2 (col)
R6 :       [_][_][_]          3
R5 :  [_][_][_][_][_][_]      6 (ventre)
R4 :  [_][_][_][_][_][_]      6
R3 : [_][_][_][_][_][_][_]    7 (ventre max)
R2 :     [_][_][_][_]         4
R1 :       [_][_]             2
                        TOTAL = 30
```
Le ventre large (7 cases) permet des combos massifs. Le col étroit crée une tension en haut.

#### Calebasse (Dèguè, Bouye)
```
R8 :         [_][_][_]        3 (bulbe haut)
R7 :       [_][_][_][_][_]    5
R6 :       [_][_][_][_][_]    5
R5 :         [_][_][_]        3 (étranglement)
R4 :      [_][_][_][_][_][_]  6 (bulbe bas)
R3 :      [_][_][_][_][_][_]  6
R2 :        [_][_][_][_]      4
R1 :          [_][_]          2
                        TOTAL = 34
```
Deux bulbes reliés par un étranglement (3 cases). Crée deux zones de jeu semi-indépendantes.

#### Noix de coco (Eau de coco)
```
R5 :       [_][_][_][_][_]    5
R4 :     [_][_][_][_][_][_][_] 7
R3 :     [_][_][_][_][_][_][_] 7
R2 :     [_][_][_][_][_][_][_] 7
R1 :       [_][_][_][_][_]    5
                        TOTAL = 31
```
Forme ovale, large et courte. Beaucoup de place pour les matchs, session rapide.

---

## Les Boissons : Catalogue Complet (50 niveaux)

### Palette d'Ingrédients-Tuiles (optimisée pour minimiser les sprites)

Le jeu utilise **18 sprites d'ingrédients** réutilisés sur toutes les boissons, plus le **Glaçon** universel :

| # | Sprite | Couleur dominante | Utilisé dans |
|---|--------|-------------------|-------------|
| 1 | **Glaçon** | Bleu translucide | TOUTES les boissons froides (power-up universel) |
| 2 | **Sucre** | Blanc | La plupart des boissons |
| 3 | **Citron** | Jaune-vert | Bissap, Gnamakoudji, Jus citron, Cocktails |
| 4 | **Miel** | Doré ambré | Boissons chaudes, Infusions |
| 5 | **Fleur d'hibiscus** | Rouge foncé | Bissap (froid et chaud) |
| 6 | **Gingembre** | Jaune-brun | Gnamakoudji, Infusions, Thé |
| 7 | **Mangue** | Orange | Jus de mangue, Cocktails |
| 8 | **Tamarin** | Brun | Jus de tamarin |
| 9 | **Menthe** | Vert vif | Bissap, Attaya, Cocktails |
| 10 | **Corossol** | Blanc-vert | Jus de corossol |
| 11 | **Baobab** | Beige-crème | Bouye |
| 12 | **Ananas** | Jaune | Jus d'ananas, Cocktails |
| 13 | **Lait** | Blanc | Dèguè, Corossol, Bouye, Bouillie, Café |
| 14 | **Couscous de mil** | Beige | Dèguè, Bouillie, Zoom-koom |
| 15 | **Feuille de thé** | Vert foncé | Attaya, Kinkeliba, Citronnelle |
| 16 | **Café** | Brun foncé | Café Touba, Nescafé |
| 17 | **Piment** | Rouge vif | Gnamakoudji pimenté (filler/bonus) |
| 18 | **Grain de mil** | Ocre | Tchapalo, Bouillie de mil |
| 19 | **Noix de coco** | Blanc-brun | Eau de coco |

**Fillers (tuiles d'encombrement, réutilisés) :**

| Filler | Visuel | Apparaît dans |
|--------|--------|--------------|
| **Pépin** | Noir petit | Jus de fruits (mangue, corossol, tamarin) |
| **Peau de fruit** | Brun irrégulier | Jus de fruits |
| **Grumeau** | Beige opaque | Dèguè, Bouye, Bouillie |
| **Mousse** | Blanc bulles | Tchapalo, Banji, Zoom-koom |

**Total sprites : 19 ingrédients + 4 fillers + 1 glaçon = 24 sprites**

### Récipients (7 formes)

| # | Récipient | Type | Grille | Boissons associées |
|---|-----------|------|--------|-------------------|
| 1 | **Verre classique** | Froid | 30 cases (trapèze) | Bissap, Mangue, Ananas, Corossol, Citronnade |
| 2 | **Bouteille** | Froid | 26 cases (goulot) | Gnamakoudji, Tamarin, Passion |
| 3 | **Noix de coco** | Froid | 31 cases (ovale) | Eau de coco |
| 4 | **Calebasse** | Froid/Tiède | 34 cases (2 bulbes) | Dèguè, Bouye, Zoom-koom, Banji |
| 5 | **Canari** | Froid/Tiède | 30 cases (jarre) | Tchapalo, Bandji |
| 6 | **Tasse** | Chaud | 28 cases (large, basse) | Café, Thé, Infusions, Bouillie |
| 7 | **Petit verre à thé** | Chaud | 20 cases (petit, rapide) | Attaya, Café Touba |

#### Tasse (boissons chaudes)
```
R5 :  [_][_][_][_][_][_][_]   7
R4 :  [_][_][_][_][_][_][_]   7
R3 :  [_][_][_][_][_][_][_]   7
R2 :   [_][_][_][_][_]        5
R1 :     [_][_]               2
                        TOTAL = 28
```
Large et basse. Anse visible sur le côté (décoratif). Le liquide est chaud → de la vapeur monte au-dessus.

#### Petit verre à thé (Attaya)
```
R4 :   [_][_][_][_][_]        5
R3 :   [_][_][_][_][_]        5
R2 :    [_][_][_][_]          4
R1 :    [_][_][_][_]          4
                        TOTAL = 18 (arrondi à 20 avec bords)
```
Petit et rapide. Sessions de 30-40 secondes. Le robinet verse vite mais la grille est petite → intense.

### Boissons Chaudes vs Froides

| Aspect | Boisson Froide | Boisson Chaude |
|--------|---------------|---------------|
| **Liquide visuel** | Coloré + glaçons flottants | Coloré + vapeur au-dessus |
| **Power-up** | Glaçon (baisse le niveau) | Souffle de vapeur (même effet, skin différent) |
| **Le robinet** | Verse du liquide froid | Verse du liquide fumant |
| **Animation victoire** | Condensation sur le verre | Mamie souffle sur la tasse avant de boire |
| **Gameplay** | Identique | Identique (seul le thème visuel change) |

Le **Glaçon** est remplacé par un **Souffle** (nuage de vapeur) dans les boissons chaudes — même mécanique (baisse le niveau, gèle le robinet), sprite différent.

---

### Les 50 Niveaux : Plat → Boisson

#### Zone 1 — Abidjan (Niveaux 1-10)

| Niv | Plat | Boisson | Type | Récipient | Ingrédients (tuiles) | Robinet | Diff |
|-----|------|---------|------|-----------|---------------------|---------|------|
| 1 | Alloco | **Jus de mangue** | Froid | Verre | Mangue, Sucre, Glaçon | Très lent | ★ |
| 2 | Attiéké poisson | **Eau de coco** | Froid | Noix de coco | Noix de coco, Sucre, Glaçon | Très lent | ★ |
| 3 | Garba | **Bissap** | Froid | Verre | Hibiscus, Sucre, Glaçon | Lent | ★ |
| 4 | Placali sauce graine | **Gnamakoudji** | Froid | Bouteille | Gingembre, Citron, Sucre, Glaçon | Lent | ★ |
| 5 | Kedjenou | **Bissap mentholé** | Froid | Verre | Hibiscus, Menthe, Sucre, Glaçon | Lent | ★ |
| 6 | Foutou igname | **Jus d'ananas** | Froid | Verre | Ananas, Sucre, Glaçon | Moyen | ★★ |
| 7 | Riz gras | **Bissap gingembre** | Froid | Verre | Hibiscus, Gingembre, Sucre, Glaçon | Moyen | ★★ |
| 8 | Sauce claire | **Gnamakoudji citron** | Froid | Bouteille | Gingembre, Citron, Sucre, Glaçon | Moyen | ★★ |
| 9 | Choukouya | **Jus de tamarin** | Froid | Bouteille | Tamarin, Sucre, Citron, Glaçon | Moyen | ★★ |
| 10 | Poisson braisé | **Eau de coco sucrée** | Froid | Noix de coco | Noix de coco, Sucre, Citron, Glaçon | Moyen | ★★ |

#### Zone 2 — Intérieur (Niveaux 11-15)

| Niv | Plat | Boisson | Type | Récipient | Ingrédients (tuiles) | Robinet | Diff |
|-----|------|---------|------|-----------|---------------------|---------|------|
| 11 | Kabato | **Dèguè** | Froid | Calebasse | Lait, Couscous de mil, Sucre, Glaçon | Moyen | ★★ |
| 12 | Tô sauce dah | **Zoom-koom** | Froid | Calebasse | Grain de mil, Gingembre, Sucre, Glaçon | Moyen | ★★ |
| 13 | Riz sauce graine | **Bissap** | Froid | Verre | Hibiscus, Sucre, Citron, Glaçon | Moyen | ★★ |
| 14 | Foutou banane | **Jus de mangue citron** | Froid | Verre | Mangue, Citron, Sucre, Glaçon | Moyen | ★★ |
| 15 | Sauce arachide | **Gnamakoudji pimenté** | Froid | Bouteille | Gingembre, Citron, Piment, Sucre, Glaçon | Rapide | ★★★ |

#### Zone 3 — Centre-Ouest (Niveaux 16-25)

| Niv | Plat | Boisson | Type | Récipient | Ingrédients (tuiles) | Robinet | Diff |
|-----|------|---------|------|-----------|---------------------|---------|------|
| 16 | Sauce aubergine | **Jus d'ananas gingembre** | Froid | Verre | Ananas, Gingembre, Sucre, Glaçon | Moyen | ★★ |
| 17 | Soupe de poisson | **Citronnade** | Froid | Verre | Citron, Sucre, Menthe, Glaçon | Moyen | ★★ |
| 18 | Foutou sauce kopè | **Jus de corossol** | Froid | Verre | Corossol, Lait, Sucre, Glaçon + Pépin | Rapide | ★★★ |
| 19 | Riz au gras | **Bissap gingembre** | Froid | Bouteille | Hibiscus, Gingembre, Sucre, Glaçon | Rapide | ★★★ |
| 20 | Sauce graine crabe | **Jus de tamarin citron** | Froid | Bouteille | Tamarin, Citron, Sucre, Glaçon + Pépin | Rapide | ★★★ |
| 21 | Biékosseu | **Dèguè vanillé** | Froid | Calebasse | Lait, Couscous de mil, Sucre, Glaçon + Grumeau | Rapide | ★★★ |
| 22 | Attiéké poulet | **Gnamakoudji** | Froid | Bouteille | Gingembre, Citron, Sucre, Glaçon | Moyen | ★★ |
| 23 | Igname braisée | **Bouye** | Froid | Calebasse | Baobab, Lait, Sucre, Glaçon + Grumeau | Rapide | ★★★ |
| 24 | Sauce gombo | **Eau de coco** | Froid | Noix de coco | Noix de coco, Sucre, Glaçon | Moyen | ★★ |
| 25 | Agouti sauce | **Tchapalo** | Froid | Canari | Grain de mil, Sucre, Glaçon + Mousse | Rapide | ★★★ |

#### Zone 4 — Nord & Est (Niveaux 26-35)

| Niv | Plat | Boisson | Type | Récipient | Ingrédients (tuiles) | Robinet | Diff |
|-----|------|---------|------|-----------|---------------------|---------|------|
| 26 | Tô sauce arachide | **Café Touba** | Chaud | Petit verre | Café, Gingembre, Sucre, Souffle | Rapide | ★★★ |
| 27 | Riz sauce feuille | **Thé Attaya** | Chaud | Petit verre | Feuille de thé, Menthe, Sucre, Souffle | Rapide | ★★★ |
| 28 | Brochettes boeuf | **Bissap** | Froid | Verre | Hibiscus, Sucre, Citron, Glaçon | Moyen | ★★ |
| 29 | Soupe de viande | **Infusion gingembre** | Chaud | Tasse | Gingembre, Citron, Miel, Souffle | Rapide | ★★★ |
| 30 | Sauce djoumblé | **Jus de mangue** | Froid | Verre | Mangue, Sucre, Glaçon | Moyen | ★★ |
| 31 | Riz wolof | **Bouye lait** | Froid | Calebasse | Baobab, Lait, Sucre, Glaçon + Grumeau | Rapide | ★★★ |
| 32 | Ragoût d'igname | **Thé kinkeliba** | Chaud | Tasse | Feuille de thé, Miel, Sucre, Souffle | Rapide | ★★★ |
| 33 | Poulet DG | **Jus d'ananas** | Froid | Verre | Ananas, Sucre, Menthe, Glaçon | Moyen | ★★ |
| 34 | Sauce pistache | **Gnamakoudji pimenté** | Froid | Bouteille | Gingembre, Citron, Piment, Sucre, Glaçon | Très rapide | ★★★ |
| 35 | Foutou sauce claire | **Bandji** | Froid | Canari | Noix de coco, Sucre, Glaçon + Mousse | Très rapide | ★★★ |

#### Zone 5 — Niveaux Avancés (Niveaux 36-50)

| Niv | Plat | Boisson | Type | Récipient | Ingrédients (tuiles) | Robinet | Diff |
|-----|------|---------|------|-----------|---------------------|---------|------|
| 36 | Garba spécial | **Cocktail mangue-ananas** | Froid | Verre | Mangue, Ananas, Sucre, Glaçon | Rapide | ★★★ |
| 37 | Alloco complet | **Infusion citronnelle** | Chaud | Tasse | Feuille de thé, Citron, Miel, Souffle | Rapide | ★★★ |
| 38 | Kedjenou pintade | **Nescafé au lait** | Chaud | Tasse | Café, Lait, Sucre, Souffle | Rapide | ★★★ |
| 39 | Attiéké garni | **Jus de tamarin pimenté** | Froid | Bouteille | Tamarin, Citron, Piment, Sucre, Glaçon | Très rapide | ★★★ |
| 40 | Sauce kopè poulet | **Dèguè** | Froid | Calebasse | Lait, Couscous de mil, Sucre, Glaçon + Grumeau | Très rapide | ★★★ |
| 41 | Foutou banane sauce graine | **Tchapalo** | Froid | Canari | Grain de mil, Sucre, Glaçon + Mousse | Très rapide | ★★★ |
| 42 | Riz au poisson | **Bissap mentholé** | Froid | Verre | Hibiscus, Menthe, Sucre, Citron, Glaçon | Très rapide | ★★★ |
| 43 | Placali sauce dah | **Bouillie de mil** | Chaud | Tasse | Grain de mil, Lait, Sucre, Souffle + Grumeau | Très rapide | ★★★ |
| 44 | Tô complet | **Zoom-koom** | Froid | Calebasse | Grain de mil, Gingembre, Sucre, Glaçon + Grumeau | Très rapide | ★★★ |
| 45 | Poisson braisé royal | **Cocktail bissap-gingembre** | Froid | Bouteille | Hibiscus, Gingembre, Citron, Sucre, Glaçon | Très rapide | ★★★ |
| 46 | Sauce arachide royale | **Café Touba épicé** | Chaud | Petit verre | Café, Gingembre, Piment, Sucre, Souffle | Très rapide | ★★★ |
| 47 | Choukouya royal | **Jus de corossol** | Froid | Verre | Corossol, Lait, Sucre, Glaçon + Pépin | Très rapide | ★★★ |
| 48 | Kedjenou spécial | **Thé Attaya à la menthe** | Chaud | Petit verre | Feuille de thé, Menthe, Sucre, Souffle | Très rapide | ★★★ |
| 49 | Banquet ivoirien | **Cocktail mangue-baobab** | Froid | Calebasse | Mangue, Baobab, Lait, Sucre, Glaçon | Très rapide | ★★★ |
| 50 | Festin de Mamie | **Bissap royal** | Froid | Verre | Hibiscus, Gingembre, Menthe, Citron, Sucre, Glaçon | Très rapide | ★★★ |

---

### Récapitulatif des Boissons

**18 boissons uniques** réparties sur 50 niveaux :

| Boisson | Type | Apparitions | Niveaux |
|---------|------|-------------|---------|
| **Bissap** (+ variantes) | Froid | 7× | 3, 5, 7, 13, 19, 28, 42, 45, 50 |
| **Gnamakoudji** (+ variantes) | Froid | 5× | 4, 8, 15, 22, 34 |
| **Jus de mangue** (+ variantes) | Froid | 4× | 1, 14, 30, 36 |
| **Eau de coco** (+ variantes) | Froid | 3× | 2, 10, 24 |
| **Jus d'ananas** (+ variantes) | Froid | 3× | 6, 16, 33 |
| **Jus de tamarin** (+ variantes) | Froid | 3× | 9, 20, 39 |
| **Dèguè** (+ variantes) | Froid | 3× | 11, 21, 40 |
| **Jus de corossol** | Froid | 2× | 18, 47 |
| **Bouye (Baobab)** (+ variantes) | Froid | 3× | 23, 31, 49 |
| **Tchapalo** | Froid | 2× | 25, 41 |
| **Bandji** | Froid | 1× | 35 |
| **Zoom-koom** | Froid | 2× | 12, 44 |
| **Citronnade** | Froid | 1× | 17 |
| **Café Touba** (+ variantes) | Chaud | 2× | 26, 46 |
| **Thé Attaya** (+ variantes) | Chaud | 2× | 27, 48 |
| **Infusion gingembre** | Chaud | 1× | 29 |
| **Thé kinkeliba** | Chaud | 1× | 32 |
| **Nescafé au lait** | Chaud | 1× | 38 |
| **Infusion citronnelle** | Chaud | 1× | 37 |
| **Bouillie de mil** | Chaud | 1× | 43 |

**Ratio froid/chaud :** ~38 froids / ~12 chauds (les boissons chaudes arrivent à partir du niveau 26)

### Matrice Ingrédient × Boisson (réutilisation)

Chaque "×" = l'ingrédient apparaît comme tuile dans cette boisson :

| Ingrédient | Bissap | Gnama | Mangue | Coco | Ananas | Tamarin | Dèguè | Corossol | Bouye | Tchapa | Café | Attaya | Infus. | Bouill. |
|------------|--------|-------|--------|------|--------|---------|-------|----------|-------|--------|------|--------|--------|---------|
| Glaçon/Souffle | × | × | × | × | × | × | × | × | × | × | × | × | × | × |
| Sucre | × | × | × | × | × | × | × | × | × | × | × | × | | × |
| Citron | × | × | | | | × | | | | | | | × | |
| Miel | | | | | | | | | | | | | × | |
| Hibiscus | × | | | | | | | | | | | | | |
| Gingembre | × | × | | | × | | | | | | × | | × | |
| Mangue | | | × | | | | | | × | | | | | |
| Tamarin | | | | | | × | | | | | | | | |
| Menthe | × | | | | × | | | | | | | × | | |
| Corossol | | | | | | | | × | | | | | | |
| Baobab | | | | | | | | | × | | | | | |
| Ananas | | | | | × | | | | | | | | | |
| Lait | | | | | | | × | × | × | | × | | | × |
| Couscous mil | | | | | | | × | | | | | | | |
| Feuille thé | | | | | | | | | | | | × | × | |
| Café | | | | | | | | | | | × | | | |
| Piment | | × | | | | × | | | | | × | | | |
| Grain de mil | | | | | | | | | | × | | | | × |
| Noix de coco | | | | × | | | | | | | | | | |

**Ingrédients les plus utilisés** (priorité art) :
1. Glaçon/Souffle — 100% des boissons
2. Sucre — ~90% des boissons
3. Citron — ~35% des boissons
4. Gingembre — ~30% des boissons
5. Hibiscus — ~18% (mais boisson la plus fréquente)
6. Lait — ~25% des boissons
7. Menthe — ~20% des boissons

### Budget Sprites Total

| Catégorie | Nombre | Détail |
|-----------|--------|--------|
| Ingrédients-tuiles | 19 | Voir palette ci-dessus |
| Fillers | 4 | Pépin, Peau de fruit, Grumeau, Mousse |
| Power-ups | 2 | Glaçon (froid), Souffle (chaud) — même mécanique |
| Récipients (contour) | 7 | Verre, Bouteille, Coco, Calebasse, Canari, Tasse, Petit verre |
| Liquides (couleurs) | 8 | Rouge (bissap), Jaune (gingembre/mangue), Brun (tamarin/café), Blanc (coco/lait), Beige (bouye/mil), Vert (citron), Orange (ananas), Rose (corossol) |
| Robinet | 2 | Froid (carafe), Chaud (bouilloire/théière) |
| **TOTAL** | **42 sprites** | Suffisant pour 50 niveaux, 18 boissons |

---

## Déroulement d'une Partie

### Timeline type (60 secondes, Bissap)

| Temps | Ce qui se passe | Tension |
|-------|----------------|---------|
| **0-5s** | Le robinet s'ouvre, le liquide rouge commence à couler. Les tuiles apparaissent dans le verre. | Basse |
| **5-20s** | Le liquide monte lentement. Le joueur matche librement. Toute la grille est jouable. | Basse → Moyenne |
| **20-35s** | Le liquide a noyé 1-2 rangées du bas. L'espace jouable se réduit. Le joueur cherche les glaçons. | Moyenne |
| **35-50s** | 2-3 rangées noyées. Choix critiques : matcher pour le score ou pour survivre ? | Haute |
| **50-60s** | Il reste 2-3 rangées jouables. Le liquide est presque au bord. Chaque match compte. | Maximale |
| **Fin** | Recette complète → robinet se ferme (victoire). Liquide déborde → défaite. | — |

### Rythme du robinet

| Phase | Vitesse | Rangée noyée toutes les... |
|-------|---------|---------------------------|
| Début (0-20s) | Lent | ~10 secondes |
| Milieu (20-40s) | Moyen | ~7 secondes |
| Fin (40-60s) | Rapide | ~5 secondes |
| Urgence (60s+) | Très rapide | ~3 secondes |

---

## Progression de Difficulté

### Niveaux 1-10 : Apprentissage

| Paramètre | Valeur |
|-----------|--------|
| Grille | Grande (noix de coco 31 cases, verre 30 cases) |
| Types de tuiles | 3-4 |
| Vitesse robinet | Lente |
| Compteurs recette | Bas (8-10 par ingrédient) |
| Glaçons | Fréquents (1 sur 5 tuiles) |
| Taux de réussite cible | 90% |

### Niveaux 11-25 : Montée en difficulté

| Paramètre | Valeur |
|-----------|--------|
| Grille | Bouteille 26 cases (goulot = bottleneck) |
| Types de tuiles | 4-5 |
| Vitesse robinet | Moyenne, accélération plus tôt |
| Compteurs recette | Moyens (12-15 par ingrédient) |
| Glaçons | Normaux (1 sur 7 tuiles) |
| Fillers | Apparaissent |
| Taux de réussite cible | 75% |

### Niveaux 26-40 : Challenge

| Paramètre | Valeur |
|-----------|--------|
| Grille | Calebasse 34 cases, canari 30 cases |
| Types de tuiles | 5 |
| Vitesse robinet | Rapide |
| Compteurs recette | Élevés (15-20 par ingrédient) |
| Glaçons | Rares (1 sur 9 tuiles) |
| Obstacles | Tuiles gelées (2 matchs pour casser) |
| Taux de réussite cible | 60% |

### Niveaux 41-50+ : Expert

| Paramètre | Valeur |
|-----------|--------|
| Grille | Toutes les formes, tailles réduites |
| Types de tuiles | 5 + fillers agressifs |
| Vitesse robinet | Très rapide |
| Glaçons | Très rares (1 sur 12 tuiles) |
| Obstacles | Tuiles gelées + sucre cristallisé (se propage si pas cassé) |
| Taux de réussite cible | 45% |

---

## Tuiles Spéciales

Les spéciales existantes (Marché/Cuisine) fonctionnent en Boisson :

| Spéciale | Création | Effet en Boisson |
|----------|----------|-----------------|
| **Élan** (ligne) | Match de 4 en ligne | Détruit toute la rangée → baisse le niveau |
| **Explosion** (3×3) | Match en L ou T | Détruit un bloc 3×3 → grosse baisse de niveau |
| **Tornade** (couleur) | Match de 5 | Détruit toutes les tuiles d'une couleur → massive baisse |

**Combos spéciale + glaçon :**
- Élan + Glaçon = gèle le robinet 5 secondes
- Explosion + Glaçon = baisse le niveau de 2 rangées
- Tornade + Glaçon = gèle le robinet 8 secondes + détruit tous les fillers

---

## Système de Score et Étoiles

### Score

| Action | Points |
|--------|--------|
| Match de 3 | 10 pts |
| Match de 4 | 25 pts |
| Match de 5 | 50 pts |
| Cascade (chaîne) | x1.5 par cascade |
| Glaçon matché | +15 pts bonus |
| Recette complétée | +200 pts |

### Étoiles

| Étoiles | Condition |
|---------|-----------|
| ★☆☆ | Recette complétée (même si le liquide était au bord) |
| ★★☆ | Recette complétée + liquide en dessous de 60% |
| ★★★ | Recette complétée + liquide en dessous de 40% |

### Bonus sur le score global du niveau

```
Score final = Score Marché + Score Cuisine + Bonus Boisson

Bonus Boisson :
  - Non tenté / raté    : +0%
  - 1 étoile            : +10%
  - 2 étoiles           : +20%
  - 3 étoiles           : +35%
```

---

## Intégration dans le Flow

### Transition Cuisine → Boisson

1. Phase Cuisine terminée (victoire)
2. Récap Cuisine (score, étoiles)
3. Écran transition : Mamie dit *"Le plat est prêt ! Il faut la boisson !"*
4. Affichage de la boisson + récipient
5. Bouton "Préparer !" / "Passer" (skip = bonus 0%)
6. Phase Boisson (45-75s)
7. Résultats globaux (Marché + Cuisine + Boisson)

### En cas de défaite Boisson

- Le joueur **ne perd pas** sa victoire de Cuisine
- Bonus réduit (+5% au lieu de +10-35%)
- 1 retry gratuit
- *"Ça déborde oh ! Bon... au moins le plat est bon !"*

---

## Réactions de Mamie

### Intro
- Bissap : *"Un bon plat sans bissap, c'est comme un mariage sans musique !"*
- Gnamakoudji : *"Le gingembre là, si ça brûle pas la gorge, c'est du faux !"*
- Dèguè : *"Le couscous doit être FROID hein ! Froid-froid !"*
- Eau de coco : *"Prends la lourde ! La lourde c'est la plus pleine !"*

### Victoire
- Bissap : *"Regardez ce rouge ! C'est du VRAI bissap ça !"*
- Gnamakoudji : *"Haaaa ça c'est du gingembre ! Même ma gorge est contente !"*
- Dèguè : *"Tu vois cette consistance ? C'est ça le vrai dèguè !"*
- Eau de coco : *"Ahh ! C'est frais ! C'est ça la bonne noix !"*

### Défaite
- Bissap : *"Wôôô, ça déborde ! Tout mon bissap par terre !"*
- Gnamakoudji : *"Le gingembre coule partout ! Qui va nettoyer ça ?!"*
- Dèguè : *"C'est de la soupe maintenant, pas du dèguè !"*
- Eau de coco : *"Tu as renversé ?! Tu as renversé l'eau de coco ?!"*

### Victoire parfaite (3 étoiles)
- *"Mon enfant, tu as la main de Mamie ! Fière de toi !"*

---

## Architecture Technique

### Nouveaux fichiers à créer

> **Racine scripts** : `Assets/_Project/Scripts/`
> **Namespace** : `MamieCuisine.Gameplay.Beverage`, `MamieCuisine.Data`, `MamieCuisine.UI`

```
Assets/_Project/Scripts/
├── Gameplay/Beverage/
│   ├── BeverageGameManager.cs        ← orchestrateur phase Boisson
│   ├── FaucetController.cs           ← robinet (vitesse, accélération, gel)
│   ├── LiquidLevelManager.cs         ← niveau de liquide (montée/baisse)
│   ├── RecipeTracker.cs              ← compteurs d'ingrédients matchés
│   ├── IceCubeEffect.cs              ← effets glaçons (baisse forte, gel)
│   ├── BeverageScoringManager.cs     ← scoring boisson
│   └── BeverageGridAdapter.cs        ← adapte GridData pour grilles non-rect
│
├── Data/
│   ├── SO_BeverageData.cs            ← ScriptableObject par boisson
│   ├── SO_ContainerGridData.cs       ← ScriptableObject par forme de récipient
│   └── BeverageTileType.cs           ← enum des tuiles boisson (séparé de TileType)
│
├── UI/
│   ├── BeverageHudUI.cs              ← HUD (compteurs recette, niveau liquide)
│   ├── FaucetUI.cs                   ← animation robinet + coulée
│   ├── LiquidFillUI.cs              ← sprite liquide masqué par la forme
│   └── BeverageRecapUI.cs            ← écran résultat boisson
```

### Détail de chaque nouveau fichier

#### BeverageTileType.cs (enum séparé)

```csharp
namespace MamieCuisine.Data
{
    /// <summary>
    /// Tile types for the Beverage stage. Separate from kitchen TileType
    /// to avoid collision. Maps ingredient sprites to gameplay roles.
    /// Range: 100+ to avoid conflicts with TileType (1-22).
    /// </summary>
    public enum BeverageTileType
    {
        None = 0,

        // Ingredients (100-119)
        Glacon = 100,       // Power-up (cold) - drop level, freeze faucet
        Souffle = 101,      // Power-up (hot) - same mechanic, different skin
        Sucre = 102,
        Citron = 103,
        Miel = 104,
        Hibiscus = 105,
        Gingembre = 106,
        Mangue = 107,
        Tamarin = 108,
        Menthe = 109,
        Corossol = 110,
        Baobab = 111,
        Ananas = 112,
        Lait = 113,
        CouscousMil = 114,
        FeuilleDThe = 115,
        Cafe = 116,
        Piment = 117,
        GrainDeMil = 118,
        NoixDeCoco = 119,

        // Fillers (130-134)
        Pepin = 130,
        PeauDeFruit = 131,
        Grumeau = 132,
        Mousse = 133,

        // Specials (reuse existing IDs conceptually, but as beverage context)
        Elan = 20,          // Same as kitchen
        Tornade = 21,
        Explosion = 22
    }
}
```

#### SO_ContainerGridData.cs

```csharp
namespace MamieCuisine.Data
{
    /// <summary>
    /// Defines the shape of a beverage container as a non-rectangular grid.
    /// One SO per container shape (7 total: Verre, Bouteille, Coco, etc.).
    /// </summary>
    [CreateAssetMenu(fileName = "NewContainer", menuName = "MamieCuisine/Container Grid Data")]
    public class SO_ContainerGridData : ScriptableObject
    {
        [Tooltip("Display name (e.g. 'Verre classique')")]
        public string containerName;

        [Tooltip("Visual sprite for the container outline")]
        public Sprite containerSprite;

        [Tooltip("Liquid fill sprite (will be masked)")]
        public Sprite liquidSprite;

        [Tooltip("Max columns in the bounding rect")]
        public int maxCols;

        [Tooltip("Number of rows")]
        public int maxRows;

        [Tooltip("Per-row definition: which columns are active")]
        public RowDefinition[] rows;

        [Tooltip("Which row spawns new tiles (topmost active row)")]
        public int spawnRow;

        [System.Serializable]
        public struct RowDefinition
        {
            [Tooltip("Number of active cells in this row")]
            public int cellCount;
            [Tooltip("Column offset from left edge (for centering)")]
            public int startCol;
        }

        /// <summary>
        /// Total active cells across all rows.
        /// </summary>
        public int TotalCells
        {
            get
            {
                int total = 0;
                foreach (var row in rows) total += row.cellCount;
                return total;
            }
        }

        /// <summary>
        /// Returns true if (col, row) is an active cell in this container.
        /// </summary>
        public bool IsCellActive(int col, int row)
        {
            if (row < 0 || row >= rows.Length) return false;
            var r = rows[row];
            return col >= r.startCol && col < r.startCol + r.cellCount;
        }
    }
}
```

#### SO_BeverageData.cs

```csharp
namespace MamieCuisine.Data
{
    /// <summary>
    /// Data for a specific beverage. One SO per unique beverage recipe.
    /// Referenced by SO_LevelConfig for each level's beverage stage.
    /// </summary>
    [CreateAssetMenu(fileName = "NewBeverage", menuName = "MamieCuisine/Beverage Data")]
    public class SO_BeverageData : ScriptableObject
    {
        [Header("Identity")]
        public string beverageName;         // "Bissap"
        public bool isHot;                  // false = cold (Glaçon), true = hot (Souffle)
        public Color liquidColor;           // Liquid visual color

        [Header("Container")]
        public SO_ContainerGridData container;

        [Header("Recipe — Ingredients to match")]
        public BeverageIngredient[] ingredients;

        [Header("Power-up")]
        [Tooltip("Spawn weight for Glaçon (cold) or Souffle (hot). Lower = rarer.")]
        public float powerUpSpawnWeight = 0.15f;

        [Header("Fillers")]
        public BeverageTileType[] fillerTypes;
        public float fillerSpawnWeight = 0f;  // 0 = no fillers

        [Header("Faucet")]
        public float faucetBaseSpeed = 1f;        // rows/second at start
        public float faucetAcceleration = 0.02f;  // increase per second
        public float faucetMaxSpeed = 3f;

        [Header("Mamie Dialogues")]
        public string mamieIntroDialogue;
        public string mamieVictoryDialogue;
        public string mamieDefeatDialogue;

        [System.Serializable]
        public struct BeverageIngredient
        {
            public BeverageTileType tileType;
            public int targetCount;         // e.g. 12
            public float spawnWeight;       // probability (higher = more frequent)
        }
    }
}
```

#### BeverageGameManager.cs

```csharp
namespace MamieCuisine.Gameplay.Beverage
{
    /// <summary>
    /// Orchestrates the Beverage stage. Replaces MamieChallenge logic.
    ///
    /// Lifecycle:
    /// 1. Receives StageStartedEvent with StageType="Beverage"
    /// 2. Loads SO_BeverageData for current level
    /// 3. Builds shaped grid via BeverageGridAdapter
    /// 4. Starts faucet + recipe tracking
    /// 5. On recipe complete → publish StageEndedEvent(success)
    /// 6. On overflow → publish StageEndedEvent(fail)
    /// </summary>
    public class BeverageGameManager : MonoBehaviour
    {
        // Dependencies (injected or found)
        private FaucetController _faucet;
        private LiquidLevelManager _liquidLevel;
        private RecipeTracker _recipeTracker;
        private IceCubeEffect _iceCubeEffect;
        private BeverageScoringManager _scoring;

        // Data
        private SO_BeverageData _currentBeverage;
        private SO_ContainerGridData _currentContainer;

        // Grid (reuses existing GridData but with null cells for inactive positions)
        private GridData _gridData;

        // State
        private bool _isActive;
        private float _elapsedTime;

        // --- Key methods ---
        // void OnStageStarted(StageStartedEvent evt)
        //   → if evt.StageType == "Beverage": Initialize()
        // void Initialize()
        //   → load data, build grid, start faucet, init recipe tracker
        // void Update()
        //   → if _isActive: update faucet, check overflow, check recipe complete
        // void OnMatchDetected(MatchDetectedEvent evt)
        //   → update recipe tracker, apply liquid drop, check ice cube effects
        // void EndStage(bool success, int stars)
        //   → _isActive = false, publish StageEndedEvent
    }
}
```

#### BeverageGridAdapter.cs

```csharp
namespace MamieCuisine.Gameplay.Beverage
{
    /// <summary>
    /// Adapts the existing rectangular GridData to work with non-rectangular
    /// container shapes. Marks cells outside the container as permanently inactive.
    ///
    /// Integration:
    /// - Creates GridData(maxCols, maxRows)
    /// - For each cell not in SO_ContainerGridData.IsCellActive → set to null/inactive
    /// - MatchDetector, GravitySystem skip null cells
    /// - GridView only renders active cells
    /// </summary>
    public static class BeverageGridAdapter
    {
        /// <summary>
        /// Creates a GridData sized to the container's bounding box,
        /// with inactive cells marked for positions outside the container shape.
        /// </summary>
        public static GridData CreateShapedGrid(SO_ContainerGridData container)
        {
            var grid = new GridData(container.maxCols, container.maxRows);
            // Mark inactive cells — requires GridData modification (see below)
            for (int c = 0; c < container.maxCols; c++)
            {
                for (int r = 0; r < container.maxRows; r++)
                {
                    if (!container.IsCellActive(c, r))
                    {
                        grid.SetCellInactive(c, r); // NEW method on GridData
                    }
                }
            }
            return grid;
        }
    }
}
```

#### FaucetController.cs

```csharp
namespace MamieCuisine.Gameplay.Beverage
{
    /// <summary>
    /// Controls faucet behavior: liquid rise speed, acceleration, freeze mechanic.
    /// Publishes liquid level changes via LiquidLevelManager.
    ///
    /// The faucet continuously increases the liquid level.
    /// Speed accelerates over time (faucetBaseSpeed + elapsedTime * faucetAcceleration).
    /// Can be frozen (by ice cube match-4+) for a duration.
    /// </summary>
    public class FaucetController
    {
        private float _baseSpeed;
        private float _acceleration;
        private float _maxSpeed;
        private float _freezeTimer;
        private bool _isFrozen;

        // float GetCurrentSpeed(float elapsedTime)
        // void Freeze(float duration)
        // void Update(float deltaTime, float elapsedTime, LiquidLevelManager liquidLevel)
        // bool IsFrozen { get; }
    }
}
```

#### LiquidLevelManager.cs

```csharp
namespace MamieCuisine.Gameplay.Beverage
{
    /// <summary>
    /// Tracks liquid level as a float (0.0 = empty, 1.0 = full/overflow).
    /// Converts level to the row index that is "submerged".
    ///
    /// Tiles at or below the submerged row become non-interactive (tinted, non-swappable).
    /// Publishes LiquidLevelChangedEvent on every change.
    /// </summary>
    public class LiquidLevelManager
    {
        private float _currentLevel;   // 0.0 to 1.0
        private int _totalRows;

        // float CurrentLevel { get; }
        // int SubmergedRowCount { get; } → Mathf.FloorToInt(_currentLevel * _totalRows)
        // void RaiseLevel(float amount)  → from faucet
        // void LowerLevel(float amount)  → from match
        // bool IsOverflowing { get; }    → _currentLevel >= 1.0
        // float NormalizedLevel { get; } → for UI
    }
}
```

#### RecipeTracker.cs

```csharp
namespace MamieCuisine.Gameplay.Beverage
{
    /// <summary>
    /// Tracks progress toward completing the beverage recipe.
    /// Each ingredient has a target count and a current count.
    /// Recipe is complete when ALL ingredients reach their target.
    ///
    /// Publishes RecipeProgressEvent on each ingredient match.
    /// </summary>
    public class RecipeTracker
    {
        // Dictionary<BeverageTileType, (int current, int target)> _ingredients;
        // void Initialize(SO_BeverageData.BeverageIngredient[] ingredients)
        // void OnIngredientMatched(BeverageTileType type, int count)
        // bool IsRecipeComplete { get; }
        // float GetProgress(BeverageTileType type) → current/target (0.0-1.0)
        // float GetOverallProgress() → sum(current)/sum(target)
    }
}
```

#### IceCubeEffect.cs

```csharp
namespace MamieCuisine.Gameplay.Beverage
{
    /// <summary>
    /// Handles Glaçon/Souffle power-up effects:
    /// - Match-3: strong liquid level drop (1 full row)
    /// - Match-4+: freeze faucet for 3 seconds
    /// - Combo with Elan: freeze 5s
    /// - Combo with Explosion: drop 2 rows
    /// - Combo with Tornade: freeze 8s + destroy all fillers
    /// </summary>
    public class IceCubeEffect
    {
        // void OnIceCubeMatched(int matchCount, LiquidLevelManager liquid, FaucetController faucet)
        // void OnSpecialCombo(string specialType, LiquidLevelManager liquid, FaucetController faucet)
    }
}
```

#### BeverageScoringManager.cs

```csharp
namespace MamieCuisine.Gameplay.Beverage
{
    /// <summary>
    /// Calculates score for the Beverage stage.
    /// Score = sum of match points + recipe completion bonus.
    /// Stars based on liquid level at completion.
    ///
    /// Bonus on global score:
    /// - 0 stars (fail/skip): +0%
    /// - 1 star: +10%
    /// - 2 stars: +20%
    /// - 3 stars: +35%
    /// </summary>
    public class BeverageScoringManager
    {
        // int CalculateMatchScore(int matchCount, int cascadeDepth)
        // int CalculateStars(float liquidLevel) → 1/2/3 based on <100%/<60%/<40%
        // float GetBonusMultiplier(int stars) → 0.10/0.20/0.35
    }
}
```

---

## Modifications des Fichiers Existants

> **IMPORTANT** : Chaque modification est décrite avec le fichier exact, la ligne/section à modifier, et le code attendu.

### 1. `GameState.cs` — Renommer MamieChallenge → Beverage

**Fichier** : `Assets/_Project/Scripts/Core/GameState.cs`

**Action** : Renommer `MamieChallenge = 5` en `Beverage = 5`

```csharp
// AVANT (ligne 50) :
MamieChallenge = 5,

// APRÈS :
/// <summary>
/// Beverage stage gameplay. Match-3 in shaped container with rising liquid.
/// Replaces the former MamieChallenge stage.
/// Transitions to: Results.
/// </summary>
Beverage = 5,
```

**Mettre à jour les commentaires** : ligne 8, remplacer `MamieChallenge` par `Beverage` dans le flow diagram.

### 2. `GameManager.cs` — Mettre à jour toutes les références

**Fichier** : `Assets/_Project/Scripts/Core/GameManager.cs`

**Actions** (rechercher/remplacer `MamieChallenge` → `Beverage`) :

| Ligne | Avant | Après |
|-------|-------|-------|
| 50 | `_currentState == GameState.MamieChallenge` | `_currentState == GameState.Beverage` |
| 200 | `from == GameState.MamieChallenge` | `from == GameState.Beverage` |
| 208 | `to == GameState.MamieChallenge` | `to == GameState.Beverage` |
| 223 | `to == GameState.MamieChallenge` | `to == GameState.Beverage` |
| 234-236 | `case GameState.MamieChallenge:` | `case GameState.Beverage:` |
| 267 | `case GameState.MamieChallenge:` | `case GameState.Beverage:` |

### 3. `GameEvents.cs` — Ajouter les events Beverage + renommer StageType

**Fichier** : `Assets/_Project/Scripts/Core/GameEvents.cs`

**Action A** — Mettre à jour les commentaires des events existants :
- `StageStartedEvent` (ligne 385) : changer `"MamieChallenge"` → `"Beverage"`
- `StageEndedEvent` (ligne 398) : changer `"MamieChallenge"` → `"Beverage"`
- `LevelFailedEvent` (ligne 194) : changer `"MamieChallenge"` → `"Beverage"`

**Action B** — Ajouter une nouvelle région `#region Beverage Events` avant `#region UI Events` :

```csharp
#region Beverage Events

/// <summary>
/// Fired when the liquid level changes in the Beverage stage.
/// Published by: LiquidLevelManager
/// Consumed by: BeverageHudUI (liquid visual), BeverageGameManager (overflow check).
/// </summary>
public struct LiquidLevelChangedEvent
{
    /// <summary>Current liquid level (0.0 = empty, 1.0 = overflow).</summary>
    public float CurrentLevel;
    /// <summary>Number of rows currently submerged.</summary>
    public int SubmergedRows;
    /// <summary>Total rows in the container.</summary>
    public int TotalRows;
}

/// <summary>
/// Fired when a beverage recipe ingredient is matched.
/// Published by: RecipeTracker
/// Consumed by: BeverageHudUI (counter update), BeverageScoringManager.
/// </summary>
public struct RecipeProgressEvent
{
    /// <summary>Name of the ingredient matched.</summary>
    public string IngredientName;
    /// <summary>Current count for this ingredient.</summary>
    public int CurrentCount;
    /// <summary>Target count for this ingredient.</summary>
    public int TargetCount;
    /// <summary>Overall recipe progress (0.0 to 1.0).</summary>
    public float OverallProgress;
}

/// <summary>
/// Fired when the faucet freezes or unfreezes.
/// Published by: FaucetController
/// Consumed by: FaucetUI (freeze animation), AudioManager (freeze SFX).
/// </summary>
public struct FaucetFrozenEvent
{
    /// <summary>True = faucet just froze, False = faucet resumed.</summary>
    public bool IsFrozen;
    /// <summary>Duration of the freeze in seconds (only valid when IsFrozen=true).</summary>
    public float Duration;
}

/// <summary>
/// Fired when the beverage recipe is fully completed.
/// Published by: RecipeTracker
/// Consumed by: BeverageGameManager (end stage), AudioManager (victory jingle).
/// </summary>
public struct BeverageRecipeCompleteEvent
{
    /// <summary>Name of the completed beverage.</summary>
    public string BeverageName;
    /// <summary>Liquid level at time of completion (for star calculation).</summary>
    public float LiquidLevelAtCompletion;
}

#endregion
```

### 4. `GameConstants.cs` — Ajouter constantes Beverage, nettoyer Mamie Challenge

**Fichier** : `Assets/_Project/Scripts/Utils/GameConstants.cs`

**Action A** — Renommer la région `#region Mamie Challenge` en `#region Beverage Stage` et remplacer son contenu :

```csharp
#region Beverage Stage

// --- Liquid & Faucet ---

/// <summary>Liquid level drop per standard match-3 (normalized, 0-1 scale).</summary>
public const float BEVERAGE_LIQUID_DROP_PER_MATCH = 0.05f;

/// <summary>Liquid level drop for Glaçon/Souffle match-3 (1 full row worth).</summary>
public const float BEVERAGE_LIQUID_DROP_ICECUBE = 0.15f;

/// <summary>Duration of faucet freeze on Glaçon match-4+ (seconds).</summary>
public const float BEVERAGE_FREEZE_DURATION = 3f;

/// <summary>Duration of faucet freeze on Élan + Glaçon combo.</summary>
public const float BEVERAGE_FREEZE_ELAN_COMBO = 5f;

/// <summary>Duration of faucet freeze on Tornade + Glaçon combo.</summary>
public const float BEVERAGE_FREEZE_TORNADE_COMBO = 8f;

/// <summary>Liquid drop for Explosion + Glaçon combo (2 rows).</summary>
public const float BEVERAGE_LIQUID_DROP_EXPLOSION_COMBO = 0.30f;

// --- Faucet speeds (rows/second, normalized) ---

/// <summary>Faucet base speed: very slow (levels 1-5).</summary>
public const float FAUCET_SPEED_VERY_SLOW = 0.008f;

/// <summary>Faucet base speed: slow (levels 6-10).</summary>
public const float FAUCET_SPEED_SLOW = 0.012f;

/// <summary>Faucet base speed: medium (levels 11-25).</summary>
public const float FAUCET_SPEED_MEDIUM = 0.018f;

/// <summary>Faucet base speed: fast (levels 26-40).</summary>
public const float FAUCET_SPEED_FAST = 0.025f;

/// <summary>Faucet base speed: very fast (levels 41-50).</summary>
public const float FAUCET_SPEED_VERY_FAST = 0.035f;

// --- Scoring ---

/// <summary>Points for a match-3 in Beverage stage.</summary>
public const int BEVERAGE_MATCH_3_SCORE = 10;

/// <summary>Points for a match-4 in Beverage stage.</summary>
public const int BEVERAGE_MATCH_4_SCORE = 25;

/// <summary>Points for a match-5 in Beverage stage.</summary>
public const int BEVERAGE_MATCH_5_SCORE = 50;

/// <summary>Bonus points for matching Glaçon/Souffle.</summary>
public const int BEVERAGE_ICECUBE_BONUS = 15;

/// <summary>Points for completing the recipe.</summary>
public const int BEVERAGE_RECIPE_COMPLETE_BONUS = 200;

/// <summary>Cascade score multiplier per cascade step.</summary>
public const float BEVERAGE_CASCADE_MULTIPLIER = 1.5f;

// --- Stars ---

/// <summary>Star 2 threshold: liquid must be below this level (60%).</summary>
public const float BEVERAGE_STAR_2_LIQUID_THRESHOLD = 0.60f;

/// <summary>Star 3 threshold: liquid must be below this level (40%).</summary>
public const float BEVERAGE_STAR_3_LIQUID_THRESHOLD = 0.40f;

// --- Bonus on global score ---

/// <summary>Global score bonus for 1-star beverage.</summary>
public const float BEVERAGE_BONUS_1_STAR = 0.10f;

/// <summary>Global score bonus for 2-star beverage.</summary>
public const float BEVERAGE_BONUS_2_STAR = 0.20f;

/// <summary>Global score bonus for 3-star beverage.</summary>
public const float BEVERAGE_BONUS_3_STAR = 0.35f;

/// <summary>Global score bonus for failed/skipped beverage.</summary>
public const float BEVERAGE_BONUS_FAIL = 0.05f;

// --- Ice/Souffle spawn weights ---

/// <summary>Glaçon spawn weight for easy levels (1 in 5).</summary>
public const float ICECUBE_SPAWN_EASY = 0.20f;

/// <summary>Glaçon spawn weight for normal levels (1 in 7).</summary>
public const float ICECUBE_SPAWN_NORMAL = 0.14f;

/// <summary>Glaçon spawn weight for hard levels (1 in 9).</summary>
public const float ICECUBE_SPAWN_HARD = 0.11f;

/// <summary>Glaçon spawn weight for expert levels (1 in 12).</summary>
public const float ICECUBE_SPAWN_EXPERT = 0.08f;

#endregion
```

**Action B** — Mettre à jour les références dans `#region Scoring` :
- Ligne 181 : garder `MAMIE_SCORE_MULTIPLIER` **ET** ajouter un alias `BEVERAGE_SCORE_MULTIPLIER = MAMIE_SCORE_MULTIPLIER` pour la transition.

**Action C** — Mettre à jour `#region Currency and Economy` :
- Ligne 257 : renommer `CAURIS_MAMIE_BONUS` → `CAURIS_BEVERAGE_BONUS` (garder même valeur 150).

### 5. `GridData.cs` — Ajouter support cellules inactives

**Fichier** : `Assets/_Project/Scripts/Gameplay/GridData.cs`

**Action** : Ajouter un tableau `_activeMask` et les méthodes associées :

```csharp
// Nouveau champ (après _cells)
private readonly bool[,] _activeMask; // true = active cell, false = inactive (outside container)

// Dans le constructeur, initialiser tout à true :
_activeMask = new bool[cols, rows];
for (int c = 0; c < cols; c++)
    for (int r = 0; r < rows; r++)
        _activeMask[c, r] = true;

// Nouvelles méthodes :

/// <summary>
/// Marks a cell as inactive (outside container shape). Inactive cells
/// cannot hold tiles and are skipped by gravity/match systems.
/// </summary>
public void SetCellInactive(int col, int row)
{
    if (IsValidPosition(col, row))
        _activeMask[col, row] = false;
}

/// <summary>
/// Returns true if the cell is active (can hold tiles).
/// </summary>
public bool IsCellActive(int col, int row)
{
    return IsValidPosition(col, row) && _activeMask[col, row];
}

/// <summary>
/// Returns true if the cell is active (can hold tiles).
/// </summary>
public bool IsCellActive(Vector2Int pos)
{
    return IsCellActive(pos.x, pos.y);
}
```

**Modifier `GetCell`** pour retourner null si la cellule est inactive :
```csharp
public GridCell GetCell(int col, int row)
{
    if (!IsValidPosition(col, row)) { /* ... warning ... */ return null; }
    if (!_activeMask[col, row]) return null;  // ← AJOUTER
    return _cells[col, row];
}
```

### 6. `GravitySystem.cs` — Support colonnes variables

**Fichier** : `Assets/_Project/Scripts/Gameplay/GravitySystem.cs`

**Action** : Modifier `ApplyGravity()` et `HasEmptyCells()` pour vérifier `_gridData.IsCellActive(c, r)` :

```csharp
// Dans HasEmptyCells() — ajouter check :
if (_gridData.IsCellActive(c, r) && _gridData.GetCell(c, r).IsEmpty)
    return true;

// Dans ApplyGravity() — le for interne :
for (int r = 0; r < _gridData.Rows; r++)
{
    if (!_gridData.IsCellActive(c, r)) continue;  // ← AJOUTER (skip inactive)
    var cell = _gridData.GetCell(c, r);
    if (cell == null || cell.IsEmpty) continue;
    // ... rest of gravity logic
}

// Dans le spawn section — ajouter check :
for (int r = _gridData.Rows - 1; r >= 0; r--)
{
    if (!_gridData.IsCellActive(c, r)) continue;  // ← AJOUTER
    if (!_gridData.GetCell(c, r).IsEmpty) break;
    emptyCount++;
}
```

### 7. `GridGenerator.cs` — Support grilles non-rectangulaires

**Fichier** : `Assets/_Project/Scripts/Gameplay/GridGenerator.cs`

**Action** : Modifier `FillGrid()` pour vérifier les cellules actives :

```csharp
public static void FillGrid(GridData grid, int numTileTypes)
{
    for (int c = 0; c < grid.Cols; c++)
    {
        for (int r = 0; r < grid.Rows; r++)
        {
            if (!grid.IsCellActive(c, r)) continue;  // ← AJOUTER
            var type = TileTypeHelper.GetRandomIngredient(numTileTypes);
            var tile = new Tile(type, new Vector2Int(c, r));
            grid.SetTile(c, r, tile);
        }
    }
}
```

### 8. `TileType.cs` — Ajouter types Beverage dans les helpers

**Fichier** : `Assets/_Project/Scripts/Gameplay/TileType.cs`

**Action** : Ajouter Glaçon et Souffle au TileType enum (pour compatibility avec le système de match existant) :

```csharp
// Ajouter après Explosion = 22 :

// Beverage-specific tiles
Glacon = 100,
Souffle = 101,
BeverageIngredient1 = 102,  // Generic slots filled by SO_BeverageData
BeverageIngredient2 = 103,
BeverageIngredient3 = 104,
BeverageIngredient4 = 105,
BeverageIngredient5 = 106,
BeverageFiller1 = 130,
BeverageFiller2 = 131,
```

**Ajouter dans TileTypeHelper** :
```csharp
public static bool IsBeverageTile(TileType type)
{
    int v = (int)type;
    return v >= 100;
}

public static bool IsIceCube(TileType type)
{
    return type == TileType.Glacon || type == TileType.Souffle;
}

public static bool IsBeverageFiller(TileType type)
{
    int v = (int)type;
    return v >= 130 && v <= 139;
}
```

### 9. Assembly Definition — Nouveau asmdef pour Beverage

**Fichier à créer** : `Assets/_Project/Scripts/Gameplay/Beverage/MamieCuisine.Gameplay.Beverage.asmdef`

```json
{
    "name": "MamieCuisine.Gameplay.Beverage",
    "rootNamespace": "MamieCuisine.Gameplay.Beverage",
    "references": [
        "MamieCuisine.Core",
        "MamieCuisine.Gameplay",
        "MamieCuisine.Data",
        "MamieCuisine.Utils",
        "MamieCuisine.UI"
    ],
    "includePlatforms": [],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": false,
    "precompiledReferences": [],
    "autoReferenced": true,
    "defineConstraints": [],
    "versionDefines": [],
    "noEngineReferences": false
}
```

### Résumé des modifications existantes

| Fichier | Type de modification | Impact |
|---------|---------------------|--------|
| `GameState.cs` | Renommer enum value | Faible — compilation directe |
| `GameManager.cs` | Renommer 6 références | Faible — search/replace |
| `GameEvents.cs` | Renommer commentaires + ajouter 4 events | Moyen — nouveau code |
| `GameConstants.cs` | Remplacer région + ajouter constantes | Moyen — nouveau code |
| `GridData.cs` | Ajouter `_activeMask` + 3 méthodes | Moyen — modification structurelle |
| `GravitySystem.cs` | Ajouter 3 checks `IsCellActive` | Faible — petites insertions |
| `GridGenerator.cs` | Ajouter 1 check `IsCellActive` | Faible — 1 ligne |
| `TileType.cs` | Ajouter enum values + helpers | Moyen — extension |

---

## Tests

> **Convention** : NUnit + `[TestFixture]` pour EditMode, Unity Test Framework pour PlayMode.
> **Namespace** : `MamieCuisine.Tests.EditMode` et `MamieCuisine.Tests.PlayMode`
> **Pattern** : `[Test] Method_Condition_Expected()` (Arrange/Act/Assert)

### Mise à jour asmdef Tests

**Fichier** : `Assets/Tests/EditMode/MamieCuisine.Tests.EditMode.asmdef`

Ajouter la référence :
```json
"references": [
    "MamieCuisine.Core",
    "MamieCuisine.Utils",
    "MamieCuisine.Gameplay",
    "MamieCuisine.Gameplay.Beverage",  // ← AJOUTER
    "MamieCuisine.Data",               // ← AJOUTER
    "UnityEngine.TestRunner",
    "UnityEditor.TestRunner"
]
```

### Tests EditMode (unitaires, sans MonoBehaviour)

#### Fichier : `Assets/Tests/EditMode/BeverageGridTests.cs`

```
[TestFixture] BeverageGridTests

Tests :
1. GridData_SetCellInactive_GetCellReturnsNull()
   - Crée GridData(7,8), SetCellInactive(0,0), vérifie GetCell(0,0) == null

2. GridData_IsCellActive_ReturnsTrueByDefault()
   - Crée GridData(5,5), vérifie IsCellActive(2,2) == true

3. GridData_IsCellActive_ReturnsFalseAfterSetInactive()
   - Crée GridData(5,5), SetCellInactive(2,2), vérifie IsCellActive(2,2) == false

4. GridData_SetTile_OnInactiveCell_DoesNothing()
   - SetCellInactive(0,0), SetTile(0,0, tile), GetTile(0,0) == null

5. GridData_CountNonEmptyCells_ExcludesInactiveCells()
   - Crée 4x4 grid, désactive 4 cellules, remplit le reste, vérifie count == 12

6. BeverageGridAdapter_CreateShapedGrid_VerreClassique_Has30ActiveCells()
   - Crée SO mock avec forme Verre (30 cases), vérifie TotalCells == 30

7. BeverageGridAdapter_CreateShapedGrid_InactiveCellsAreNull()
   - Crée shaped grid, vérifie qu'une cellule hors forme retourne null

8. GridGenerator_FillGrid_SkipsInactiveCells()
   - Crée grid avec cellules inactives, FillGrid(), vérifie que les inactives restent vides

9. GravitySystem_HasEmptyCells_IgnoresInactiveCells()
   - Grid avec inactives vides + actives pleines → HasEmptyCells == false
```

#### Fichier : `Assets/Tests/EditMode/RecipeTrackerTests.cs`

```
[TestFixture] RecipeTrackerTests

Tests :
1. Initialize_SetsAllCountersToZero()
   - Crée RecipeTracker avec 3 ingrédients, vérifie tous les counts == 0

2. OnIngredientMatched_IncreasesCount()
   - Matche 3 Hibiscus, vérifie count == 3

3. OnIngredientMatched_DoesNotExceedTarget()
   - Target = 10, matche 15 fois, vérifie count == 10 (capped)

4. IsRecipeComplete_ReturnsFalse_WhenNotAllTargetsMet()
   - 2 ingrédients sur 3 complétés → false

5. IsRecipeComplete_ReturnsTrue_WhenAllTargetsMet()
   - Tous les ingrédients au target → true

6. GetProgress_ReturnsCorrectRatio()
   - Target 12, current 6 → 0.5f

7. GetOverallProgress_CalculatesCorrectly()
   - 3 ingrédients, chacun à 50% → overall == 0.5f

8. OnIngredientMatched_UnknownType_IsIgnored()
   - Matche un type non dans la recette → aucune erreur, counts inchangés
```

#### Fichier : `Assets/Tests/EditMode/FaucetControllerTests.cs`

```
[TestFixture] FaucetControllerTests

Tests :
1. GetCurrentSpeed_AtStart_ReturnsBaseSpeed()
   - elapsedTime = 0, speed == baseSpeed

2. GetCurrentSpeed_Accelerates_OverTime()
   - elapsedTime = 10s, speed == baseSpeed + 10 * acceleration

3. GetCurrentSpeed_CapsAtMaxSpeed()
   - elapsedTime very large → speed == maxSpeed

4. Freeze_SetsIsFrozenTrue()
   - Freeze(3f), vérifie IsFrozen == true

5. Freeze_SpeedIsZero_WhileFrozen()
   - Freeze(3f), GetCurrentSpeed pendant freeze == 0

6. Freeze_Expires_AfterDuration()
   - Freeze(3f), avance 3.1s → IsFrozen == false

7. Freeze_MultipleFreezes_UsesLongest()
   - Freeze(3f), puis Freeze(5f) → dure 5s total (ou remaining max)
```

#### Fichier : `Assets/Tests/EditMode/LiquidLevelTests.cs`

```
[TestFixture] LiquidLevelTests

Tests :
1. Initial_LevelIsZero()
   - New LiquidLevelManager(8 rows) → CurrentLevel == 0

2. RaiseLevel_IncreasesLevel()
   - RaiseLevel(0.1f) → CurrentLevel == 0.1f

3. LowerLevel_DecreasesLevel()
   - Set to 0.5f, LowerLevel(0.2f) → CurrentLevel == 0.3f

4. LowerLevel_DoesNotGoBelowZero()
   - Set to 0.1f, LowerLevel(0.5f) → CurrentLevel == 0f

5. IsOverflowing_TrueAtOne()
   - RaiseLevel to 1.0f → IsOverflowing == true

6. SubmergedRowCount_CalculatesCorrectly()
   - 8 rows, level = 0.5f → SubmergedRowCount == 4

7. SubmergedRowCount_ZeroWhenEmpty()
   - level = 0 → SubmergedRowCount == 0

8. RaiseLevel_ClampsAtOne()
   - RaiseLevel(1.5f) → CurrentLevel == 1.0f
```

#### Fichier : `Assets/Tests/EditMode/BeverageScoringTests.cs`

```
[TestFixture] BeverageScoringTests

Tests :
1. CalculateMatchScore_Match3_Returns10()
2. CalculateMatchScore_Match4_Returns25()
3. CalculateMatchScore_Match5_Returns50()
4. CalculateMatchScore_WithCascade_AppliesMultiplier()
   - Match3 at cascade depth 2 → 10 * 1.5^2 = 22

5. CalculateStars_LiquidBelow40_Returns3()
6. CalculateStars_LiquidBelow60_Returns2()
7. CalculateStars_LiquidAbove60_Returns1()
8. CalculateStars_Overflow_Returns0()

9. GetBonusMultiplier_1Star_Returns010()
10. GetBonusMultiplier_2Stars_Returns020()
11. GetBonusMultiplier_3Stars_Returns035()
12. GetBonusMultiplier_0Stars_Returns005()
```

#### Fichier : `Assets/Tests/EditMode/IceCubeEffectTests.cs`

```
[TestFixture] IceCubeEffectTests

Tests :
1. Match3_DropsLiquidBy015()
   - OnIceCubeMatched(3, ...) → liquid dropped by BEVERAGE_LIQUID_DROP_ICECUBE

2. Match4_FreezesFaucet3Seconds()
   - OnIceCubeMatched(4, ...) → faucet.Freeze(3f) called

3. Match5_FreezesFaucet3Seconds()
   - Same as match4

4. ElanCombo_FreezesFaucet5Seconds()
   - OnSpecialCombo("Elan", ...) → faucet.Freeze(5f)

5. ExplosionCombo_Drops2Rows()
   - OnSpecialCombo("Explosion", ...) → liquid dropped by 0.30f

6. TornadeCombo_FreezesFaucet8Seconds()
   - OnSpecialCombo("Tornade", ...) → faucet.Freeze(8f)
```

#### Fichier : `Assets/Tests/EditMode/TileTypeHelperBeverageTests.cs`

```
[TestFixture] TileTypeHelperBeverageTests

Tests :
1. IsBeverageTile_ReturnsTrue_ForGlacon()
2. IsBeverageTile_ReturnsTrue_ForBeverageIngredient()
3. IsBeverageTile_ReturnsFalse_ForKitchenIngredient()
4. IsIceCube_ReturnsTrue_ForGlacon()
5. IsIceCube_ReturnsTrue_ForSouffle()
6. IsIceCube_ReturnsFalse_ForOtherTypes()
7. IsBeverageFiller_ReturnsTrue_ForBeverageFillers()
8. IsBeverageFiller_ReturnsFalse_ForKitchenFillers()
```

#### Fichier : `Assets/Tests/EditMode/GameStateTransitionTests.cs` (mettre à jour l'existant)

```
Tests à ajouter :
1. KitchenToBeverage_IsValidTransition()
   - Kitchen → Loading → Beverage est valide

2. BeverageToResults_IsValidTransition()
   - Beverage → Results est valide (via Loading)

3. BeverageToPaused_IsValidTransition()
   - Beverage → Paused est valide

4. PausedToBeverage_IsValidTransition()
   - Paused → Beverage est valide (resume)

5. IsPlaying_TrueInBeverageState()
   - GameManager en état Beverage → IsPlaying == true

6. MarketToBeverage_IsInvalidTransition()
   - Direct Market → Beverage est invalide (doit passer par Loading)
```

### Tests PlayMode (intégration, avec MonoBehaviour)

#### Fichier : `Assets/Tests/PlayMode/BeverageFlowTests.cs`

```
[TestFixture] BeverageFlowTests

Tests (coroutines avec [UnityTest]) :

1. BeverageStage_PublishesStageStartedEvent_WithBeverageType()
   - Simule transition vers Beverage, vérifie StageStartedEvent.StageType == "Beverage"

2. BeverageStage_OnRecipeComplete_PublishesStageEndedEvent_WithSuccess()
   - Simule tous les matchs pour compléter la recette
   - Vérifie StageEndedEvent { IsSuccess = true }

3. BeverageStage_OnOverflow_PublishesStageEndedEvent_WithFailure()
   - Laisse le faucet couler sans matcher → overflow
   - Vérifie StageEndedEvent { IsSuccess = false }

4. BeverageStage_SubmergedTiles_AreNotSwappable()
   - Monte le liquide au-dessus de row 2
   - Tente un swap sur row 1 → swap refusé

5. BeverageStage_FaucetFreeze_StopsLiquidRise()
   - Match 4 glaçons → faucet frozen
   - Vérifie que le niveau ne monte pas pendant 3s

6. BeverageStage_CompleteFlow_Kitchen_To_Beverage_To_Results()
   - Full flow: Kitchen StageEnded → Loading → Beverage StageStarted
   - Complete recipe → Beverage StageEnded → Results

7. BeverageStage_ShapedGrid_HasCorrectActiveCellCount()
   - Load Verre container → grid has exactly 30 active cells

8. BeverageStage_Score_AppliesBonusToGlobalScore()
   - Complete beverage with 2 stars → global score increased by 20%
```

#### Fichier : `Assets/Tests/PlayMode/BeverageUITests.cs`

```
[TestFixture] BeverageUITests

Tests :
1. BeverageHudUI_DisplaysRecipeCounters_ForAllIngredients()
   - Charge un niveau avec 4 ingrédients → 4 compteurs affichés

2. BeverageHudUI_UpdatesCounter_OnRecipeProgressEvent()
   - Publie RecipeProgressEvent → compteur UI mis à jour

3. LiquidFillUI_RisesVisually_OnLiquidLevelChangedEvent()
   - Publie LiquidLevelChangedEvent(0.5) → liquid sprite Y position monte

4. FaucetUI_ShowsFreezeAnimation_OnFaucetFrozenEvent()
   - Publie FaucetFrozenEvent(true) → freeze visual actif

5. BeverageRecapUI_ShowsCorrectStars()
   - Stage ends with 2 stars → recap shows 2 stars
```

### Résumé des tests

| Fichier | Type | Tests | Ce qui est testé |
|---------|------|-------|------------------|
| `BeverageGridTests.cs` | EditMode | 9 | Grille non-rect, cellules inactives |
| `RecipeTrackerTests.cs` | EditMode | 8 | Compteurs recette, complétion |
| `FaucetControllerTests.cs` | EditMode | 7 | Vitesse, accélération, gel |
| `LiquidLevelTests.cs` | EditMode | 8 | Niveau liquide, submersion |
| `BeverageScoringTests.cs` | EditMode | 12 | Score, étoiles, bonus |
| `IceCubeEffectTests.cs` | EditMode | 6 | Power-up glaçon/souffle |
| `TileTypeHelperBeverageTests.cs` | EditMode | 8 | Helpers enum |
| `GameStateTransitionTests.cs` | EditMode | 6 | State machine Beverage |
| `BeverageFlowTests.cs` | PlayMode | 8 | Intégration gameplay |
| `BeverageUITests.cs` | PlayMode | 5 | Intégration UI |
| **TOTAL** | | **77 tests** | |

---

## Estimation de Développement

### Durée : 1 sprint (2 semaines)

| Tâche | Agent | Durée |
|-------|-------|-------|
| `SO_BeverageData` + `SO_ContainerGridData` + `BeverageTileType` | Data | 1 jour |
| `GridData` : support cellules inactives + `BeverageGridAdapter` | Gameplay | 1 jour |
| `GridGenerator` + `GravitySystem` : support grilles non-rect | Gameplay | 1 jour |
| `GameState`/`GameManager`/`GameEvents` : renommer + events | Architect | 0.5 jour |
| `GameConstants` : constantes Beverage | Architect | 0.5 jour |
| `FaucetController` + `LiquidLevelManager` | Gameplay | 1 jour |
| `RecipeTracker` + `IceCubeEffect` | Gameplay | 1 jour |
| `BeverageGameManager` (orchestrateur) | Gameplay | 1.5 jours |
| `BeverageScoringManager` | Gameplay | 0.5 jour |
| UI : `BeverageHudUI`, `FaucetUI`, `LiquidFillUI`, `BeverageRecapUI` | UI | 2 jours |
| 50 `SO_BeverageData` assets + 7 `SO_ContainerGridData` assets | Data | 1 jour |
| Tests EditMode (58 tests) | QA | 1.5 jours |
| Tests PlayMode (13 tests) + intégration | QA | 1 jour |
| Balancing + playtest | Gameplay | 1 jour |
| **TOTAL** | | **~14 jours** |

### Réutilisation du code existant (~70%)

| Système existant | Réutilisé tel quel |
|-----------------|-------------------|
| SwipeInputManager | Oui |
| MatchDetector (quand implémenté) | Oui (match-3 identiques) |
| CascadeController (quand implémenté) | Oui |
| SpecialTileFactory (quand implémenté) | Oui (Élan, Explosion, Tornade) |
| TileView (animations) | Oui |
| TilePoolManager | Oui |
| GridView | Oui |
| VoiceManager (quand implémenté) | Oui |
| AudioManager / SFXController (quand implémenté) | Oui + nouveaux SFX |

| Système existant | Étendu |
|-----------------|--------|
| GridData | + activeMask (cellules inactives) |
| GridGenerator | + skip inactive cells |
| GravitySystem | + skip inactive cells |
| TileType | + beverage tile types |
| GameConstants | + beverage constants |
| GameState | Rename MamieChallenge → Beverage |
| GameManager | Rename references |
| GameEvents | + 4 beverage events |

### Nouveau code (~30%)

| Système | Lignes estimées |
|---------|----------------|
| BeverageGameManager | ~220 |
| FaucetController | ~120 |
| LiquidLevelManager | ~100 |
| RecipeTracker | ~90 |
| IceCubeEffect | ~70 |
| BeverageScoringManager | ~80 |
| BeverageGridAdapter | ~60 |
| BeverageTileType | ~40 |
| SO_BeverageData | ~60 |
| SO_ContainerGridData | ~80 |
| UI (4 fichiers) | ~350 |
| Tests (10 fichiers, 77 tests) | ~1200 |
| **TOTAL** | **~2 470 lignes** |

### Ordre d'implémentation recommandé

```
Phase 1 — Fondations (jours 1-3)
├── 1.1 GameState rename MamieChallenge → Beverage
├── 1.2 GameManager rename references
├── 1.3 GameEvents ajouter Beverage events
├── 1.4 GameConstants ajouter Beverage constants
├── 1.5 GridData ajouter activeMask
├── 1.6 GridGenerator + GravitySystem check inactive
└── 1.7 TileType ajouter beverage types

Phase 2 — Data (jour 4)
├── 2.1 BeverageTileType enum
├── 2.2 SO_ContainerGridData + 7 assets
└── 2.3 SO_BeverageData + 50 assets (ou configs JSON)

Phase 3 — Core Gameplay (jours 5-8)
├── 3.1 BeverageGridAdapter
├── 3.2 LiquidLevelManager
├── 3.3 FaucetController
├── 3.4 RecipeTracker
├── 3.5 IceCubeEffect
├── 3.6 BeverageScoringManager
└── 3.7 BeverageGameManager (wire everything)

Phase 4 — UI (jours 9-10)
├── 4.1 BeverageHudUI
├── 4.2 FaucetUI + LiquidFillUI
└── 4.3 BeverageRecapUI

Phase 5 — Tests (jours 11-12)
├── 5.1 EditMode tests (58 tests)
└── 5.2 PlayMode tests (13 tests)

Phase 6 — Polish (jours 13-14)
├── 6.1 Balancing faucet speeds per level
├── 6.2 Playtest 10 niveaux (1, 5, 10, 15, 20, 25, 30, 35, 40, 50)
└── 6.3 Bug fixes
```
