#!/usr/bin/env bash
# ============================================================
# Sprint 15 Verification Script — Mamie Cuisine
# Checks: Backend API, Cloud Save, Anti-cheat, Infra, Tests
# ============================================================

set -euo pipefail

BACKEND_DIR="$(cd "$(dirname "$0")/../backend" && pwd)"
UNITY_SCRIPTS="$(cd "$(dirname "$0")/../mamie cuisine/Assets/_Project/Scripts" && pwd)"
BASE_URL="${BASE_URL:-http://localhost:3000/api/v1}"
SERVER_PID=""
PASS=0
FAIL=0
SKIP=0

# ── Helpers ──────────────────────────────────────────────────

GREEN='\033[0;32m'
RED='\033[0;31m'
YELLOW='\033[0;33m'
CYAN='\033[0;36m'
BOLD='\033[1m'
NC='\033[0m'

pass()  { ((PASS++)); echo -e "  ${GREEN}PASS${NC} $1"; }
fail()  { ((FAIL++)); echo -e "  ${RED}FAIL${NC} $1"; }
skip()  { ((SKIP++)); echo -e "  ${YELLOW}SKIP${NC} $1"; }
header(){ echo -e "\n${BOLD}${CYAN}── $1 ──${NC}"; }

cleanup() {
  if [[ -n "$SERVER_PID" ]]; then
    echo -e "\n${CYAN}Stopping test server (PID $SERVER_PID)...${NC}"
    kill "$SERVER_PID" 2>/dev/null || true
    wait "$SERVER_PID" 2>/dev/null || true
  fi
}
trap cleanup EXIT

# Wait for server to be ready (max 30s)
wait_for_server() {
  local max_wait=30
  local waited=0
  while ! curl -sf "$BASE_URL/health" > /dev/null 2>&1; do
    sleep 1
    ((waited++))
    if [[ $waited -ge $max_wait ]]; then
      echo -e "${RED}Server failed to start within ${max_wait}s${NC}"
      return 1
    fi
  done
  echo -e "${GREEN}Server ready (${waited}s)${NC}"
}

# ── 0. Prerequisites ────────────────────────────────────────

header "0. Prerequisites"

if command -v node &>/dev/null; then
  pass "Node.js $(node -v)"
else
  fail "Node.js not found"; exit 1
fi

if command -v docker &>/dev/null; then
  pass "Docker $(docker --version | awk '{print $3}')"
else
  skip "Docker not installed — will skip infra checks"
fi

if [[ -d "$BACKEND_DIR" ]]; then
  pass "Backend directory exists"
else
  fail "Backend directory not found at $BACKEND_DIR"; exit 1
fi

# ── 1. File Existence Checks ────────────────────────────────

header "1. Sprint 15 File Existence"

check_file() {
  if [[ -f "$1" ]]; then
    local lines
    lines=$(wc -l < "$1" | tr -d ' ')
    pass "$2 ($lines LOC)"
  else
    fail "$2 — NOT FOUND at $1"
  fi
}

echo -e "\n  ${BOLD}Backend:${NC}"
check_file "$BACKEND_DIR/src/modules/economy/economy.controller.ts" "Economy controller"
check_file "$BACKEND_DIR/src/modules/economy/economy.service.ts" "Economy service"
check_file "$BACKEND_DIR/src/modules/game/game.controller.ts" "Game controller"
check_file "$BACKEND_DIR/src/modules/game/game.service.ts" "Game service"
check_file "$BACKEND_DIR/src/modules/events/events.controller.ts" "Events controller"
check_file "$BACKEND_DIR/src/modules/events/events.service.ts" "Events service"
check_file "$BACKEND_DIR/src/modules/remote-config/remote-config.controller.ts" "Remote config controller"
check_file "$BACKEND_DIR/src/modules/anticheat/anticheat.service.ts" "Anticheat service"
check_file "$BACKEND_DIR/src/database/entities/suspicious-activity.entity.ts" "SuspiciousActivity entity"
check_file "$BACKEND_DIR/Dockerfile" "Dockerfile"
check_file "$BACKEND_DIR/test/app.e2e-spec.ts" "E2E test (app)"
check_file "$BACKEND_DIR/test/anticheat.e2e-spec.ts" "E2E test (anticheat)"
check_file "$BACKEND_DIR/test/load/k6-load-test.js" "K6 load test"

