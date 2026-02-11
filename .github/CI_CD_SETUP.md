# CI/CD Setup Guide for Mamie Cuisine

## Overview

This project uses [GameCI](https://game.ci/) with GitHub Actions for continuous integration and deployment. The pipeline automatically runs tests and builds the game for Android and iOS platforms.

## Workflows

### 1. Main CI/CD Pipeline (`main.yml`)

**Triggers:**
- Push to `develop` branch
- Pull requests to `main` or `develop` branches

**Jobs:**

#### Test Job
- Runs on: `ubuntu-latest`
- Executes EditMode and PlayMode Unity tests
- Uploads test results as artifacts
- Required to pass before builds can proceed

#### Build Android Job
- Runs on: `ubuntu-latest`
- Only triggers on push to `develop` (not on PRs)
- Builds Android APK
- Checks APK size and warns if > 80 MB
- Uploads APK artifact (retained for 14 days)

#### Build iOS Job
- Runs on: `macos-latest`
- Only triggers on push to `develop` (not on PRs)
- Builds Xcode project for iOS
- Uploads Xcode project artifact (retained for 14 days)

### 2. PR Quality Checks (`pr-checks.yml`)

**Triggers:**
- Pull requests to `main` or `develop`

**Jobs:**

#### Test and Report
- Runs Unity tests (EditMode and PlayMode)
- Publishes test results using `dorny/test-reporter`
- Adds test summary comment to PR
- Includes performance targets reminder

#### Code Quality
- Checks for Debug.Log statements in production code
- Counts TODO comments
- Validates Unity .meta files are present

## Required GitHub Secrets

Configure these secrets in your GitHub repository settings (Settings > Secrets and variables > Actions):

### Unity License Secrets

```
UNITY_LICENSE      # Your Unity license file content (base64 encoded or raw)
UNITY_EMAIL        # Email associated with Unity account
UNITY_PASSWORD     # Password for Unity account
```

#### How to Get Unity License

**Option 1: Personal License (Free)**
1. Install Unity Hub and activate personal license
2. Find license file:
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - Mac: `/Library/Application Support/Unity/Unity_lic.ulf`
   - Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`
3. Copy entire file content to `UNITY_LICENSE` secret

**Option 2: Professional License**
1. Request a Unity license file from your Unity account
2. Use the `.ulf` file content as the secret

**Option 3: Using Game-CI Activation**
Follow the [official GameCI activation guide](https://game.ci/docs/github/activation)

### Android Signing Secrets (for release builds)

```
ANDROID_KEYSTORE_NAME       # Name of your keystore file (e.g., "user.keystore")
ANDROID_KEYSTORE_BASE64     # Keystore file encoded in base64
ANDROID_KEYSTORE_PASS       # Keystore password
ANDROID_KEYALIAS_NAME       # Key alias name
ANDROID_KEYALIAS_PASS       # Key alias password
```

#### How to Create Android Keystore

```bash
# Generate new keystore
keytool -genkey -v -keystore mamie-cuisine.keystore \
  -alias mamie_cuisine_key \
  -keyalg RSA -keysize 2048 -validity 10000

# Convert to base64 for GitHub secret
base64 mamie-cuisine.keystore > keystore.base64.txt
# Copy content of keystore.base64.txt to ANDROID_KEYSTORE_BASE64 secret
```

**Important:** Store your keystore file securely! If lost, you cannot update your app on Play Store.

## Setting Up Secrets

### Via GitHub Web UI
1. Go to your repository on GitHub
2. Click Settings > Secrets and variables > Actions
3. Click "New repository secret"
4. Add each secret with its name and value

### Via GitHub CLI
```bash
gh secret set UNITY_EMAIL -b "your-email@example.com"
gh secret set UNITY_PASSWORD -b "your-password"
gh secret set UNITY_LICENSE < path/to/Unity_lic.ulf

# For base64 encoded keystore
gh secret set ANDROID_KEYSTORE_BASE64 < keystore.base64.txt
gh secret set ANDROID_KEYSTORE_NAME -b "mamie-cuisine.keystore"
gh secret set ANDROID_KEYSTORE_PASS -b "your-keystore-password"
gh secret set ANDROID_KEYALIAS_NAME -b "mamie_cuisine_key"
gh secret set ANDROID_KEYALIAS_PASS -b "your-alias-password"
```

## Unity Project Configuration

### Required Settings in Unity

#### 1. Set Build Number and Version
Edit `ProjectSettings/ProjectSettings.asset` or in Unity Editor:
- File > Build Settings > Player Settings
- Set Version: `1.0.0`
- Set Bundle Version Code (Android): `1`
- Set Build Number (iOS): `1`

#### 2. Configure Android Build Settings
- Minimum API Level: API 24 (Android 7.0)
- Target API Level: API 33+ (required by Play Store)
- Scripting Backend: IL2CPP (for better performance)
- Target Architectures: ARM64 (required by Play Store)

#### 3. Configure iOS Build Settings
- Target minimum iOS Version: 13.0
- Architecture: ARM64

### Unity Test Framework Setup

Ensure Unity Test Framework is installed:
1. Window > Package Manager
2. Unity Registry > Test Framework > Install

Create assembly definitions for tests:
```
Assets/_Project/Tests/EditMode/EditModeTests.asmdef
Assets/_Project/Tests/PlayMode/PlayModeTests.asmdef
```

## Caching Strategy

The workflows use GitHub Actions cache to speed up builds:
- Unity Library folder is cached per platform
- Cache key based on Assets, Packages, and ProjectSettings hashes
- Significantly reduces build times on subsequent runs

## Branch Protection Rules

### Recommended Settings for `main` branch:
1. Go to Settings > Branches > Add rule
2. Branch name pattern: `main`
3. Enable:
   - Require pull request reviews before merging (1 approval)
   - Require status checks to pass before merging
     - Check: `Run Unity Tests`
     - Check: `Run Tests and Report`
   - Require branches to be up to date before merging
   - Do not allow bypassing the above settings

### Recommended Settings for `develop` branch:
1. Branch name pattern: `develop`
2. Enable:
   - Require status checks to pass before merging
     - Check: `Run Unity Tests`
   - Require branches to be up to date before merging

## Artifacts

### Test Results
- Retained for: 7 days
- Location: Actions > Workflow run > Artifacts
- Contains: EditMode and PlayMode test XML results

### Android APK
- Retained for: 14 days
- Location: Actions > Workflow run > Artifacts
- Name: `android-apk-{commit-sha}`

### iOS Xcode Project
- Retained for: 14 days
- Location: Actions > Workflow run > Artifacts
- Name: `ios-xcode-{commit-sha}`

## Performance Monitoring

The Android build job includes automatic APK size checking:
- Target: < 80 MB (for budget phones)
- Warning triggered if APK exceeds 80 MB
- Check build logs for exact size

### To Reduce APK Size:
1. Use TextMeshPro instead of Unity UI Text
2. Compress textures (ASTC for Android)
3. Enable "Strip Engine Code" in build settings
4. Use addressables for large assets
5. Remove unused assets before build

## Troubleshooting

### Tests Failing in CI but Pass Locally
- Check Unity version matches (2022.3.x LTS)
- Ensure all test dependencies are committed
- Check for platform-specific issues (Unity runs on Linux in CI)

### Build Artifacts Not Generated
- Verify all secrets are correctly configured
- Check workflow logs for Unity activation errors
- Ensure Unity license is valid and not expired

### Android Build Failing
- Verify keystore secrets are correct
- Check Android SDK/NDK versions in Unity
- Ensure IL2CPP is properly configured

### iOS Build Failing
- Ensure running on `macos-latest` runner
- Check Xcode version compatibility
- Verify iOS build settings in Unity

### License Activation Issues
- If personal license: ensure it's activated for Linux platform
- If pro license: verify it supports build server usage
- Consider using Unity Build Server license

## Local Testing Before Push

```bash
# Run tests locally
/Applications/Unity/Hub/Editor/2022.3.x/Unity.app/Contents/MacOS/Unity \
  -runTests \
  -batchmode \
  -projectPath "/Users/arnaudkossea/development/Mamie cuisine" \
  -testResults test-results.xml \
  -testPlatform EditMode

# Build Android locally
/Applications/Unity/Hub/Editor/2022.3.x/Unity.app/Contents/MacOS/Unity \
  -quit \
  -batchmode \
  -projectPath "/Users/arnaudkossea/development/Mamie cuisine" \
  -buildTarget Android \
  -executeMethod BuildScript.BuildAndroid
```

## Cost Considerations

### GitHub Actions Free Tier
- 2,000 minutes/month for private repos
- Unlimited for public repos
- Linux runners: 1x multiplier
- macOS runners: 10x multiplier (iOS builds are expensive!)

### Optimization Tips
1. Only run iOS builds on develop, not on every PR
2. Use caching aggressively
3. Skip builds on documentation-only changes
4. Consider weekly iOS builds instead of every push

## Resources

- [GameCI Documentation](https://game.ci/docs)
- [Unity Test Framework Manual](https://docs.unity3d.com/Packages/com.unity.test-framework@latest)
- [GitHub Actions Documentation](https://docs.github.com/en/actions)
- [Unity Cloud Build Alternative](https://unity.com/products/cloud-build)

## Support

For CI/CD issues:
1. Check workflow logs in GitHub Actions tab
2. Review this documentation
3. Consult GameCI Discord: https://game.ci/discord
4. Open issue in project repository

---

**Last Updated:** 2026-02-11
**Unity Version:** 2022.3.x LTS
**GameCI Actions Version:** v4
