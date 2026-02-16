using NUnit.Framework;
using MamieCuisine.Core;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode tests for LevelProgressData class.
    /// Tests level progression logic, unlock state, best score/star tracking, and array growth.
    /// Note: LevelManager itself is a Singleton MonoBehaviour, so we test LevelProgressData directly.
    /// </summary>
    [TestFixture]
    public class LevelManagerTests
    {
        private LevelProgressData _progressData;

        [SetUp]
        public void SetUp()
        {
            _progressData = new LevelProgressData();
        }

        [TearDown]
        public void TearDown()
        {
            _progressData = null;
        }

        // =========================
        // Initial State Tests
        // =========================

        [Test]
        public void NewProgressData_HasLevel1Unlocked()
        {
            Assert.AreEqual(1, _progressData.highestUnlockedLevel,
                "New progress data should start with level 1 unlocked");
        }

        [Test]
        public void NewProgressData_TutorialNotCompleted()
        {
            Assert.IsFalse(_progressData.tutorialCompleted,
                "Tutorial should not be marked complete on fresh progress data");
        }

        // =========================
        // RecordResult - Best Score/Stars Tests
        // =========================

        [Test]
        public void RecordResult_Level1_UpdatesBestScore()
        {
            // Arrange & Act
            _progressData.RecordResult(levelNumber: 1, score: 1000, stars: 2);

            // Assert
            Assert.AreEqual(1000, _progressData.GetBestScore(1),
                "Best score should be updated after recording result");
        }

        [Test]
        public void RecordResult_Level1_UpdatesBestStars()
        {
            // Arrange & Act
            _progressData.RecordResult(levelNumber: 1, score: 1000, stars: 2);

            // Assert
            Assert.AreEqual(2, _progressData.GetBestStars(1),
                "Best stars should be updated after recording result");
        }

        [Test]
        public void RecordResult_KeepsBestScore_WhenNewScoreLower()
        {
            // Arrange
            _progressData.RecordResult(levelNumber: 1, score: 1500, stars: 3);

            // Act - record a lower score
            _progressData.RecordResult(levelNumber: 1, score: 1000, stars: 2);

            // Assert
            Assert.AreEqual(1500, _progressData.GetBestScore(1),
                "Best score should remain unchanged when new score is lower");
        }

        [Test]
        public void RecordResult_KeepsBestStars_WhenNewStarsLower()
        {
            // Arrange
            _progressData.RecordResult(levelNumber: 1, score: 1000, stars: 3);

            // Act - record fewer stars
            _progressData.RecordResult(levelNumber: 1, score: 1500, stars: 2);

            // Assert
            Assert.AreEqual(3, _progressData.GetBestStars(1),
                "Best stars should remain unchanged when new stars are lower");
        }

        // =========================
        // Level Unlock Tests
        // =========================

        [Test]
        public void RecordResult_Level1With1Star_UnlocksLevel2()
        {
            // Arrange - start with level 1 unlocked
            Assert.AreEqual(1, _progressData.highestUnlockedLevel);

            // Act - complete level 1 with 1 star
            _progressData.RecordResult(levelNumber: 1, score: 800, stars: 1);

            // Assert
            Assert.AreEqual(2, _progressData.highestUnlockedLevel,
                "Completing level 1 with 1+ stars should unlock level 2");
        }

        [Test]
        public void RecordResult_Level1With0Stars_DoesNotUnlockLevel2()
        {
            // Arrange - start with level 1 unlocked
            Assert.AreEqual(1, _progressData.highestUnlockedLevel);

            // Act - complete level 1 with 0 stars (failed)
            _progressData.RecordResult(levelNumber: 1, score: 100, stars: 0);

            // Assert
            Assert.AreEqual(1, _progressData.highestUnlockedLevel,
                "Completing level 1 with 0 stars should NOT unlock level 2");
        }

        [Test]
        public void RecordResult_Level3_UnlocksLevel4()
        {
            // Arrange - manually unlock up to level 3
            _progressData.RecordResult(levelNumber: 1, score: 1000, stars: 2);
            _progressData.RecordResult(levelNumber: 2, score: 1000, stars: 2);
            Assert.AreEqual(3, _progressData.highestUnlockedLevel);

            // Act - complete level 3
            _progressData.RecordResult(levelNumber: 3, score: 1000, stars: 1);

            // Assert
            Assert.AreEqual(4, _progressData.highestUnlockedLevel,
                "Completing level 3 with 1+ stars should unlock level 4");
        }

        // =========================
        // GetBestScore/GetBestStars - Unplayed Levels
        // =========================

        [Test]
        public void GetBestScore_UnplayedLevel_Returns0()
        {
            // Arrange - level 5 has never been played

            // Act
            int score = _progressData.GetBestScore(5);

            // Assert
            Assert.AreEqual(0, score,
                "GetBestScore should return 0 for levels that have never been completed");
        }

        [Test]
        public void GetBestStars_UnplayedLevel_Returns0()
        {
            // Arrange - level 5 has never been played

            // Act
            int stars = _progressData.GetBestStars(5);

            // Assert
            Assert.AreEqual(0, stars,
                "GetBestStars should return 0 for levels that have never been completed");
        }

        // =========================
        // Multiple Attempts
        // =========================

        [Test]
        public void RecordResult_MultipleAttempts_KeepsBest()
        {
            // Arrange & Act - multiple attempts on level 1
            _progressData.RecordResult(levelNumber: 1, score: 800, stars: 1);
            _progressData.RecordResult(levelNumber: 1, score: 1200, stars: 2);
            _progressData.RecordResult(levelNumber: 1, score: 1000, stars: 3);

            // Assert - best score is 1200 (middle attempt), best stars is 3 (last attempt)
            Assert.AreEqual(1200, _progressData.GetBestScore(1),
                "Best score should be 1200 across all attempts");
            Assert.AreEqual(3, _progressData.GetBestStars(1),
                "Best stars should be 3 across all attempts");
        }

        // =========================
        // Array Growth Tests
        // =========================

        [Test]
        public void RecordResult_SkippedLevels_ArrayGrowsCorrectly()
        {
            // Arrange - record level 5 result first (skip levels 1-4)

            // Act
            _progressData.RecordResult(levelNumber: 5, score: 2000, stars: 3);

            // Assert - arrays should grow to accommodate level 5 (index 4)
            Assert.GreaterOrEqual(_progressData.bestScores.Count, 5,
                "bestScores array should grow to at least 5 elements");
            Assert.GreaterOrEqual(_progressData.bestStars.Count, 5,
                "bestStars array should grow to at least 5 elements");
            Assert.AreEqual(2000, _progressData.GetBestScore(5),
                "GetBestScore(5) should return the recorded score");
            Assert.AreEqual(3, _progressData.GetBestStars(5),
                "GetBestStars(5) should return the recorded stars");
        }

        // =========================
        // Tutorial Completion
        // =========================

        [Test]
        public void MarkTutorialCompleted_SetsFlagTrue()
        {
            // Arrange
            Assert.IsFalse(_progressData.tutorialCompleted);

            // Act
            _progressData.tutorialCompleted = true;

            // Assert
            Assert.IsTrue(_progressData.tutorialCompleted,
                "tutorialCompleted flag should be true after marking");
        }

        // =========================
        // Edge Case: Already Unlocked Doesn't Regress
        // =========================

        [Test]
        public void RecordResult_AlreadyUnlocked_DoesNotRegress()
        {
            // Arrange - unlock up to level 5
            _progressData.RecordResult(levelNumber: 1, score: 1000, stars: 2);
            _progressData.RecordResult(levelNumber: 2, score: 1000, stars: 2);
            _progressData.RecordResult(levelNumber: 3, score: 1000, stars: 2);
            _progressData.RecordResult(levelNumber: 4, score: 1000, stars: 2);
            Assert.AreEqual(5, _progressData.highestUnlockedLevel);

            // Act - record a result for level 2 (already unlocked and passed)
            _progressData.RecordResult(levelNumber: 2, score: 1500, stars: 3);

            // Assert
            Assert.AreEqual(5, _progressData.highestUnlockedLevel,
                "Recording result for an already-passed level should not reduce highest unlocked level");
        }
    }
}
