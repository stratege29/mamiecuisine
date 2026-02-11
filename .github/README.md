# GitHub Configuration for Mamie Cuisine

This directory contains all GitHub-specific configuration for the project.

## Structure

```
.github/
├── workflows/
│   ├── main.yml           # Main CI/CD pipeline (tests + builds)
│   └── pr-checks.yml      # PR quality checks and test reporting
├── CODEOWNERS             # Automatic PR reviewer assignment
├── pull_request_template.md  # PR template with checklist
├── CI_CD_SETUP.md        # Comprehensive CI/CD setup guide
├── QUICK_START.md        # Quick start guide for daily usage
└── README.md             # This file
```

## Quick Links

- [CI/CD Setup Guide](./CI_CD_SETUP.md) - Complete setup instructions
- [Quick Start](./QUICK_START.md) - Daily workflow and common commands
- [PR Template](./pull_request_template.md) - Template for pull requests
- [Code Owners](./CODEOWNERS) - Review assignment rules

## Workflows Overview

### Main CI/CD Pipeline (`main.yml`)

**Purpose:** Automated testing and building for Android and iOS

**Triggers:**
- Push to `develop` → Run tests + Build Android + Build iOS
- PR to `main` or `develop` → Run tests only

**Jobs:**
1. **test** - Run Unity EditMode and PlayMode tests
2. **build-android** - Build Android APK (only on push to develop)
3. **build-ios** - Build iOS Xcode project (only on push to develop)

**Artifacts:**
- Test results (retained 7 days)
- Android APK (retained 14 days)
- iOS Xcode project (retained 14 days)

### PR Quality Checks (`pr-checks.yml`)

**Purpose:** Automated code quality and testing for pull requests

**Triggers:**
- Any PR to `main` or `develop`

**Jobs:**
1. **test-and-report** - Run tests and post results as PR comment
2. **code-quality** - Check for debug logs, TODOs, missing meta files

## Status Badges

Add these to your main README.md:

```markdown
[![CI/CD Pipeline](https://github.com/YOUR_ORG/mamie-cuisine/actions/workflows/main.yml/badge.svg)](https://github.com/YOUR_ORG/mamie-cuisine/actions/workflows/main.yml)
[![PR Checks](https://github.com/YOUR_ORG/mamie-cuisine/actions/workflows/pr-checks.yml/badge.svg)](https://github.com/YOUR_ORG/mamie-cuisine/actions/workflows/pr-checks.yml)
```

Replace `YOUR_ORG/mamie-cuisine` with your actual repository path.

## Required Secrets

### Unity Activation
- `UNITY_LICENSE` - Unity license file content
- `UNITY_EMAIL` - Unity account email
- `UNITY_PASSWORD` - Unity account password

### Android Signing (Optional)
- `ANDROID_KEYSTORE_NAME` - Keystore filename
- `ANDROID_KEYSTORE_BASE64` - Base64-encoded keystore
- `ANDROID_KEYSTORE_PASS` - Keystore password
- `ANDROID_KEYALIAS_NAME` - Key alias name
- `ANDROID_KEYALIAS_PASS` - Key alias password

See [CI_CD_SETUP.md](./CI_CD_SETUP.md) for detailed instructions on obtaining these values.

## Code Owners

The `CODEOWNERS` file automatically assigns reviewers based on changed files:

- All files → `@mamie-cuisine/core-team`
- Scripts → `@mamie-cuisine/gameplay-team` or `@mamie-cuisine/qa-team`
- Data → `@mamie-cuisine/data-team`
- Backend → `@mamie-cuisine/backend-team`
- CI/CD → `@mamie-cuisine/devops-team`

Update team names in `CODEOWNERS` to match your GitHub organization teams.

## Branch Protection

### Recommended Rules for `main`:
- Require PR reviews (1 approval minimum)
- Require status checks: "Run Unity Tests", "Run Tests and Report"
- Require branches up to date before merging
- No force pushes
- No deletions

### Recommended Rules for `develop`:
- Require status checks: "Run Unity Tests"
- Require branches up to date before merging

Configure in: Repository Settings > Branches > Branch protection rules

## Performance Targets

All PRs should be evaluated against these targets:

- **FPS:** 30 FPS stable on Tecno Spark 10
- **APK Size:** < 80 MB
- **RAM Usage:** < 300 MB on budget phones

