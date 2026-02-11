# CI/CD Setup Checklist

Use this checklist to ensure proper CI/CD configuration for Mamie Cuisine.

## Pre-Setup Requirements

- [ ] Unity 2022.3.x LTS installed
- [ ] GitHub repository created
- [ ] GitHub CLI installed (`brew install gh`)
- [ ] Unity license file available
- [ ] GitHub organization/teams created

## Step 1: Unity License (15 minutes)

### Personal License
- [ ] Activate Unity personal license in Unity Hub
- [ ] Locate license file:
  - Mac: `/Library/Application Support/Unity/Unity_lic.ulf`
  - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
  - Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`
- [ ] Copy license file content for next step

### Professional License
- [ ] Download `.ulf` file from Unity account
- [ ] Verify license allows build server usage

## Step 2: GitHub Secrets (10 minutes)

Run these commands from project root:

```bash
# Login to GitHub
gh auth login

# Set Unity secrets
gh secret set UNITY_EMAIL -b "YOUR_UNITY_EMAIL"
gh secret set UNITY_PASSWORD -b "YOUR_UNITY_PASSWORD"
gh secret set UNITY_LICENSE < "/path/to/Unity_lic.ulf"
```

**Checklist:**
- [ ] `UNITY_EMAIL` set
- [ ] `UNITY_PASSWORD` set
- [ ] `UNITY_LICENSE` set
- [ ] Verify secrets: `gh secret list`

## Step 3: Android Keystore (15 minutes)

### Generate Keystore

```bash
# Generate new keystore
keytool -genkey -v -keystore mamie-cuisine.keystore \
  -alias mamie_cuisine_key \
  -keyalg RSA -keysize 2048 -validity 10000

# Convert to base64
base64 -i mamie-cuisine.keystore -o keystore.base64.txt
```

**Checklist:**
- [ ] Keystore file created
- [ ] Passwords recorded in password manager
- [ ] Base64 file created
- [ ] Keystore backed up securely (critical for Play Store!)

### Set Android Secrets

```bash
gh secret set ANDROID_KEYSTORE_BASE64 < keystore.base64.txt
gh secret set ANDROID_KEYSTORE_NAME -b "mamie-cuisine.keystore"
gh secret set ANDROID_KEYSTORE_PASS -b "YOUR_KEYSTORE_PASSWORD"
gh secret set ANDROID_KEYALIAS_NAME -b "mamie_cuisine_key"
gh secret set ANDROID_KEYALIAS_PASS -b "YOUR_ALIAS_PASSWORD"
```

**Checklist:**
- [ ] `ANDROID_KEYSTORE_BASE64` set
- [ ] `ANDROID_KEYSTORE_NAME` set
- [ ] `ANDROID_KEYSTORE_PASS` set
- [ ] `ANDROID_KEYALIAS_NAME` set
- [ ] `ANDROID_KEYALIAS_PASS` set
- [ ] Verify: `gh secret list`

## Step 4: Update CODEOWNERS (5 minutes)

Edit `.github/CODEOWNERS`:

- [ ] Replace `@mamie-cuisine/core-team` with your actual GitHub team
- [ ] Update `@mamie-cuisine/gameplay-team` to your team name
- [ ] Update `@mamie-cuisine/qa-team` to your team name
- [ ] Update `@mamie-cuisine/devops-team` to your team name
- [ ] Update `@mamie-cuisine/backend-team` to your team name
- [ ] Update `@mamie-cuisine/data-team` to your team name
- [ ] Update `@mamie-cuisine/architects` to your team name
- [ ] Update `@mamie-cuisine/leads` to your team name

**Example:**
```diff
- * @mamie-cuisine/core-team
+ * @your-org/core-developers
```

## Step 5: Create GitHub Teams (10 minutes)

If using GitHub organization, create these teams:

- [ ] `core-team` (required)
- [ ] `gameplay-team` (optional)
- [ ] `qa-team` (optional)
- [ ] `devops-team` (optional)
- [ ] `backend-team` (optional)
- [ ] `data-team` (optional)
- [ ] `architects` (optional)
- [ ] `leads` (optional)

**Path:** GitHub Organization > Teams > New team

**Note:** If not using teams, you can use individual usernames in CODEOWNERS:
```
* @username1 @username2
```

## Step 6: Branch Protection (10 minutes)

### For `main` branch:

Go to: Settings > Branches > Add rule

- [ ] Branch name pattern: `main`
- [ ] Require a pull request before merging
- [ ] Require approvals: 1
- [ ] Dismiss stale pull request approvals when new commits are pushed
- [ ] Require status checks to pass before merging
  - [ ] Add check: `Run Unity Tests`
  - [ ] Add check: `Run Tests and Report`
- [ ] Require branches to be up to date before merging
- [ ] Do not allow bypassing the above settings
- [ ] Create rule

### For `develop` branch:

- [ ] Branch name pattern: `develop`
- [ ] Require status checks to pass before merging
  - [ ] Add check: `Run Unity Tests`
- [ ] Require branches to be up to date before merging
- [ ] Create rule

## Step 7: Test the Pipeline (20 minutes)

### Create Test PR

```bash
# Create test branch
git checkout -b test/ci-pipeline