echo -e "\n  ${BOLD}Unity (Cloud Save & Security):${NC}"
check_file "$UNITY_SCRIPTS/Network/CloudSaveManager.cs" "CloudSaveManager"
check_file "$UNITY_SCRIPTS/Network/OfflineActionQueue.cs" "OfflineActionQueue"
check_file "$UNITY_SCRIPTS/Network/EncryptedPrefs.cs" "EncryptedPrefs (AES-256-CBC)"

# ── 1b. Clean Test Data ──────────────────────────────────────

header "1b. Cleaning Test Data"

DB_USER="${DATABASE_USER:-mamie_user}"
DB_PASS="${DATABASE_PASSWORD:-mamie_dev_password_2024}"
DB_NAME="${DATABASE_NAME:-mamie_cuisine_dev}"
DB_HOST="${DATABASE_HOST:-localhost}"

# Truncate all tables for a clean test run
if PGPASSWORD="$DB_PASS" psql -U "$DB_USER" -d "$DB_NAME" -h "$DB_HOST" -c "
DO \$\$ DECLARE
  r RECORD;
BEGIN
  FOR r IN (SELECT tablename FROM pg_tables WHERE schemaname = 'public') LOOP
    EXECUTE 'TRUNCATE TABLE ' || quote_ident(r.tablename) || ' CASCADE';
  END LOOP;
END \$\$;
" > /dev/null 2>&1; then
  pass "PostgreSQL tables truncated"
else
  skip "Could not truncate tables (DB may not exist yet — will be created on first run)"
fi

# Flush Redis
if redis-cli FLUSHALL > /dev/null 2>&1; then
  pass "Redis flushed"
else
  skip "Could not flush Redis"
fi

# ── 2. Build Check ──────────────────────────────────────────

header "2. Backend Build"

cd "$BACKEND_DIR"
if npm run build 2>&1 | tail -1; then
  pass "npm run build succeeded"
else
  fail "npm run build failed"
fi

# ── 3. Unit Tests ────────────────────────────────────────────

header "3. Unit Tests"

if npm test -- --passWithNoTests 2>&1 | tail -5; then
  pass "Unit tests passed"
else
  fail "Unit tests failed"
fi

# ── 4. Start Server & Test API ──────────────────────────────

header "4. API Endpoint Verification"

echo -e "  Starting backend server..."
npm run start:dev > /tmp/mamie-verify-server.log 2>&1 &
SERVER_PID=$!

