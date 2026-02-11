using NUnit.Framework;
using System;
using UnityEngine;
using UnityEngine.TestTools;
using MamieCuisine.Core;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode unit tests for the GameEvents event bus system.
    /// Tests subscription, unsubscription, publishing, and event isolation.
    /// </summary>
    [TestFixture]
    public class GameEventsTests
    {
        #region Test Event Structs

        private struct TestEventA
        {
            public int Value;
            public string Message;
        }

        private struct TestEventB
        {
            public float Data;
        }

        #endregion

        #region Setup and Teardown

        [SetUp]
        public void Setup()
        {
            // Clear all subscriptions before each test to ensure clean state
            GameEvents.ClearAll();
        }

        [TearDown]
        public void TearDown()
        {
            // Clear all subscriptions after each test to prevent cross-test contamination
            GameEvents.ClearAll();
        }

        #endregion

        #region Subscription Tests

        [Test]
        public void Subscribe_AddsHandler_IncreasesCount()
        {
            // Arrange
            int callCount = 0;
            void Handler(TestEventA e) { callCount++; }

            // Act
            GameEvents.Subscribe<TestEventA>(Handler);

            // Assert
            Assert.AreEqual(1, GameEvents.GetSubscriberCount<TestEventA>(),
                "Subscriber count should be 1 after subscribing one handler.");
        }

        [Test]
        public void Subscribe_SameHandlerTwice_InvokesTwice()
        {
            // Arrange
            int callCount = 0;
            void Handler(TestEventA e) { callCount++; }

            // Act
            GameEvents.Subscribe<TestEventA>(Handler);
            GameEvents.Subscribe<TestEventA>(Handler); // Subscribe same handler twice
            GameEvents.Publish(new TestEventA { Value = 42, Message = "Test" });

            // Assert
            Assert.AreEqual(2, callCount,
                "Handler should be invoked twice when subscribed twice.");
            Assert.AreEqual(2, GameEvents.GetSubscriberCount<TestEventA>(),
                "Subscriber count should be 2 when same handler is subscribed twice.");
        }

        [Test]
        public void Subscribe_MultipleHandlers_AllInvoked()
        {
            // Arrange
            int callCount1 = 0;
            int callCount2 = 0;
            int callCount3 = 0;
            void Handler1(TestEventA e) { callCount1++; }
            void Handler2(TestEventA e) { callCount2++; }
            void Handler3(TestEventA e) { callCount3++; }

            // Act
            GameEvents.Subscribe<TestEventA>(Handler1);
            GameEvents.Subscribe<TestEventA>(Handler2);
            GameEvents.Subscribe<TestEventA>(Handler3);
            GameEvents.Publish(new TestEventA { Value = 100, Message = "Multi" });

            // Assert
            Assert.AreEqual(1, callCount1, "Handler1 should be invoked once.");
            Assert.AreEqual(1, callCount2, "Handler2 should be invoked once.");
            Assert.AreEqual(1, callCount3, "Handler3 should be invoked once.");
            Assert.AreEqual(3, GameEvents.GetSubscriberCount<TestEventA>(),
                "Subscriber count should be 3.");
        }

        #endregion

        #region Unsubscription Tests

        [Test]
        public void Unsubscribe_RemovesHandler_DecreasesCount()
        {
            // Arrange
            int callCount = 0;
            void Handler(TestEventA e) { callCount++; }
            GameEvents.Subscribe<TestEventA>(Handler);

            // Act
            GameEvents.Unsubscribe<TestEventA>(Handler);

            // Assert
            Assert.AreEqual(0, GameEvents.GetSubscriberCount<TestEventA>(),
                "Subscriber count should be 0 after unsubscribing the only handler.");
        }

        [Test]
        public void Unsubscribe_NonExistentHandler_DoesNotThrow()
        {
            // Arrange
            void Handler(TestEventA e) { }

            // Act & Assert
            Assert.DoesNotThrow(() => GameEvents.Unsubscribe<TestEventA>(Handler),
                "Unsubscribing a non-existent handler should not throw.");
        }

        [Test]
        public void Unsubscribe_OneOfMultipleHandlers_OnlyRemovesSpecifiedHandler()
        {
            // Arrange
            int callCount1 = 0;
            int callCount2 = 0;
            void Handler1(TestEventA e) { callCount1++; }
            void Handler2(TestEventA e) { callCount2++; }
            GameEvents.Subscribe<TestEventA>(Handler1);
            GameEvents.Subscribe<TestEventA>(Handler2);

            // Act
            GameEvents.Unsubscribe<TestEventA>(Handler1);
            GameEvents.Publish(new TestEventA { Value = 50, Message = "Partial" });

            // Assert
            Assert.AreEqual(0, callCount1, "Handler1 should not be invoked after unsubscribe.");
            Assert.AreEqual(1, callCount2, "Handler2 should still be invoked.");
            Assert.AreEqual(1, GameEvents.GetSubscriberCount<TestEventA>(),
                "Subscriber count should be 1 after removing one of two handlers.");
        }

        #endregion

        #region Publishing Tests

        [Test]
        public void Publish_InvokesAllSubscribers()
        {
            // Arrange
            int sum = 0;
            void Handler1(TestEventA e) { sum += e.Value; }
            void Handler2(TestEventA e) { sum += e.Value * 2; }
            GameEvents.Subscribe<TestEventA>(Handler1);
            GameEvents.Subscribe<TestEventA>(Handler2);

            // Act
            GameEvents.Publish(new TestEventA { Value = 10, Message = "Test" });

            // Assert
            Assert.AreEqual(30, sum, "Sum should be 10 + 20 = 30 (Handler1: +10, Handler2: +20).");
        }

        [Test]
        public void Publish_PassesCorrectData()
        {
            // Arrange
            TestEventA receivedEvent = default;
            void Handler(TestEventA e) { receivedEvent = e; }
            GameEvents.Subscribe<TestEventA>(Handler);

            // Act
            var sentEvent = new TestEventA { Value = 777, Message = "CorrectData" };
            GameEvents.Publish(sentEvent);

            // Assert
            Assert.AreEqual(777, receivedEvent.Value, "Event Value should match sent data.");
            Assert.AreEqual("CorrectData", receivedEvent.Message, "Event Message should match sent data.");
        }

        [Test]
        public void Publish_WithNoSubscribers_DoesNotThrow()
        {
            // Arrange
            var testEvent = new TestEventA { Value = 123, Message = "NoSub" };

            // Act & Assert
            Assert.DoesNotThrow(() => GameEvents.Publish(testEvent),
                "Publishing an event with no subscribers should not throw.");
        }

        [Test]
        public void Publish_ExceptionInHandler_DoesNotStopOthers()
        {
            // Arrange
            int callCount1 = 0;
            int callCount2 = 0;
            void Handler1(TestEventA e) { callCount1++; }
            void HandlerWithException(TestEventA e) { throw new InvalidOperationException("Test exception"); }
            void Handler2(TestEventA e) { callCount2++; }

            GameEvents.Subscribe<TestEventA>(Handler1);
            GameEvents.Subscribe<TestEventA>(HandlerWithException);
            GameEvents.Subscribe<TestEventA>(Handler2);

            // Act
            // Expect the error log from the exception handler
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(".*GameEvents.*Exception.*TestEventA.*"));
            GameEvents.Publish(new TestEventA { Value = 99, Message = "Exception" });

            // Assert
            Assert.AreEqual(1, callCount1, "Handler1 should be invoked despite exception in HandlerWithException.");
            Assert.AreEqual(1, callCount2, "Handler2 should be invoked despite exception in HandlerWithException.");
        }

        #endregion

        #region Event Type Isolation Tests

        [Test]
        public void MultipleEventTypes_AreIndependent()
        {
            // Arrange
            int callCountA = 0;
            int callCountB = 0;
            void HandlerA(TestEventA e) { callCountA++; }
            void HandlerB(TestEventB e) { callCountB++; }

            GameEvents.Subscribe<TestEventA>(HandlerA);
            GameEvents.Subscribe<TestEventB>(HandlerB);

            // Act
            GameEvents.Publish(new TestEventA { Value = 1, Message = "A" });
            GameEvents.Publish(new TestEventB { Data = 2.5f });

            // Assert
            Assert.AreEqual(1, callCountA, "HandlerA should be invoked once for TestEventA.");
            Assert.AreEqual(1, callCountB, "HandlerB should be invoked once for TestEventB.");
            Assert.AreEqual(1, GameEvents.GetSubscriberCount<TestEventA>(),
                "TestEventA should have 1 subscriber.");
            Assert.AreEqual(1, GameEvents.GetSubscriberCount<TestEventB>(),
                "TestEventB should have 1 subscriber.");
        }

        [Test]
        public void Publish_OnlyInvokesSubscribersOfMatchingType()
        {
            // Arrange
            int callCountA = 0;
            int callCountB = 0;
            void HandlerA(TestEventA e) { callCountA++; }
            void HandlerB(TestEventB e) { callCountB++; }

            GameEvents.Subscribe<TestEventA>(HandlerA);
            GameEvents.Subscribe<TestEventB>(HandlerB);

            // Act
            GameEvents.Publish(new TestEventA { Value = 1, Message = "Only A" });

            // Assert
            Assert.AreEqual(1, callCountA, "HandlerA should be invoked.");
            Assert.AreEqual(0, callCountB, "HandlerB should NOT be invoked for TestEventA.");
        }

        #endregion

        #region ClearAll Tests

        [Test]
        public void ClearAll_RemovesAllSubscriptions()
        {
            // Arrange
            int callCountA = 0;
            int callCountB = 0;
            void HandlerA(TestEventA e) { callCountA++; }
            void HandlerB(TestEventB e) { callCountB++; }

            GameEvents.Subscribe<TestEventA>(HandlerA);
            GameEvents.Subscribe<TestEventB>(HandlerB);

            // Act
            GameEvents.ClearAll();
            GameEvents.Publish(new TestEventA { Value = 1, Message = "After Clear" });
            GameEvents.Publish(new TestEventB { Data = 2.5f });

            // Assert
            Assert.AreEqual(0, callCountA, "HandlerA should NOT be invoked after ClearAll.");
            Assert.AreEqual(0, callCountB, "HandlerB should NOT be invoked after ClearAll.");
            Assert.AreEqual(0, GameEvents.GetSubscriberCount<TestEventA>(),
                "TestEventA subscriber count should be 0 after ClearAll.");
            Assert.AreEqual(0, GameEvents.GetSubscriberCount<TestEventB>(),
                "TestEventB subscriber count should be 0 after ClearAll.");
        }

        #endregion

        #region GetSubscriberCount Tests

        [Test]
        public void GetSubscriberCount_ReturnsZero_WhenNoSubscribers()
        {
            // Act & Assert
            Assert.AreEqual(0, GameEvents.GetSubscriberCount<TestEventA>(),
                "Subscriber count should be 0 when no handlers are subscribed.");
        }

        [Test]
        public void GetSubscriberCount_ReturnsCorrectCount_AfterMultipleSubscriptions()
        {
            // Arrange
            void Handler1(TestEventA e) { }
            void Handler2(TestEventA e) { }
            void Handler3(TestEventA e) { }

            // Act
            GameEvents.Subscribe<TestEventA>(Handler1);
            GameEvents.Subscribe<TestEventA>(Handler2);
            GameEvents.Subscribe<TestEventA>(Handler3);

            // Assert
            Assert.AreEqual(3, GameEvents.GetSubscriberCount<TestEventA>(),
                "Subscriber count should be 3 after subscribing three handlers.");
        }

        [Test]
        public void GetSubscriberCount_UpdatesCorrectly_AfterUnsubscribe()
        {
            // Arrange
            void Handler1(TestEventA e) { }
            void Handler2(TestEventA e) { }
            GameEvents.Subscribe<TestEventA>(Handler1);
            GameEvents.Subscribe<TestEventA>(Handler2);

            // Act
            GameEvents.Unsubscribe<TestEventA>(Handler1);

            // Assert
            Assert.AreEqual(1, GameEvents.GetSubscriberCount<TestEventA>(),
                "Subscriber count should be 1 after unsubscribing one of two handlers.");
        }

        #endregion
    }
}