# Make a small change (or empty commit)
git commit --allow-empty -m "Test: CI/CD pipeline setup"

# Push and create PR
git push origin test/ci-pipeline
gh pr create \
  --title "Test: CI/CD Pipeline" \
  --body "Testing the CI/CD pipeline configuration"
```

**Checklist:**
- [ ] PR created
- [ ] Workflows triggered automatically
- [ ] Check Actions tab for running workflows

### Verify PR Checks Workflow

- [ ] `Run Tests and Report` job started
- [ ] `Code Quality Checks` job started
- [ ] EditMode tests executed
- [ ] PlayMode tests executed
- [ ] Test results posted as PR comment
- [ ] Status checks show in PR
- [ ] Auto-reviewers assigned (if teams configured)

### Merge to Develop

```bash
# If tests pass, merge
gh pr merge --squash

# Switch to develop
git checkout develop
git pull
```

**Checklist:**
- [ ] PR merged successfully
- [ ] Switched to develop branch

### Verify Main CI/CD Workflow

- [ ] Go to Actions tab
- [ ] Find latest workflow run on develop
- [ ] `test` job completed successfully
- [ ] `build-android` job started (may take 10-15 minutes)
- [ ] `build-ios` job started (may take 15-20 minutes)

### Check Build Artifacts

After builds complete:

- [ ] Go to workflow run page
- [ ] Scroll to "Artifacts" section
- [ ] Download `android-apk-{sha}`
- [ ] Extract and verify APK exists
- [ ] Check APK size in workflow logs
- [ ] Download `ios-xcode-{sha}` (if iOS build succeeded)

## Step 8: Configure Unity Project (10 minutes)

### In Unity Editor:

**Android Settings:**
- [ ] File > Build Settings > Android > Player Settings
- [ ] Company Name: Set to your company
- [ ] Product Name: "Mamie Cuisine"
- [ ] Version: 1.0.0
- [ ] Bundle Version Code: 1
- [ ] Minimum API Level: Android 7.0 (API 24)
- [ ] Target API Level: Android 13 (API 33) or higher
- [ ] Scripting Backend: IL2CPP
- [ ] Target Architectures: ARM64 (required by Play Store)

**iOS Settings:**
- [ ] File > Build Settings > iOS > Player Settings
- [ ] Target minimum iOS Version: 13.0
- [ ] Architecture: ARM64
- [ ] Camera Usage Description: (if using camera)
- [ ] Location Usage Description: (if using location)

**General Settings:**
- [ ] Edit > Project Settings > Player
- [ ] Color Space: Linear (for URP)
- [ ] Graphics API: Vulkan for Android, Metal for iOS
- [ ] Multithreaded Rendering: Enabled

**Commit changes:**
```bash
git add ProjectSettings/
git commit -m "Configure build settings for CI/CD"
git push origin develop
```

## Step 9: Add Status Badges (5 minutes)

Edit your main `README.md` at project root:

```markdown
# Mamie Cuisine

