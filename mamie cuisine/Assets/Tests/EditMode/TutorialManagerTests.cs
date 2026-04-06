using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Data;
using MamieCuisine.Gameplay;
using MamieCuisine.Core;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode tests for TutorialManager and TutorialStep.
    /// Tests step filtering, phase management, step advancement, and event publishing.
    /// Creates a GameObject with TutorialManager component for testing MonoBehaviour methods.
    /// </summary>
    [TestFixture]
    public class TutorialManagerTests
    {
        private GameObject _go;
        private TutorialManager _manager;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("TutorialManagerTest");
            _manager = _go.AddComponent<TutorialManager>();
            GameEvents.ClearAll();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            GameEvents.ClearAll();
        }

        // =========================
        // TutorialStep Tests
        // =========================

        [Test]
        public void TutorialStep_DefaultValues_AreCorrect()
        {
            // Arrange & Act
            TutorialStep step = new TutorialStep();

            // Assert
            Assert.AreEqual(3f, step.autoAdvanceDelay,
                "TutorialStep should have default autoAdvanceDelay of 3 seconds");
        }

        // =========================
        // SetSteps Tests
        // =========================

        [Test]
        public void SetSteps_StoresSteps()
        {
            // Arrange
            List<TutorialStep> steps = new List<TutorialStep>
            {
                new TutorialStep { message = "Test step 1", phase = "Market" },
                new TutorialStep { message = "Test step 2", phase = "Kitchen" }
            };

            // Act
            _manager.SetSteps(steps);
            _manager.StartPhase("Market");

            // Assert - if steps were stored, StartPhase should activate
            Assert.IsTrue(_manager.IsActive,
                "After SetSteps and StartPhase with matching phase, IsActive should be true");
        }

        // =========================
        // StartPhase - Filtering Tests
        // =========================

        [Test]
        public void StartPhase_Market_FiltersCorrectly()
        {
            // Arrange - 3 market steps + 2 kitchen steps
            List<TutorialStep> steps = new List<TutorialStep>
            {
                new TutorialStep { message = "Market 1", phase = "Market" },
                new TutorialStep { message = "Market 2", phase = "Market" },
                new TutorialStep { message = "Kitchen 1", phase = "Kitchen" },
                new TutorialStep { message = "Market 3", phase = "Market" },
                new TutorialStep { message = "Kitchen 2", phase = "Kitchen" }
            };

            // Act
            _manager.SetSteps(steps);
            _manager.StartPhase("Market");

            // Assert
            Assert.IsTrue(_manager.IsActive, "Tutorial should be active after starting Market phase");
            Assert.AreEqual(0, _manager.CurrentStepIndex, "Should start at step index 0");
            Assert.IsNotNull(_manager.CurrentStep, "CurrentStep should not be null");
            Assert.AreEqual("Market", _manager.CurrentStep.phase, "Current step should be a Market phase step");
        }

        [Test]
        public void StartPhase_NoSteps_DoesNotActivate()
        {
            // Arrange - only market steps
            List<TutorialStep> steps = new List<TutorialStep>
            {
                new TutorialStep { message = "Market 1", phase = "Market" },
                new TutorialStep { message = "Market 2", phase = "Market" }
            };

            // Act
            _manager.SetSteps(steps);
            _manager.StartPhase("Kitchen"); // Start Kitchen phase with no Kitchen steps

            // Assert
            Assert.IsFalse(_manager.IsActive,
                "Tutorial should NOT be active when starting a phase with no matching steps");
        }

        // =========================
        // AdvanceStep Tests
        // =========================

        [Test]
        public void AdvanceStep_MovesToNextStep()
        {
            // Arrange - 2 market steps
            List<TutorialStep> steps = new List<TutorialStep>
            {
                new TutorialStep { message = "Step 1", phase = "Market" },
                new TutorialStep { message = "Step 2", phase = "Market" }
            };
            _manager.SetSteps(steps);
            _manager.StartPhase("Market");
            Assert.AreEqual(0, _manager.CurrentStepIndex);

            // Act
            _manager.AdvanceStep();

            // Assert
            Assert.AreEqual(1, _manager.CurrentStepIndex,
                "AdvanceStep should move from index 0 to index 1");
            Assert.AreEqual("Step 2", _manager.CurrentStep.message,
                "CurrentStep should now be Step 2");
        }

        [Test]
        public void AdvanceStep_OnLastStep_EndsPhase()
        {
            // Arrange - 1 step only
            List<TutorialStep> steps = new List<TutorialStep>
            {
                new TutorialStep { message = "Only step", phase = "Market" }
            };
            _manager.SetSteps(steps);
            _manager.StartPhase("Market");
            Assert.IsTrue(_manager.IsActive);

            // Act
            _manager.AdvanceStep();

            // Assert
            Assert.IsFalse(_manager.IsActive,
                "AdvanceStep on the last step should end the phase and deactivate tutorial");
            Assert.AreEqual(-1, _manager.CurrentStepIndex,
                "CurrentStepIndex should be -1 after ending phase");
        }

        // =========================
        // EndPhase Tests
        // =========================

        [Test]
        public void EndPhase_DeactivatesTutorial()
        {
            // Arrange
            List<TutorialStep> steps = new List<TutorialStep>
            {
                new TutorialStep { message = "Step 1", phase = "Market" }
            };
            _manager.SetSteps(steps);
            _manager.StartPhase("Market");
            Assert.IsTrue(_manager.IsActive);

            // Act
            _manager.EndPhase();

            // Assert
            Assert.IsFalse(_manager.IsActive,
                "EndPhase should set IsActive to false");
            Assert.AreEqual(-1, _manager.CurrentStepIndex,
                "CurrentStepIndex should be -1 after EndPhase");
        }

        // =========================
        // OnMatchMade - waitForMatch Tests
        // =========================

        [Test]
        public void OnMatchMade_WhenWaiting_AdvancesStep()
        {
            // Arrange - step with waitForMatch = true
            List<TutorialStep> steps = new List<TutorialStep>
            {
                new TutorialStep { message = "Match step", phase = "Market", requiredAction = TutorialActionType.WaitForMatch },
                new TutorialStep { message = "Next step", phase = "Market" }
            };
            _manager.SetSteps(steps);
            _manager.StartPhase("Market");
            Assert.AreEqual(0, _manager.CurrentStepIndex);
            Assert.IsTrue(_manager.IsWaitingForMatch, "Should be waiting for match");

            // Act
            _manager.OnMatchMade();

            // Assert
            Assert.AreEqual(1, _manager.CurrentStepIndex,
                "OnMatchMade should advance to next step when waiting for match");
        }

        [Test]
        public void OnMatchMade_WhenNotWaiting_DoesNothing()
        {
            // Arrange - step with waitForMatch = false
            List<TutorialStep> steps = new List<TutorialStep>
            {
                new TutorialStep { message = "No wait step", phase = "Market", requiredAction = TutorialActionType.None },
                new TutorialStep { message = "Next step", phase = "Market" }
            };
            _manager.SetSteps(steps);
            _manager.StartPhase("Market");
            Assert.AreEqual(0, _manager.CurrentStepIndex);
            Assert.IsFalse(_manager.IsWaitingForMatch, "Should NOT be waiting for match");

            // Act
            _manager.OnMatchMade();

            // Assert
            Assert.AreEqual(0, _manager.CurrentStepIndex,
                "OnMatchMade should NOT advance step when not waiting for match");
        }

        // =========================
        // Event Publishing Tests
        // =========================

        [Test]
        public void PublishesEvent_OnStepChange()
        {
            // Arrange
            bool eventReceived = false;
            int receivedStepIndex = -999;
            string receivedMessage = "";

            GameEvents.Subscribe<GameEvents.TutorialStepChangedEvent>(evt =>
            {
                eventReceived = true;
                receivedStepIndex = evt.StepIndex;
                receivedMessage = evt.StepMessage;
            });

            List<TutorialStep> steps = new List<TutorialStep>
            {
                new TutorialStep { message = "Test message", phase = "Market" }
            };

            // Act
            _manager.SetSteps(steps);
            _manager.StartPhase("Market");

            // Assert
            Assert.IsTrue(eventReceived,
                "TutorialStepChangedEvent should be published when starting phase");
            Assert.AreEqual(0, receivedStepIndex,
                "Event should contain step index 0");
            Assert.AreEqual("Test message", receivedMessage,
                "Event should contain the step message");
        }
    }
}