The Android build job automatically checks APK size and warns if > 80 MB.

## Workflow Files

### `main.yml` - Main CI/CD Pipeline

**Key Features:**
- Unity version 2022.3.x LTS
- Library caching for faster builds
- Parallel test execution (EditMode + PlayMode)
- APK size validation
- Conditional builds (only on push to develop)
- Artifact uploads with retention policies

**Customization Points:**
- Unity version: Line 13
- Build triggers: Lines 3-10
- APK size threshold: Line 110
- Artifact retention: Lines 66, 123, 150

### `pr-checks.yml` - PR Quality Checks

**Key Features:**
- Test result reporting with `dorny/test-reporter`
- Automatic PR comment with test summary
- Code quality checks (debug logs, TODOs, meta files)
- Performance reminder in PR comments

**Customization Points:**
- Unity version: Line 10
- Code quality checks: Lines 121-169

## Troubleshooting

### Common Issues

#### 1. Workflow not triggering
- Check branch names match exactly
- Verify workflow file is in `.github/workflows/`
- Check YAML syntax is valid

#### 2. Unity activation fails
- Verify secrets are correctly set
- Check Unity license is valid
- Ensure license supports Linux platform

#### 3. Tests pass locally but fail in CI
- Check Unity version matches (2022.3.x)
- Verify all test dependencies are committed
- Check for platform-specific code

#### 4. Build artifacts missing
- Check workflow logs for errors
- Verify Unity license for build server
- Ensure builds are not skipped (check conditions)

### Getting Help

1. Review workflow logs in Actions tab
2. Check [CI_CD_SETUP.md](./CI_CD_SETUP.md) troubleshooting section
3. Consult [GameCI Documentation](https://game.ci/docs)
4. Join [GameCI Discord](https://game.ci/discord)

## Cost Management

### GitHub Actions Minutes

**Free Tier (Private Repos):**
- 2,000 minutes/month
- Linux runners: 1x multiplier
- macOS runners: 10x multiplier

**Cost Optimization:**
- Caching enabled (reduces build time 50-80%)
- iOS builds only on push to develop (not PRs)
- Skip CI with `[skip ci]` in commit message for docs

**Example Cost Calculation:**
```
Per push to develop:
- Test job (Linux): ~5 min = 5 minutes
- Android build (Linux): ~10 min = 10 minutes
- iOS build (macOS): ~10 min = 100 minutes (10x multiplier!)
Total: 115 minutes per push
```

### Monitoring Usage
1. Go to Settings > Billing > Plans and usage
2. Check "Actions minutes used this month"
3. Set up billing alerts

## Maintenance

### Regular Updates

**Monthly:**
- Update action versions (checkout, cache, etc.)
- Review and clear old artifacts
- Check for Unity version updates

**Quarterly:**
- Review branch protection rules
- Update CODEOWNERS for team changes
- Audit secrets and rotate if needed

**Annually:**
- Renew Unity license
- Rotate Android keystore (if compromised)
- Review and optimize workflow efficiency

### Version Updates

To update action versions:
```bash
# In workflow files, update:
actions/checkout@v4       → actions/checkout@v5 (when available)
actions/cache@v3          → actions/cache@v4
game-ci/unity-builder@v4  → game-ci/unity-builder@v5

# Test in a feature branch first!
```

## Contributing

When modifying workflows:

1. Create feature branch from `develop`
2. Test workflow changes thoroughly
3. Document any new secrets or requirements
4. Update this README and setup guides
5. Submit PR with workflow test results

## Resources

### Documentation
- [GameCI Documentation](https://game.ci/docs)
- [GitHub Actions Docs](https://docs.github.com/en/actions)
- [Unity Test Framework](https://docs.unity3d.com/Packages/com.unity.test-framework@latest)

### Community
- [GameCI Discord](https://game.ci/discord)
- [GitHub Actions Forum](https://github.community/c/github-actions/41)

### Tools
- [GitHub CLI](https://cli.github.com/)
- [YAML Validator](https://www.yamllint.com/)
- [GitHub Actions Toolkit](https://github.com/actions/toolkit)

---

**Maintained by:** QA & Tooling Team
**Last Updated:** 2026-02-11
**Unity Version:** 2022.3.x LTS
**GameCI Version:** v4
