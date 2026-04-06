# Guide des Expressions Faciales — Mamie (Live2D Cubism Editor)

Ce guide détaille les valeurs de chaque paramètre pour recréer les 18 expressions de Mamie dans Live2D Cubism Editor.

---

## Comment utiliser ce guide dans Cubism Editor

1. Ouvrir `Mamie_NAN_Clean.cmo3` dans Live2D Cubism Editor
2. Aller dans le panneau **Parameters**
3. Pour chaque expression, ajuster les curseurs aux valeurs indiquées ci-dessous
4. Optionnel : créer des **Scenes** pour sauvegarder chaque pose

---

## Plages des paramètres de Mamie

| Paramètre | ID | Plage | Défaut |
|---|---|---|---|
| EyeL Open | ParamEyeLOpen | 0 → 1 | 1 |
| EyeR Open | ParamEyeROpen | 0 → 1 | 1 |
| EyeL Smile | ParamEyeLSmile | 0 → 1 | 0 |
| EyeR Smile | ParamEyeRSmile | 0 → 1 | 0 |
| Eyeball X | ParamEyeBallX | -1 → 1 | 0 |
| Eyeball Y | ParamEyeBallY | -1 → 1 | 0 |
| BrowL Y | ParamBrowLY | -1 → 1 | 0 |
| BrowR Y | ParamBrowRY | -1 → 1 | 0 |
| BrowL Angle | ParamBrowLAngle | -1 → 1 | 0 |
| BrowR Angle | ParamBrowRAngle | -1 → 1 | 0 |
| BrowL Form | ParamBrowLForm | -1 → 1 | 0 |
| BrowR Form | ParamBrowRForm | -1 → 1 | 0 |
| Mouth Form | ParamMouthForm | -1 → 1 | 0 |
| Cheek | ParamCheek | 0 → 1 | 0 |

---

## 1. Neutral (Neutre)
Expression par défaut, légèrement souriante.

| Paramètre | Valeur |
|---|---|
| EyeL Open | 1.0 |
| EyeR Open | 1.0 |
| Mouth Form | 0.1 |
| Tous les autres | 0.0 |

---

## 2. Happy (Joyeuse) 😊
Grand sourire chaleureux de mamie.

| Paramètre | Valeur |
|---|---|
| EyeL Open | 0.8 |
| EyeR Open | 0.8 |
| EyeL Smile | 0.7 |
| EyeR Smile | 0.7 |
| BrowL Y | 0.3 |
| BrowR Y | 0.3 |
| BrowL Angle | -0.2 |
| BrowR Angle | -0.2 |
| Mouth Form | **0.8** |
| Cheek | 0.5 |

---

## 3. Sad (Triste) 😢
Mamie triste, sourcils tombants.

| Paramètre | Valeur |
|---|---|
| EyeL Open | 0.6 |
| EyeR Open | 0.6 |
| BrowL Y | -0.4 |
| BrowR Y | -0.4 |
| BrowL Angle | **-0.6** |
| BrowR Angle | **-0.6** |
| Mouth Form | **-0.6** |

---

## 4. Angry (En colère) 😠
Mamie fâchée, sourcils froncés.

| Paramètre | Valeur |
|---|---|
| EyeL Open | 0.9 |
| EyeR Open | 0.9 |
| BrowL Y | -0.3 |
| BrowR Y | -0.3 |
| BrowL Angle | **0.8** |
| BrowR Angle | **0.8** |
| BrowL Form | -0.5 |
| BrowR Form | -0.5 |
| Mouth Form | **-0.5** |

---

## 5. Surprised (Surprise) 😲
Yeux grands ouverts, sourcils relevés.

| Paramètre | Valeur |
|---|---|
| EyeL Open | **1.0** |
| EyeR Open | **1.0** |
| Eyeball Y | 0.2 |
| BrowL Y | **0.8** |
| BrowR Y | **0.8** |
| Mouth Form | 0.0 |

---

## 6. Worried (Inquiète) 😟
Sourcils en accent circonflexe, légère moue.

| Paramètre | Valeur |
|---|---|
| EyeL Open | 0.7 |
| EyeR Open | 0.7 |
| BrowL Y | 0.2 |
| BrowR Y | 0.2 |
| BrowL Angle | **-0.7** |
| BrowR Angle | **-0.7** |
| Mouth Form | -0.3 |

---

## 7. Laughing (Rire) 😂
Rire aux éclats, yeux plissés.

| Paramètre | Valeur |
|---|---|
| EyeL Open | 0.3 |
| EyeR Open | 0.3 |
| EyeL Smile | **1.0** |
| EyeR Smile | **1.0** |
| BrowL Y | 0.4 |
| BrowR Y | 0.4 |
| Mouth Form | **1.0** |
| Cheek | **0.8** |

---

## 8. Sleepy (Endormie) 😴
Paupières lourdes, regard fatigué.

| Paramètre | Valeur |
|---|---|
| EyeL Open | **0.2** |
| EyeR Open | **0.2** |
| EyeL Smile | 0.3 |
| EyeR Smile | 0.3 |
| BrowL Y | -0.2 |
| BrowR Y | -0.2 |
| BrowL Angle | -0.3 |
| BrowR Angle | -0.3 |
| Cheek | 0.2 |

---

## 9. Embarrassed (Gênée) 😳
Regard détourné, joues rouges.