if wait_for_server; then
  # --- Health ---
  echo -e "\n  ${BOLD}Health:${NC}"
  HTTP=$(curl -s -o /dev/null -w '%{http_code}' "$BASE_URL/health" 2>/dev/null || echo "000")
  [[ "$HTTP" == "200" ]] && pass "GET /health → $HTTP" || fail "GET /health → $HTTP"

  HTTP=$(curl -s -o /dev/null -w '%{http_code}' "$BASE_URL/health/db" 2>/dev/null || echo "000")
  [[ "$HTTP" == "200" ]] && pass "GET /health/db → $HTTP" || fail "GET /health/db → $HTTP"

  # --- Guest Login (get token) ---
  echo -e "\n  ${BOLD}Auth:${NC}"
  DEVICE_ID="verify-sprint15-$(date +%s)"
  LOGIN_RES=$(curl -sf -X POST "$BASE_URL/auth/login/guest" \
    -H "Content-Type: application/json" \
    -d "{\"device_id\":\"$DEVICE_ID\"}" 2>/dev/null || echo '{}')

  TOKEN=$(echo "$LOGIN_RES" | python3 -c "import sys,json; print(json.load(sys.stdin).get('token',''))" 2>/dev/null || echo "")

  if [[ -n "$TOKEN" && "$TOKEN" != "" ]]; then
    pass "POST /auth/login/guest → token received"
  else
    fail "POST /auth/login/guest → no token"
    echo -e "  ${YELLOW}Cannot test authenticated endpoints without token. Skipping...${NC}"
    skip "Authenticated endpoint tests skipped"
    # Jump to other checks
    kill "$SERVER_PID" 2>/dev/null || true
    SERVER_PID=""
    # Continue to Docker check
    SKIP=$((SKIP + 12))
    # Go to section 5
    goto_docker=true
  fi

  if [[ -z "${goto_docker:-}" ]]; then
    AUTH="-H Authorization:Bearer $TOKEN"

    # --- Economy Endpoints (15.1) ---
    echo -e "\n  ${BOLD}Economy (15.1):${NC}"

    HTTP=$(curl -s -o /dev/null -w '%{http_code}' "$BASE_URL/economy/balance" \
      -H "Authorization: Bearer $TOKEN" || echo "000")
    [[ "$HTTP" == "200" ]] && pass "GET /economy/balance → $HTTP" || fail "GET /economy/balance → $HTTP"

    HTTP=$(curl -s -o /dev/null -w '%{http_code}' "$BASE_URL/economy/daily-reward" \
      -H "Authorization: Bearer $TOKEN" || echo "000")
    [[ "$HTTP" == "200" ]] && pass "GET /economy/daily-reward → $HTTP" || fail "GET /economy/daily-reward → $HTTP"

    HTTP=$(curl -s -o /dev/null -w '%{http_code}' -X POST "$BASE_URL/economy/credit-mamie" \
      -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" || echo "000")
    # 201 = success, 400 = cooldown (both are valid)
    [[ "$HTTP" == "201" || "$HTTP" == "400" ]] && pass "POST /economy/credit-mamie → $HTTP" || fail "POST /economy/credit-mamie → $HTTP"

    HTTP=$(curl -s -o /dev/null -w '%{http_code}' -X POST "$BASE_URL/economy/reward-ad" \
      -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" || echo "000")
    [[ "$HTTP" == "201" || "$HTTP" == "400" ]] && pass "POST /economy/reward-ad → $HTTP" || fail "POST /economy/reward-ad → $HTTP"

    # --- Remote Config (15.1) ---
    echo -e "\n  ${BOLD}Remote Config (15.1):${NC}"
    HTTP=$(curl -s -o /dev/null -w '%{http_code}' "$BASE_URL/config/remote" \
      -H "Authorization: Bearer $TOKEN" || echo "000")
    [[ "$HTTP" == "200" ]] && pass "GET /config/remote → $HTTP" || fail "GET /config/remote → $HTTP"

    # --- Events (15.1) ---
    echo -e "\n  ${BOLD}Events (15.1):${NC}"
    HTTP=$(curl -s -o /dev/null -w '%{http_code}' "$BASE_URL/events/active" \
      -H "Authorization: Bearer $TOKEN" || echo "000")
    [[ "$HTTP" == "200" ]] && pass "GET /events/active → $HTTP" || fail "GET /events/active → $HTTP"

    # --- Game Flow (15.1) ---
    echo -e "\n  ${BOLD}Game Flow (15.1):${NC}"
    START_RES=$(curl -sf -X POST "$BASE_URL/game/start" \
      -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
      -d '{"level_number":1}' 2>/dev/null || echo '{}')
    SESSION_ID=$(echo "$START_RES" | python3 -c "import sys,json; print(json.load(sys.stdin).get('session_id',''))" 2>/dev/null || echo "")

    if [[ -n "$SESSION_ID" && "$SESSION_ID" != "" ]]; then
      pass "POST /game/start → session_id=$SESSION_ID"
    else
      fail "POST /game/start → no session_id"
      SESSION_ID=""
    fi

    if [[ -n "$SESSION_ID" ]]; then
      HTTP=$(curl -s -o /dev/null -w '%{http_code}' -X POST "$BASE_URL/game/end" \
        -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
        -d "{\"session_id\":\"$SESSION_ID\",\"status\":\"completed\",\"kitchen_score\":500,\"stars_earned\":2,\"dishes_produced\":3,\"duration_seconds\":60}" || echo "000")
      [[ "$HTTP" == "201" ]] && pass "POST /game/end → $HTTP" || fail "POST /game/end → $HTTP"
    fi

    # Start another session for end-mamie
    START_RES2=$(curl -sf -X POST "$BASE_URL/game/start" \
      -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
      -d '{"level_number":2}' 2>/dev/null || echo '{}')
    SESSION_ID2=$(echo "$START_RES2" | python3 -c "import sys,json; print(json.load(sys.stdin).get('session_id',''))" 2>/dev/null || echo "")

    if [[ -n "$SESSION_ID2" && "$SESSION_ID2" != "" ]]; then
      HTTP=$(curl -s -o /dev/null -w '%{http_code}' -X POST "$BASE_URL/game/end-mamie" \
        -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
        -d "{\"session_id\":\"$SESSION_ID2\",\"status\":\"completed\",\"mamie_score\":300,\"mamie_stars\":2,\"constraint_type\":\"rhythm_easy\",\"duration_seconds\":45}" || echo "000")
      [[ "$HTTP" == "201" ]] && pass "POST /game/end-mamie → $HTTP" || fail "POST /game/end-mamie → $HTTP"
    else
      skip "POST /game/end-mamie (no session)"
    fi

    # --- Anti-cheat Validation (15.3) ---
    echo -e "\n  ${BOLD}Anti-cheat (15.3):${NC}"

    # Test 1: Score too high (> 8400)
    START_RES3=$(curl -sf -X POST "$BASE_URL/game/start" \
      -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
      -d '{"level_number":1}' 2>/dev/null || echo '{}')
    SESSION_ID3=$(echo "$START_RES3" | python3 -c "import sys,json; print(json.load(sys.stdin).get('session_id',''))" 2>/dev/null || echo "")

    if [[ -n "$SESSION_ID3" && "$SESSION_ID3" != "" ]]; then
      HTTP=$(curl -s -o /dev/null -w '%{http_code}' -X POST "$BASE_URL/game/end" \
        -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
        -d "{\"session_id\":\"$SESSION_ID3\",\"status\":\"completed\",\"kitchen_score\":99999,\"stars_earned\":3,\"dishes_produced\":50,\"duration_seconds\":60}" || echo "000")
      [[ "$HTTP" == "400" ]] && pass "Score > 8400 rejected → $HTTP" || fail "Score > 8400 should be 400, got $HTTP"
    else
      skip "Score validation test (no session)"
    fi

    # Test 2: Duration too short (< 10s)
    START_RES4=$(curl -sf -X POST "$BASE_URL/game/start" \
      -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
      -d '{"level_number":1}' 2>/dev/null || echo '{}')
    SESSION_ID4=$(echo "$START_RES4" | python3 -c "import sys,json; print(json.load(sys.stdin).get('session_id',''))" 2>/dev/null || echo "")

    if [[ -n "$SESSION_ID4" && "$SESSION_ID4" != "" ]]; then
      HTTP=$(curl -s -o /dev/null -w '%{http_code}' -X POST "$BASE_URL/game/end" \
        -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
        -d "{\"session_id\":\"$SESSION_ID4\",\"status\":\"completed\",\"kitchen_score\":100,\"stars_earned\":1,\"dishes_produced\":1,\"duration_seconds\":3}" || echo "000")
      [[ "$HTTP" == "400" ]] && pass "Duration < 10s rejected → $HTTP" || fail "Duration < 10s should be 400, got $HTTP"
    else
      skip "Duration validation test (no session)"
    fi

    # Test 3: Valid score should pass
    START_RES5=$(curl -sf -X POST "$BASE_URL/game/start" \
      -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
      -d '{"level_number":1}' 2>/dev/null || echo '{}')
    SESSION_ID5=$(echo "$START_RES5" | python3 -c "import sys,json; print(json.load(sys.stdin).get('session_id',''))" 2>/dev/null || echo "")

    if [[ -n "$SESSION_ID5" && "$SESSION_ID5" != "" ]]; then
      HTTP=$(curl -s -o /dev/null -w '%{http_code}' -X POST "$BASE_URL/game/end" \
        -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
        -d "{\"session_id\":\"$SESSION_ID5\",\"status\":\"completed\",\"kitchen_score\":1500,\"stars_earned\":2,\"dishes_produced\":3,\"duration_seconds\":45}" || echo "000")
      [[ "$HTTP" == "201" ]] && pass "Valid score accepted → $HTTP" || fail "Valid score should be 201, got $HTTP"
    else
      skip "Valid score test (no session)"
    fi

    # --- Account Linking (15.2) ---
    echo -e "\n  ${BOLD}Account Link (15.2):${NC}"
    HTTP=$(curl -s -o /dev/null -w '%{http_code}' -X PUT "$BASE_URL/auth/link-account" \
      -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
      -d '{"firebase_uid":"test-social-uid","auth_provider":"google","display_name":"Test User"}' || echo "000")
    # 200 = success, 400 = already linked, 409 = conflict — all valid
    [[ "$HTTP" == "200" || "$HTTP" == "400" || "$HTTP" == "409" ]] && pass "PUT /auth/link-account → $HTTP" || fail "PUT /auth/link-account → $HTTP"

    # Stop test server
    kill "$SERVER_PID" 2>/dev/null || true
    wait "$SERVER_PID" 2>/dev/null || true
    SERVER_PID=""
  fi
else
  fail "Server failed to start"
  SERVER_PID=""
  SKIP=$((SKIP + 15))
fi

# ── 5. Docker Build (15.4) ──────────────────────────────────

header "5. Infrastructure (15.4)"

cd "$BACKEND_DIR"
if command -v docker &>/dev/null; then
  echo -e "  Building Docker image..."
  if docker build -t mamie-cuisine-verify -f Dockerfile . > /tmp/mamie-docker-build.log 2>&1; then
    pass "Docker build succeeded"
    # Clean up
    docker rmi mamie-cuisine-verify > /dev/null 2>&1 || true
  else
    fail "Docker build failed (see /tmp/mamie-docker-build.log)"
  fi
else
  skip "Docker not installed"
fi

# Check CI/CD files
if [[ -f "$(dirname "$BACKEND_DIR")/.github/workflows/main.yml" ]]; then
  pass "CI/CD main.yml exists"
else
  skip "CI/CD main.yml not found (may be at repo root)"
fi

if [[ -f "$(dirname "$BACKEND_DIR")/.github/workflows/pr-checks.yml" ]]; then
  pass "CI/CD pr-checks.yml exists"
else
  skip "CI/CD pr-checks.yml not found"
fi

# ── 6. E2E Tests (15.5) ─────────────────────────────────────

header "6. E2E Tests (15.5)"

cd "$BACKEND_DIR"
echo -e "  Running E2E tests (requires DB + Redis)..."
if npm run test:e2e 2>&1 | tail -10; then
  pass "E2E tests passed"
else
  fail "E2E tests failed (check DB/Redis connections)"
fi

# ── 7. Load Test File Check (15.5) ──────────────────────────

header "7. Load Test (15.5)"

if [[ -f "$BACKEND_DIR/test/load/k6-load-test.js" ]]; then
  pass "K6 load test script exists"
  if command -v k6 &>/dev/null; then
    echo -e "  ${YELLOW}To run: k6 run $BACKEND_DIR/test/load/k6-load-test.js${NC}"
    skip "K6 load test not auto-run (requires running server + k6)"
  else
    skip "k6 not installed — install via: brew install k6"
  fi
else
  fail "K6 load test script not found"
fi

# ── 8. Unity Cloud Save Code Checks ─────────────────────────

header "8. Unity Cloud Save Code Verification (15.2)"

echo -e "\n  ${BOLD}CloudSaveManager.cs:${NC}"
if [[ -f "$UNITY_SCRIPTS/Network/CloudSaveManager.cs" ]]; then
  for pattern in "Sync" "OfflineActionQueue" "Reconcil" "ConflictResolution\|conflict\|server.auth"; do
    if grep -qi "$pattern" "$UNITY_SCRIPTS/Network/CloudSaveManager.cs" 2>/dev/null; then
      pass "Contains '$pattern'"
    else
      fail "Missing '$pattern'"
    fi
  done
else
  fail "CloudSaveManager.cs not found"
fi

echo -e "\n  ${BOLD}OfflineActionQueue.cs:${NC}"
if [[ -f "$UNITY_SCRIPTS/Network/OfflineActionQueue.cs" ]]; then
  for pattern in "Enqueue\|Queue" "Dequeue\|Flush\|Drain\|Process" "Persist\|Save\|PlayerPrefs"; do
    if grep -qi "$pattern" "$UNITY_SCRIPTS/Network/OfflineActionQueue.cs" 2>/dev/null; then
      pass "Contains '$pattern'"
    else
      fail "Missing '$pattern'"
    fi
  done
else
  fail "OfflineActionQueue.cs not found"
fi

echo -e "\n  ${BOLD}EncryptedPrefs.cs:${NC}"
if [[ -f "$UNITY_SCRIPTS/Network/EncryptedPrefs.cs" ]]; then
  for pattern in "AES\|Aes\|aes" "PBKDF\|Rfc2898\|DeriveBytes" "Encrypt\|Decrypt"; do
    if grep -qi "$pattern" "$UNITY_SCRIPTS/Network/EncryptedPrefs.cs" 2>/dev/null; then
      pass "Contains '$pattern'"
    else
      fail "Missing '$pattern'"
    fi
  done
else
  fail "EncryptedPrefs.cs not found"
fi

# ── Summary ──────────────────────────────────────────────────

header "SUMMARY"
TOTAL=$((PASS + FAIL + SKIP))
echo -e ""
echo -e "  ${GREEN}PASS: $PASS${NC}"
echo -e "  ${RED}FAIL: $FAIL${NC}"
echo -e "  ${YELLOW}SKIP: $SKIP${NC}"
echo -e "  TOTAL: $TOTAL"
echo -e ""

if [[ $FAIL -eq 0 ]]; then
  echo -e "  ${GREEN}${BOLD}Sprint 15 verification: ALL CHECKS PASSED${NC}"
  exit 0
else
  echo -e "  ${RED}${BOLD}Sprint 15 verification: $FAIL CHECK(S) FAILED${NC}"
  exit 1
fi
