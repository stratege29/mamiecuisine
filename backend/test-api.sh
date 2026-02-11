#!/bin/bash
echo "=== Mamie Cuisine API Test ==="
echo ""

# 1. Login as guest
echo "1️⃣  Login as guest..."
LOGIN_RESPONSE=$(curl -s -X POST http://localhost:3000/api/v1/auth/login/guest \
  -H "Content-Type: application/json" \
  -d '{"device_id": "test_full_flow"}')
TOKEN=$(echo $LOGIN_RESPONSE | jq -r '.token')
PLAYER_ID=$(echo $LOGIN_RESPONSE | jq -r '.player.id')
echo "✅ Logged in! Player ID: $PLAYER_ID"
echo ""

# 2. Get player profile
echo "2️⃣  Get player profile..."
curl -s -X GET http://localhost:3000/api/v1/player/me \
  -H "Authorization: Bearer $TOKEN" | jq '.cauris_balance, .current_level'
echo ""

# 3. Get balance
echo "3️⃣  Get cauris balance..."
curl -s -X GET http://localhost:3000/api/v1/economy/balance \
  -H "Authorization: Bearer $TOKEN" | jq
echo ""

# 4. Start game session
echo "4️⃣  Start game session (Level 1)..."
START_RESPONSE=$(curl -s -X POST http://localhost:3000/api/v1/game/start \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"level_number": 1}')
SESSION_ID=$(echo $START_RESPONSE | jq -r '.session_id')
echo "✅ Game started! Session ID: $SESSION_ID"
echo ""

# 5. End game session (3 stars)
echo "5️⃣  End game session (3 stars, completed)..."
curl -s -X POST http://localhost:3000/api/v1/game/end \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d "{
    \"session_id\": \"$SESSION_ID\",
    \"status\": \"completed\",
    \"kitchen_score\": 5000,
    \"stars_earned\": 3,
    \"dishes_produced\": 5,
    \"ingredients_collected\": {\"Atieke\": 2, \"Poulet\": 1, \"Tomate\": 3},
    \"market_budget_spent\": 80,
    \"duration_seconds\": 180
  }" | jq
echo ""

# 6. Check new balance
echo "6️⃣  Check new balance (should be 650 = 500 + 150)..."
curl -s -X GET http://localhost:3000/api/v1/economy/balance \
  -H "Authorization: Bearer $TOKEN" | jq
echo ""

# 7. Get transaction history
echo "7️⃣  Get transaction history..."
curl -s -X GET "http://localhost:3000/api/v1/economy/transactions?limit=10" \
  -H "Authorization: Bearer $TOKEN" | jq '.transactions[0]'
echo ""

# 8. Check player profile (should be level 2 now)
echo "8️⃣  Check player profile (should be level 2)..."
curl -s -X GET http://localhost:3000/api/v1/player/me \
  -H "Authorization: Bearer $TOKEN" | jq '.current_level, .total_stars, .cauris_balance'
echo ""

echo "✅ API Test Complete!"
