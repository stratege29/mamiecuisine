#!/bin/bash
# Setup GitHub branch protection rules for Mamie Cuisine
# Usage: ./scripts/setup-branch-protection.sh
# Requires: gh CLI authenticated with admin access

set -euo pipefail

REPO=$(gh repo view --json nameWithOwner -q '.nameWithOwner')
echo "Setting up branch protection for: $REPO"

# Protect main branch
echo "Configuring main branch protection..."
gh api -X PUT "repos/$REPO/branches/main/protection" \
  --input - <<EOF
{
  "required_status_checks": {
    "strict": true,
    "contexts": [
      "Run Unity Tests",
      "Code Quality Checks",
      "SonarCloud Analysis"
    ]
  },
  "enforce_admins": false,
  "required_pull_request_reviews": {
    "required_approving_review_count": 1,
    "dismiss_stale_reviews": true
  },
  "restrictions": null,
  "required_linear_history": false,
  "allow_force_pushes": false,
  "allow_deletions": false
}
EOF

echo "Branch protection configured for main:"
echo "  - PR required with 1 approval"
echo "  - Status checks required (tests + code quality + SonarCloud)"
echo "  - Stale reviews dismissed on new pushes"
echo "  - Force pushes disabled"
echo "  - Branch deletion disabled"

# Protect develop branch (lighter rules)
echo ""
echo "Configuring develop branch protection..."
gh api -X PUT "repos/$REPO/branches/develop/protection" \
  --input - <<EOF
{
  "required_status_checks": {
    "strict": false,
    "contexts": [
      "Run Unity Tests"
    ]
  },
  "enforce_admins": false,
  "required_pull_request_reviews": null,
  "restrictions": null,
  "required_linear_history": false,
  "allow_force_pushes": false,
  "allow_deletions": false
}
EOF

echo "Branch protection configured for develop:"
echo "  - Tests must pass"
echo "  - No PR review required (faster iteration)"
echo "  - Force pushes disabled"

echo ""
echo "Done! Branch protection rules are active."
