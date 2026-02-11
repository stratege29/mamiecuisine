# Pull Request

## Description
<!-- Provide a clear and concise description of what this PR does -->


## Related Issues
<!-- Link to related issues using #issue_number -->
Closes #

## Type of Change
<!-- Mark the relevant option with an 'x' -->

- [ ] Bug fix (non-breaking change which fixes an issue)
- [ ] New feature (non-breaking change which adds functionality)
- [ ] Breaking change (fix or feature that would cause existing functionality to not work as expected)
- [ ] Performance improvement
- [ ] Code refactoring
- [ ] Documentation update
- [ ] Test additions or improvements
- [ ] Build/CI configuration change

## Areas Affected
<!-- Mark all that apply with an 'x' -->

- [ ] Core Gameplay (match-3 mechanics)
- [ ] UI/UX
- [ ] Audio System
- [ ] Data/Economy (Cauris, progression)
- [ ] Backend Integration
- [ ] Build Configuration
- [ ] Tests

## Testing Checklist
<!-- All items must be checked before merging -->

- [ ] All EditMode tests pass locally
- [ ] All PlayMode tests pass locally
- [ ] No compiler errors or warnings
- [ ] Code follows project coding conventions
- [ ] Added tests for new functionality (if applicable)
- [ ] Updated documentation (if applicable)
- [ ] Tested on target device (if applicable)
- [ ] No performance regressions

## Performance Impact
<!-- Describe any performance implications -->

**FPS Impact:**
<!-- e.g., "No measurable impact" or "Improved by 5 FPS on Tecno Spark 10" -->

**Memory Impact:**
<!-- e.g., "No change" or "Added 2 MB to heap" -->

**Build Size Impact:**
<!-- e.g., "No change" or "Added 500 KB to APK" -->

## Mobile Testing (if applicable)
<!-- Check if tested on target budget phones -->

- [ ] Tested on Tecno Spark 10 (or equivalent)
- [ ] Tested on Infinix Hot 12 (or equivalent)
- [ ] Maintains 30 FPS target
- [ ] RAM usage stays under 300 MB
- [ ] APK size impact documented

## Screenshots/Video
<!-- Add screenshots or video demonstrating the changes, especially for UI changes -->


## Additional Notes
<!-- Any additional context, edge cases, or concerns for reviewers -->


## Reviewer Checklist
<!-- For reviewers to fill out -->

- [ ] Code quality and readability
- [ ] Proper error handling
- [ ] No hardcoded values (uses ScriptableObjects/config)
- [ ] Follows Unity best practices
- [ ] Event Bus usage is correct (if applicable)
- [ ] Singleton patterns used appropriately
- [ ] No memory leaks (event unsubscription, proper cleanup)
- [ ] Performance considerations addressed

---

**Reminder:** This project targets budget phones in West Africa. Every optimization matters!
