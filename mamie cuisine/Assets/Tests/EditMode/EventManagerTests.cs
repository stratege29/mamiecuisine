using NUnit.Framework;
using MamieCuisine.Core;

[TestFixture]
public class EventManagerTests
{
    [SetUp]
    public void Setup()
    {
        GameEvents.ClearAll();
    }

    [TearDown]
    public void TearDown()
    {
        GameEvents.ClearAll();
    }

    [Test]
    public void EventsListUpdatedEvent_HasActiveEventCount()
    {
        var evt = new GameEvents.EventsListUpdatedEvent { ActiveEventCount = 3 };
        Assert.AreEqual(3, evt.ActiveEventCount);
    }

    [Test]
    public void EventProgressUpdatedEvent_TracksProgress()
    {
        var evt = new GameEvents.EventProgressUpdatedEvent
        {
            EventKey = "plat_semaine_alloco",
            CurrentProgress = 5,
            TargetProgress = 10,
            CanClaim = false
        };
        Assert.AreEqual("plat_semaine_alloco", evt.EventKey);
        Assert.AreEqual(5, evt.CurrentProgress);
        Assert.AreEqual(10, evt.TargetProgress);
        Assert.IsFalse(evt.CanClaim);
    }

    [Test]
    public void EventProgressUpdatedEvent_CanClaim_WhenTargetReached()
    {
        var evt = new GameEvents.EventProgressUpdatedEvent
        {
            EventKey = "noel_2026",
            CurrentProgress = 10,
            TargetProgress = 10,
            CanClaim = true
        };
        Assert.IsTrue(evt.CanClaim);
    }

    [Test]
    public void EventRewardClaimedEvent_GrantsCaurisAndItem()
    {
        var evt = new GameEvents.EventRewardClaimedEvent
        {
            EventKey = "tabaski",
            CaurisAwarded = 500,
            ItemAwarded = "Melangeur"
        };
        Assert.AreEqual(500, evt.CaurisAwarded);
        Assert.AreEqual("Melangeur", evt.ItemAwarded);
    }

    [Test]
    public void EventRewardClaimedEvent_CaurisOnly_NullItem()
    {
        var evt = new GameEvents.EventRewardClaimedEvent
        {
            EventKey = "independence",
            CaurisAwarded = 200,
            ItemAwarded = null
        };
        Assert.AreEqual(200, evt.CaurisAwarded);
        Assert.IsNull(evt.ItemAwarded);
    }

    [Test]
    public void EventsListUpdated_PublishSubscribe_Works()
    {
        int receivedCount = -1;
        void Handler(GameEvents.EventsListUpdatedEvent e) { receivedCount = e.ActiveEventCount; }

        GameEvents.Subscribe<GameEvents.EventsListUpdatedEvent>(Handler);
        GameEvents.Publish(new GameEvents.EventsListUpdatedEvent { ActiveEventCount = 2 });

        Assert.AreEqual(2, receivedCount);
        GameEvents.Unsubscribe<GameEvents.EventsListUpdatedEvent>(Handler);
    }

    [Test]
    public void EventProgress_PublishSubscribe_Works()
    {
        string receivedKey = null;
        void Handler(GameEvents.EventProgressUpdatedEvent e) { receivedKey = e.EventKey; }

        GameEvents.Subscribe<GameEvents.EventProgressUpdatedEvent>(Handler);
        GameEvents.Publish(new GameEvents.EventProgressUpdatedEvent { EventKey = "test_event" });

        Assert.AreEqual("test_event", receivedKey);
        GameEvents.Unsubscribe<GameEvents.EventProgressUpdatedEvent>(Handler);
    }

    [Test]
    public void EventRewardClaimed_PublishSubscribe_Works()
    {
        int receivedCauris = 0;
        void Handler(GameEvents.EventRewardClaimedEvent e) { receivedCauris = e.CaurisAwarded; }

        GameEvents.Subscribe<GameEvents.EventRewardClaimedEvent>(Handler);
        GameEvents.Publish(new GameEvents.EventRewardClaimedEvent { CaurisAwarded = 300 });

        Assert.AreEqual(300, receivedCauris);
        GameEvents.Unsubscribe<GameEvents.EventRewardClaimedEvent>(Handler);
    }
}
