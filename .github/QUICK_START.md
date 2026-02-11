# CI/CD Quick Start Guide

## First Time Setup (5 minutes)

### Step 1: Get Unity License
```bash
# Find your Unity license file
# Mac:
cat "/Library/Application Support/Unity/Unity_lic.ulf"

# Copy the entire content
```

### Step 2: Add GitHub Secrets
```bash
# Install GitHub CLI if not already installed
brew install gh

# Login to GitHub
gh auth login

# Set secrets (run from project root)
gh secret set UNITY_EMAIL -b "your-unity-email@example.com"
gh secret set UNITY_PASSWORD -b "your-unity-password"

# Set Unity license (replace path with your actual license file path)
gh secret set UNITY_LICENSE < "/Library/Application Support/Unity/Unity_lic.ulf"
```

### Step 3: Create Android Keystore (Optional - for signed builds)
```bash
# Generate keystore
keytool -genkey -v -keystore mamie-cuisine.keystore \
  -alias mamie_cuisine_key \
  -keyalg RSA -keysize 2048 -validity 10000

# Convert to base64
base64 -i mamie-cuisine.keystore -o keystore.base64.txt

# Set Android secrets
gh secret set ANDROID_KEYSTORE_BASE64 < keystore.base64.txt
gh secret set ANDROID_KEYSTORE_NAME -b "mamie-cuisine.keystore"
gh secret set ANDROID_KEYSTORE_PASS -b "YOUR_KEYSTORE_PASSWORD"
gh secret set ANDROID_KEYALIAS_NAME -b "mamie_cuisine_key"
gh secret set ANDROID_KEYALIAS_PASS -b "YOUR_ALIAS_PASSWORD"
```

### Step 4: Push to Develop
```bash
git add .github/
git commit -m "Add CI/CD pipeline with GameCI"
git push origin develop
```

### Step 5: Verify
1. Go to GitHub > Actions tab
2. You should see workflow running
3. Check test results and build artifacts

## Daily Usage

### Creating a Pull Request
```bash
# Create feature branch
git checkout -b feature/new-match-mechanic

# Make changes, commit
git add .
git commit -m "Add new match-3 mechanic"

# Push and create PR
git push origin feature/new-match-mechanic
gh pr create --title "New Match-3 Mechanic" --body "Implements special tile combos"
```

### What Happens Automatically:
1. PR opens → Tests run automatically
2. Test results posted as PR comment
3. Code quality checks run
4. Reviewers automatically assigned (from CODEOWNERS)

### Merging to Develop
```bash
# After PR approval
gh pr merge --squash

# This triggers:
# 1. Tests run again
# 2. Android APK build (if push to develop)
# 3. iOS build (if push to develop)
```

## Common Commands

### Check Workflow Status
```bash
# List recent workflow runs
gh run list --limit 5

# Watch a running workflow
gh run watch

# View workflow logs
gh run view --log
```

### Download Build Artifacts
```bash
# List artifacts from latest run
gh run list --limit 1
gh run view RUN_ID

# Download specific artifact
gh run download RUN_ID -n android-apk-{sha}
```

### Re-run Failed Workflow
```bash
gh run rerun RUN_ID
```

## Branch Strategy

```
main (production)
  ↑
  PR with 1 approval required
  ↑
develop (integration)
  ↑
  PR with tests passing
  ↑
feature/*, fix/*, refactor/*
```

### Rules:
- Never push directly to `main`
- `develop` requires passing tests
- Feature branches created from `develop`
- PRs require code review and passing CI

## Performance Targets (Always Remember!)

Every PR should consider:
- Target: 30 FPS on Tecno Spark 10
- APK size: < 80 MB
- RAM usage: < 300 MB
- Test on budget phones before merging to main

## Troubleshooting

### Tests Fail in CI But Pass Locally
```bash
# Check Unity version
# CI uses: 2022.3.x
# Your version:
/Applications/Unity/Hub/Editor/*/Unity.app/Contents/MacOS/Unity --version

# Run tests exactly like CI does
/Applications/Unity/Hub/Editor/2022.3.*/Unity.app/Contents/MacOS/Unity \
  -runTests -batchmode -projectPath . -testResults test-results.xml
```

### Build Takes Too Long
- First build: ~20-30 minutes (no cache)
- Subsequent builds: ~5-10 minutes (with cache)
- iOS builds: 10x longer (runs on macOS runners)

### Secrets Not Working
```bash
# List all secrets (won't show values)
gh secret list

# Update a secret
gh secret set SECRET_NAME -b "new-value"

# Delete and recreate if corrupted
gh secret delete SECRET_NAME
gh secret set SECRET_NAME -b "value"
```

## Cost Monitoring

### Check Action Minutes Used
1. GitHub > Settings > Billing > Plans and usage
2. Actions minutes: 2,000/month free for private repos
3. macOS multiplier: 10x (iOS builds expensive!)

### Reduce Costs:
- Use `[skip ci]` in commit message for docs-only changes
- Reduce iOS build frequency (weekly instead of every push)
- Use caching (already enabled)

## Emergency Procedures

### Disable CI Temporarily
```bash
# Disable workflow
gh workflow disable main.yml

# Re-enable later
gh workflow enable main.yml
```

### Skip CI for Urgent Hotfix
```bash
git commit -m "Hotfix: critical bug [skip ci]"
```

### Force Merge Without CI (Emergency Only!)
```bash
# Not recommended! Only for critical production issues
gh pr merge --admin --squash
```

## Quick Links

- [Full Setup Guide](.github/CI_CD_SETUP.md)
- [PR Template](.github/pull_request_template.md)
- [GameCI Docs](https://game.ci/docs)
- [Unity Test Framework](https://docs.unity3d.com/Packages/com.unity.test-framework@latest)

## Getting Help

1. Check workflow logs: GitHub > Actions > Click failed job
2. Review setup guide: `.github/CI_CD_SETUP.md`
3. GameCI Discord: https://game.ci/discord
4. Team Slack: #mamie-cuisine-cicd

---

**Pro Tip:** Bookmark the Actions tab - you'll visit it often!
