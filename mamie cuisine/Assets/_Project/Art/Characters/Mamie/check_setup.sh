#!/bin/bash

# Script de vérification du setup Live2D pour Mamie Cuisine
# Usage: ./check_setup.sh

echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
echo "🔍 Vérification du Setup Live2D - Mamie NAN"
echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
echo ""

# Couleurs pour le terminal
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Compteurs
total_checks=0
passed_checks=0
failed_checks=0

# Fonction de vérification
check() {
    total_checks=$((total_checks + 1))
    if [ $1 -eq 0 ]; then
        echo -e "${GREEN}✅${NC} $2"
        passed_checks=$((passed_checks + 1))
    else
        echo -e "${RED}❌${NC} $2"
        failed_checks=$((failed_checks + 1))
    fi
}

check_file() {
    if [ -f "$1" ]; then
        check 0 "$2"
        return 0
    else
        check 1 "$2 (fichier manquant: $1)"
        return 1
    fi
}

check_dir() {
    if [ -d "$1" ]; then
        check 0 "$2"
        return 0
    else
        check 1 "$2 (dossier manquant: $1)"
        return 1
    fi
}

echo "━━━ ÉTAPE 1 : Assets Sources PNG ━━━"
echo ""

BASE_DIR="NAN"

check_file "$BASE_DIR/nan_face_base.png" "nan_face_base.png présent"
check_file "$BASE_DIR/nan_hair.png" "nan_hair.png présent"
check_file "$BASE_DIR/nan_eye_left.png" "nan_eye_left.png présent"
check_file "$BASE_DIR/nan_eye_right.png" "nan_eye_right.png présent"
check_file "$BASE_DIR/nan_pupil_left.png" "nan_pupil_left.png présent"
check_file "$BASE_DIR/nan_pupil_right.png" "nan_pupil_right.png présent"
check_file "$BASE_DIR/nan_eyebrow_left.png" "nan_eyebrow_left.png présent"
check_file "$BASE_DIR/nan_eyebrow_right.png" "nan_eyebrow_right.png présent"
check_file "$BASE_DIR/nan_upper_lip.png" "nan_upper_lip.png présent"
check_file "$BASE_DIR/nan_lower_lip.png" "nan_lower_lip.png présent"

echo ""
echo "━━━ ÉTAPE 2 : Documentation ━━━"
echo ""

check_file "README.md" "README.md créé"
check_file "QUICKSTART.md" "QUICKSTART.md créé"
check_file "LIVE2D_WORKFLOW.md" "LIVE2D_WORKFLOW.md créé"

echo ""
echo "━━━ ÉTAPE 3 : Scripts Unity ━━━"
echo ""

SCRIPTS_DIR="../../../Scripts/UI"
check_file "$SCRIPTS_DIR/MamieLive2DController.cs" "MamieLive2DController.cs créé"
check_file "$SCRIPTS_DIR/Example_MamieDialogueIntegration.cs" "Example_MamieDialogueIntegration.cs créé"

echo ""
echo "━━━ ÉTAPE 4 : Structure Live2D ━━━"
echo ""

# Créer les dossiers s'ils n'existent pas
mkdir -p "Live2D/Source"
mkdir -p "Live2D/Mamie_NAN"
mkdir -p "Prefabs"

check_dir "Live2D" "Dossier Live2D créé"
check_dir "Live2D/Source" "Dossier Live2D/Source créé (pour PSD)"
check_dir "Live2D/Mamie_NAN" "Dossier Live2D/Mamie_NAN créé (pour export .moc3)"
check_dir "Prefabs" "Dossier Prefabs créé"

echo ""
echo "━━━ ÉTAPE 5 : Vérifications Optionnelles ━━━"
echo ""

# Vérifier la taille des fichiers PNG
total_size=0
for file in $BASE_DIR/*.png; do
    if [ -f "$file" ]; then
        size=$(du -k "$file" | cut -f1)
        total_size=$((total_size + size))
    fi
done

total_size_mb=$(echo "scale=2; $total_size / 1024" | bc)
echo -e "${YELLOW}ℹ️${NC}  Taille totale des PNG sources: ${total_size_mb} MB"

if (( $(echo "$total_size_mb < 5" | bc -l) )); then
    check 0 "Taille des assets raisonnable (< 5 MB)"
else
    check 1 "Taille des assets un peu lourde (> 5 MB), optimisation recommandée"
fi

# Vérifier si Live2D Cubism est installé (macOS uniquement)
if [ -d "/Applications/Live2D Cubism.app" ] || [ -d "/Applications/Live2D Cubism 5.app" ]; then
    check 0 "Live2D Cubism détecté dans /Applications"
else
    echo -e "${YELLOW}⚠️${NC}  Live2D Cubism non détecté (ou chemin différent)"
    echo -e "   ${YELLOW}→${NC} Télécharger depuis: https://www.live2d.com/en/download/cubism/"
fi

echo ""
echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
echo "📊 Résultat"
echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
echo ""
echo "Total de vérifications : $total_checks"
echo -e "${GREEN}✅ Réussies : $passed_checks${NC}"
echo -e "${RED}❌ Échouées : $failed_checks${NC}"
echo ""

if [ $failed_checks -eq 0 ]; then
    echo -e "${GREEN}🎉 Setup complet ! Vous êtes prêt à commencer.${NC}"
    echo ""
    echo "📖 Prochaines étapes :"
    echo "   1. Lire QUICKSTART.md"
    echo "   2. Installer Live2D Cubism (si pas encore fait)"
    echo "   3. Créer le fichier PSD (Étape 2 du QUICKSTART)"
    echo ""
else
    echo -e "${YELLOW}⚠️  Setup incomplet. Corrigez les erreurs ci-dessus.${NC}"
    echo ""
fi

echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