[![CI/CD Pipeline](https://github.com/YOUR_ORG/mamie-cuisine/actions/workflows/main.yml/badge.svg)](https://github.com/YOUR_ORG/mamie-cuisine/actions/workflows/main.yml)
[![PR Checks](https://github.com/YOUR_ORG/mamie-cuisine/actions/workflows/pr-checks.yml/badge.svg)](https://github.com/YOUR_ORG/mamie-cuisine/actions/workflows/pr-checks.yml)

[Rest of your README...]
```

**Checklist:**
- [ ] Replace `YOUR_ORG/mamie-cuisine` with actual repo path
- [ ] Badges show in README
- [ ] Badges are clickable and link to Actions

## Step 10: Team Training (30 minutes)

### Share Documentation

- [ ] Share `.github/QUICK_START.md` with team
- [ ] Share `.github/CI_CD_SETUP.md` for detailed reference
- [ ] Add links to team wiki/documentation

### Demo Workflow

Show team how to:
- [ ] Create feature branch
- [ ] Make changes and commit
- [ ] Push and create PR
- [ ] View CI/CD status in PR
- [ ] Read test results in PR comments
- [ ] Download build artifacts
- [ ] Merge PR after approval

### Review Guidelines

- [ ] Explain PR template sections
- [ ] Review performance targets
- [ ] Discuss when to test on real devices
- [ ] Explain APK size monitoring
- [ ] Show how to skip CI with `[skip ci]`

## Step 11: Monitoring Setup (10 minutes)

### GitHub Actions Usage

- [ ] Go to Settings > Billing > Plans and usage
- [ ] Note current Actions minutes used
- [ ] Set up billing alert (if desired)
- [ ] Add calendar reminder to check monthly usage

### Weekly Monitoring

Add to sprint planning:
- [ ] Check Actions minutes usage
- [ ] Review build success rate
- [ ] Monitor APK size trends
- [ ] Check PR cycle time
- [ ] Review failed builds and fix

## Step 12: Optional Enhancements

### Firebase App Distribution (Optional)

- [ ] Set up Firebase project
- [ ] Add Firebase App Distribution secrets
- [ ] Create workflow for automatic APK upload
- [ ] Share distribution link with QA team

### Slack/Discord Notifications (Optional)

- [ ] Create webhook for build notifications
- [ ] Add notification step to workflows
- [ ] Test notification on build completion

### Code Coverage (Optional)

- [ ] Enable code coverage in Unity Test Framework
- [ ] Add coverage report upload to workflow
- [ ] Set coverage threshold (e.g., 80%)

## Final Verification

Before marking setup as complete:

- [ ] All secrets configured correctly
- [ ] CODEOWNERS uses correct team names
- [ ] Branch protection rules active
- [ ] Test PR created and merged successfully
- [ ] Android APK built and downloaded
- [ ] iOS build attempted (even if failed on first try)
- [ ] APK size check working
- [ ] Status badges showing in README
- [ ] Team trained on workflow
- [ ] Documentation reviewed and understood

## Troubleshooting

If anything fails, refer to:

1. **Workflow Logs:** Actions tab > Click failed run > View logs
2. **Setup Guide:** `.github/CI_CD_SETUP.md`
3. **GameCI Docs:** https://game.ci/docs
4. **GameCI Discord:** https://game.ci/discord

Common issues:
- Unity license errors: Check secrets are correct
- Android build fails: Verify keystore secrets
- iOS build fails: Check macOS runner availability
- Tests fail: Run locally first to verify

## Success Criteria

CI/CD is fully operational when:

- [x] Workflows created and committed
- [ ] All secrets configured
- [ ] Branch protection active
- [ ] Test PR merged successfully
- [ ] Android APK built
- [ ] Team trained
- [ ] Documentation accessible
- [ ] Monitoring in place

## Next Steps After Setup

1. **Create first real feature PR**
   - Use workflow to validate changes
   - Practice with code review process

2. **Monitor performance**
   - Track APK size on every build
   - Set up performance baselines

3. **Expand test coverage**
   - Add EditMode tests for core systems
   - Add PlayMode tests for game flow

4. **Optimize workflows**
   - Tune caching strategy
   - Reduce build times
   - Minimize Actions minutes usage

## Support

If you need help:

- Review: `.github/QUICK_START.md`
- Detailed guide: `.github/CI_CD_SETUP.md`
- GameCI community: https://game.ci/discord
- Open issue: Tag @qa-team or @devops-team

---

**Estimated Total Time:** 2-3 hours
**Difficulty:** Intermediate
**Prerequisites:** Unity installed, GitHub CLI, basic git knowledge

**Status:** Ready to start!

Good luck with your CI/CD setup!
