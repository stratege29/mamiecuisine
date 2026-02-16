# Mamie Cuisine - Specifications Audio

## SFX (Sound Effects)

| Fichier | Champ | Description | Duree |
|---|---|---|---|
| SFX_Swap.wav | _sfxSwap | Son de swap/echange entre 2 tuiles | 0.2s |
| SFX_MatchFiller.wav | _sfxMatchFiller | Match 3 classique (fillers) - son leger | 0.3s |
| SFX_MatchRecipe.wav | _sfxMatchRecipe | Match recette (3 ingredients differents) - son satisfaisant | 0.5s |
| SFX_Match4Elan.wav | _sfxMatch4Elan | Match de 4 = creation d'un Elan (ligne) | 0.4s |
| SFX_Match5Tornade.wav | _sfxMatch5Tornade | Match de 5/L/T = creation d'une Tornade | 0.5s |
| SFX_ActivationElan.wav | _sfxActivationElan | Activation d'un Elan - whoosh directionnel | 0.6s |
| SFX_ActivationExplosion.wav | _sfxActivationExplosion | Activation Explosion 3x3 - boom | 0.7s |
| SFX_ActivationTornade.wav | _sfxActivationTornade | Activation Tornade - tourbillon | 0.8s |
| SFX_TornadeMega.wav | _sfxTornadeMega | Mega combo (Tornade+Tornade) - gros impact | 1.2s |
| SFX_CascadeX3.wav | _sfxCascadeX3 | Cascade combo x3 - enchainement rapide | 0.5s |
| SFX_CascadeX5Djakouadjo.wav | _sfxCascadeX5Djakouadjo | Mega cascade x5+ "Djakouadjo!" - voix + effet | 1.5s |
| SFX_CaurisCoins.wav | _sfxCaurisCoins | Gain de cauris - tintement de coquillages | 0.4s |
| SFX_StarWon.wav | _sfxStarWon | Etoile gagnee - son brillant/rewarding | 0.6s |
| SFX_FireLow.wav | _sfxFireLow | Alerte feu bas (zone tiede) - avertissement doux | 0.5s |
| SFX_FireOut.wav | _sfxFireOut | Feu eteint/critique (zone froide) - alerte urgente | 0.8s |
| SFX_MarketAmbiance.wav | _sfxMarketAmbiance | Ambiance marche africain (foule, voix, bruits) - loop | 15-30s |
| SFX_KitchenAmbiance.wav | _sfxKitchenAmbiance | Ambiance cuisine (marmite, feu, ustensiles) - loop | 15-30s |

## Musiques

| Fichier | Champ | Description | Duree | BPM |
|---|---|---|---|---|
| Music_Menu.wav | _menuMusic | Musique menu principal - calme, accueillante, afrobeat doux - loop | 60-120s | 95 |
| Music_Market.wav | _marketMusic | Musique marche - rythme moyen, ambiance joyeuse - loop | 60-120s | 110 |
| Music_KitchenLayer0.wav | _kitchenLayers[0] | Cuisine layer 0 : base minimale (percussions legeres) - loop | 30-60s | 120 |
| Music_KitchenLayer1.wav | _kitchenLayers[1] | Cuisine layer 1 : +percussions (zone Ok) - loop | 30-60s | 120 |
| Music_KitchenLayer2.wav | _kitchenLayers[2] | Cuisine layer 2 : +melodie (zone Good) - loop | 30-60s | 120 |
| Music_KitchenLayer3.wav | _kitchenLayers[3] | Cuisine layer 3 : full intensite (zone Hot) - loop | 30-60s | 120 |
| Music_MamieChallenge.wav | _mamieChallengeMusic | Defi mamie - tension/urgence, tempo rapide - loop | 60-90s | 140 |
| Music_VictoryStinger.wav | _victoryStinger | Jingle victoire - celebratoire, court | 3-5s | - |
| Music_DefeatStinger.wav | _defeatStinger | Jingle defaite - deception douce, court | 3-5s | - |

## Systeme de layers cuisine

Les 4 layers cuisine partagent le meme BPM (120) et la meme duree (45s) pour se superposer parfaitement :

- **Layer 0 (Cold)** : Kick leger beats 1&3, shaker 8ths, hihat offbeats, drone basse subtil
- **Layer 1 (Ok)** : +Congas (high/low), djembe, snare beats 2&4, bell agogo pattern
- **Layer 2 (Good)** : +Basse Cm (pattern melodique), melodie pentatonique Cm, pad accords
- **Layer 3 (Hot)** : +Kick ghost notes, 16th hihats, open hihats, snare ghosts, melodie rapide octave haute, basse drive

## Format technique

- **Format** : WAV 16-bit mono, 44100 Hz
- **Loops** : Crossfade 2s integre aux bornes pour looping seamless
- **Emplacement** : `Assets/_Project/Audio/SFX/`

## Notes de production

- Les fichiers actuels sont synthetises (prototypage). Pour la production finale, remplacer par des enregistrements/samples reels.
- `SFX_CascadeX5Djakouadjo.wav` : la voix "Djakouadjo!" doit etre enregistree separement et mixee par-dessus.
- Les ambiances (Market/Kitchen) sont concues pour boucler sans coupure audible.