| Paramètre | Valeur |
|---|---|
| EyeL Open | 0.5 |
| EyeR Open | 0.5 |
| EyeL Smile | 0.4 |
| EyeR Smile | 0.4 |
| Eyeball X | **-0.3** |
| Eyeball Y | -0.2 |
| BrowL Y | 0.2 |
| BrowR Y | 0.2 |
| BrowL Angle | -0.3 |
| BrowR Angle | -0.3 |
| Mouth Form | 0.3 |
| Cheek | **1.0** |

---

## 10. Wink Left (Clin d'œil gauche) 😉
Œil gauche fermé, sourire espiègle.

| Paramètre | Valeur |
|---|---|
| EyeL Open | **0.0** |
| EyeR Open | 1.0 |
| EyeL Smile | 0.8 |
| BrowL Y | -0.1 |
| BrowR Y | 0.2 |
| Mouth Form | 0.6 |
| Cheek | 0.3 |

---

## 11. Wink Right (Clin d'œil droit) 😉
Œil droit fermé, sourire espiègle.

| Paramètre | Valeur |
|---|---|
| EyeL Open | 1.0 |
| EyeR Open | **0.0** |
| EyeR Smile | 0.8 |
| BrowL Y | 0.2 |
| BrowR Y | -0.1 |
| Mouth Form | 0.6 |
| Cheek | 0.3 |

---

## 12. Thinking (Réfléchie) 🤔
Regard en haut à droite, sourcil asymétrique.

| Paramètre | Valeur |
|---|---|
| EyeL Open | 0.7 |
| EyeR Open | 0.7 |
| Eyeball X | **0.5** |
| Eyeball Y | **0.3** |
| BrowL Y | 0.3 |
| BrowR Y | -0.1 |
| BrowL Angle | 0.2 |
| BrowR Angle | -0.2 |
| Mouth Form | -0.1 |

---

## 13. Disappointed (Déçue) 😞
Regard vers le bas, expression abattue.

| Paramètre | Valeur |
|---|---|
| EyeL Open | 0.5 |
| EyeR Open | 0.5 |
| Eyeball Y | **-0.3** |
| BrowL Y | -0.3 |
| BrowR Y | -0.3 |
| BrowL Angle | -0.5 |
| BrowR Angle | -0.5 |
| Mouth Form | -0.4 |

---

## 14. Loving (Attendrie) 🥰
Yeux doux, joues rosées, sourire tendre.

| Paramètre | Valeur |
|---|---|
| EyeL Open | 0.6 |
| EyeR Open | 0.6 |
| EyeL Smile | **0.8** |
| EyeR Smile | **0.8** |
| BrowL Y | 0.2 |
| BrowR Y | 0.2 |
| BrowL Angle | -0.4 |
| BrowR Angle | -0.4 |
| Mouth Form | 0.5 |
| Cheek | **0.7** |

---

## 15. Determined (Déterminée) 💪
Regard intense et confiant.

| Paramètre | Valeur |
|---|---|
| EyeL Open | 0.9 |
| EyeR Open | 0.9 |
| BrowL Y | -0.1 |
| BrowR Y | -0.1 |
| BrowL Angle | **0.5** |
| BrowR Angle | **0.5** |
| BrowL Form | 0.3 |
| BrowR Form | 0.3 |
| Mouth Form | 0.2 |

---

## 16. Proud (Fière) 😌
Mamie fière, sourire satisfait.

| Paramètre | Valeur |
|---|---|
| EyeL Open | 0.8 |
| EyeR Open | 0.8 |
| EyeL Smile | 0.5 |
| EyeR Smile | 0.5 |
| BrowL Y | 0.4 |
| BrowR Y | 0.4 |
| BrowL Angle | 0.2 |
| BrowR Angle | 0.2 |
| Mouth Form | 0.6 |
| Cheek | 0.3 |

---

## 17. Scared (Effrayée) 😨
Yeux écarquillés, sourcils hauts et tristes.

| Paramètre | Valeur |
|---|---|
| EyeL Open | **1.0** |
| EyeR Open | **1.0** |
| Eyeball Y | -0.2 |
| BrowL Y | **0.6** |
| BrowR Y | **0.6** |
| BrowL Angle | **-0.8** |
| BrowR Angle | **-0.8** |
| Mouth Form | -0.3 |

---

## 18. Confused (Confuse/Perplexe) 😕
Expression asymétrique, un sourcil levé.

| Paramètre | Valeur |
|---|---|
| EyeL Open | 0.8 |
| EyeR Open | 0.6 |
| Eyeball X | 0.3 |
| BrowL Y | **0.4** |
| BrowR Y | **-0.2** |
| BrowL Angle | -0.3 |
| BrowR Angle | 0.3 |
| Mouth Form | -0.2 |

---

## Notes d'intégration Unity

Les fichiers `.exp3.json` sont dans le dossier `expressions/` et sont déjà référencés dans `Mamie_NAN_Clean.model3.json`. Pour les utiliser dans Unity avec le SDK Live2D Cubism :

```csharp
// Charger et jouer une expression
var expressionController = model.GetComponent<CubismExpressionController>();
expressionController.CurrentExpressionIndex = 1; // Index de l'expression
```

Les expressions utilisent le mode **Overwrite** avec un FadeIn/FadeOut de 0.5 secondes.
